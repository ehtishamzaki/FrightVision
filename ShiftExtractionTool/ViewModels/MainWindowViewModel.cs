using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FrightVision.Data;
using FrightVision.Data.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Xabe.FFmpeg;

namespace ShiftExtractionTool.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        private readonly ILogger<MainWindowViewModel> _logger;
        private readonly DatabaseContext _Database;
        private readonly GlobalConfigurationEntity _Configuration;
        private static SemaphoreSlim _semaphore;

        public MainWindowViewModel(ILogger<MainWindowViewModel> logger, 
            DatabaseContext database)
        {
            _logger = logger;
            _Database = database;
            _semaphore ??= new SemaphoreSlim(5, 5);
#if DEBUG
            localVideosRoot = "D:\\FV_Record";
#endif

            // get the outlay
            var outlay = _Database.Outlays
                .Include(x => x.GlobalConfiguration)
                .FirstOrDefault(o => o.Description == OutlayEntity.ProductionOutlayKey);
            // check if outlay is null
            if (outlay == default)
                throw new NotSupportedException("Couldn't find production outlay record");

            // check if global configuration is empty
            if (outlay.GlobalConfiguration is null)
            {
                _logger.LogError($"Global configuration not found for '{outlay.GlobalConfiguration.Id}'");
                throw new Exception("Global configuration not found. Please contact support.");
            }
            // configuration 
            _Configuration = outlay.GlobalConfiguration;

            // start loading the shift in the background
            App.Current.Dispatcher.InvokeAsync(() =>
            {
                IsProcessing = true;
                // get the shifts
                Shifts = new(_Database.Shifts
                    .Include(x => x.Recordings)
                    .Where(x => x.OutlayId == outlay.Id)
                    .OrderByDescending(x => x.Created));
                // select the first shift
                SelectedShift = Shifts.FirstOrDefault();
                IsProcessing = false;
            });
        }

        #region MVVM

        [ObservableProperty]
        string title = $"FrightVision - Shift Extraction [ {GetAppVersion()} ]";

        [ObservableProperty]
        string localVideosRoot = "C:\\ftp\\frightvision";

        [ObservableProperty]
        bool isLoadingShifts = true;

        [ObservableProperty]
        bool isProcessing = false;

        [ObservableProperty]
        int numberOfConcurrentConversions = 5;

        [ObservableProperty]
        ObservableCollection<ShiftEntity> shifts = new();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsShiftSelected))]
        ShiftEntity selectedShift;

        public bool IsShiftSelected => 
            SelectedShift is not null;

        [ObservableProperty]
        double maximumProgress = 100d;

        [ObservableProperty]
        double currentProgress = 0;

        partial void OnNumberOfConcurrentConversionsChanged(int value)
        {
            _semaphore = new SemaphoreSlim(value, value);
        }

        [RelayCommand]
        private async Task Extract()
        {
            IsProcessing = true;
            // list of tasks
            var conversions = new List<Task>();
            try
            {
                // group the recording with scene id's
                var scenes = SelectedShift.Recordings
                    .Where(r => r.StartDate != default)
                    .OrderBy(r => r.StartDate)
                    .ThenBy(r => r.SceneId)
                    .GroupBy(x => x.SceneId)
                    .Select(x => new
                    {
                        SceneId = x.Key,
                        Recordings = x.ToList()
                    })
                    .ToList();

                // check if scenes count is not enough
                if (scenes.Count < 1)
                {
                    MessageBox.Show("No recordings found for the selected shift", "Shift Extraction Tool",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    _logger.LogInformation("No recordings found for the selected shift, Id = '{id}'",
                        SelectedShift.Id);
                    return;
                }

                // create a open folder dialog
                var outputFolderDialog = new OpenFolderDialog
                {
                    Multiselect = false,
                    AddToRecent = false,
                    ValidateNames = true,
                    Title = "Select Output Folder"
                };
                // check if the dialog is successful
                if (!outputFolderDialog.ShowDialog() ?? false)
                    return;
                // get the output folder
                var outputDir = outputFolderDialog.FolderName;
                outputDir = Path.Combine(outputDir, $"Shift_{SelectedShift.Id}");
                MaximumProgress = scenes.Sum(x => x.Recordings.Count);
                CurrentProgress = 0;
                // loop through each scene
                foreach (var scene in scenes)
                {
                    // get the scene name
                    var sceneName = "Scene" + scene.SceneId;
                    // loop through each recording
                    for (int iRecording = 0; iRecording < scene.Recordings.Count; iRecording++)
                    {
                        RecordingEntity recording = scene.Recordings[iRecording];
                        var shiftOutputDir = Path.Combine(outputDir, $"Scene{scene.SceneId}");
                        Directory.CreateDirectory(shiftOutputDir);
                        sceneName = $"Scene{scene.SceneId}_Rec{iRecording + 1}";
                        // get the input file path
                        var originalSeqFile = Path.Combine(LocalVideosRoot, recording.SequenceFileLocation.Replace(".\\", ""));
                        // check if the file exists
                        if (!File.Exists(originalSeqFile))
                        {
                            _logger.LogWarning("File not found: '{inputFilePath}'", originalSeqFile);
                            CurrentProgress++;
                            continue;
                        }
                        // create a playlist m3u8 file
                        var clipId = Guid.NewGuid().ToString("N");
                        // prepare the full clip file
                        var clipPath = Path.Combine(Path.GetDirectoryName(originalSeqFile), $"Full_{clipId}.m3u8");
                        File.Copy(originalSeqFile, clipPath);
                        File.AppendAllLines(clipPath, ["#EXT-X-ENDLIST"]);
                        // get the full duration of recording
                        var duration = recording.EndDate - recording.StartDate;
                        // split the duration into 2 hour chunks
                        var chunks = SplitDurationIntoTwoHourChunks(duration);
                        // perchunk progress
                        var perChunkProgress = (1d / scene.Recordings.Count) / chunks.Count;
                        // chunk percentage progress
                        var chunkPerPercent = perChunkProgress / 100;
                        // loop through each chunk
                        for (int iChunk = 0; iChunk < chunks.Count; iChunk++)
                        {
                            var chunk = chunks[iChunk];
                            if (duration > chunk)
                                sceneName = $"Scene{scene.SceneId}_Rec{iRecording + 1}_{(iChunk + 1):D3}";
                            // get the start date
                            var startDate = recording.StartDate.AddHours(iChunk * 2);
                            // get the end date
                            var endDate = startDate.Add(chunk);
                            // var calculate clip
                            (double offset, double length, int recordingIndex) adjustedClipValues;
                            try
                            {
                                //Sum the cuts between recordings so we can adjust the offset and select the right recording file
                                adjustedClipValues = CalculateOffsetFromRecordings([.. scene.Recordings], startDate, chunk);
                            }
                            catch (InvalidDataException ex)
                            {
                                _logger.LogError(ex, "Error in {name}, start time: '{startTime}', Duration: '{duration}'\nRecording Id's: {recordIds}",
                                    nameof(CalculateOffsetFromRecordings), startDate, chunk,
                                    string.Join(',', scene.Recordings.Select(x => x.Id)));
                                CurrentProgress += perChunkProgress;
                                continue;
                            }
                            // get the output file path
                            var tempOutputFilePath = Path.Combine(shiftOutputDir, $"temp-{sceneName}.mp4");
                            var outputFilePath = Path.Combine(shiftOutputDir, $"{sceneName}.mp4");

                            int finalOffSet = (int)adjustedClipValues.offset;
                            int finalLength = (int)adjustedClipValues.length;
                            // generate the FFmpeg arguments based on offset
                            // only Add watermark if license is not active
                            // based on https://3.basecamp.com/4972257/buckets/21079996/card_tables/cards/7297283229#__recording_7631055504
                            string options = finalOffSet switch
                            {
                                <= 0 => $"-live_start_index 0 -copyts -start_at_zero -ss 0 -t {finalLength} -i {clipPath} -c:v libx264 -profile:v main -preset veryfast " +
                                    $"-avoid_negative_ts make_zero -movflags +delay_moov -progress pipe:1 -y \"{tempOutputFilePath}\"",
                                <= 47700 => $"-live_start_index 0 -copyts -start_at_zero -ss {finalOffSet} -t {finalLength} -i {clipPath} -c:v libx264 -profile:v main -preset veryfast " +
                                    $"-avoid_negative_ts make_zero -movflags +delay_moov -progress pipe:1 -y \"{tempOutputFilePath}\"",
                                <= 95440 => $"-live_start_index 0 -ss {finalOffSet} -t {finalLength} -i {clipPath} -c:v libx264 -profile:v main -preset veryfast " +
                                    $"-avoid_negative_ts make_zero -movflags +delay_moov -progress pipe:1 -y \"{tempOutputFilePath}\"",
                                _ => $"-live_start_index 0 -ss 95440 -i {clipPath} -c copy -map 0 -avoid_negative_ts disabled -f mp4 -movflags +frag_keyframe+delay_moov pipe:1 | " +
                                    $"ffmpeg -f mp4 -copyts -ss {finalOffSet - 95440 - 20} -i pipe:0 -vf trim={finalOffSet - 95440}:duration={finalLength},setpts=PTS-STARTPTS -c:v libx264 -profile:v main -preset veryfast " +
                                    $"-avoid_negative_ts make_zero -movflags +delay_moov -progress pipe:1 -y \"{tempOutputFilePath}\"",
                            };

                            var _tempVideoConvertion = new Conversion();
                            var _finalVideoConvertion = new Conversion();
                            var lastFFmpegProgress = 0;
                            _tempVideoConvertion.OnProgress += (s, e) =>
                            {
                                var percent = (int)(Math.Round(e.Duration.TotalSeconds / finalLength, 2) * 100);
                                try
                                {
                                    var current = (percent - lastFFmpegProgress) * chunkPerPercent;
                                    App.Current.Dispatcher.Invoke(() => CurrentProgress += current);
                                }
                                finally
                                {
                                    lastFFmpegProgress = percent;
                                }
                            };
                            _tempVideoConvertion.OnDataReceived += VideoConvertion_OnDataReceived;
                            _finalVideoConvertion.OnDataReceived += VideoConvertion_OnDataReceived;

                            conversions.Add(Task.Run(async () =>
                            {
                                try
                                {
                                    // check the current max conversion limit
                                    await _semaphore.WaitAsync();
                                    // start the ffmpeg conversion
                                    var tempConvertionResult = await _tempVideoConvertion.Start(options)
                                        .ContinueWith(c =>
                                        {
                                            if (c.IsCompletedSuccessfully)
                                                _logger.LogDebug($"'{sceneName}' converted in {c.Result.Duration}");
                                            else if (c.Exception != null)
                                            {
                                                _logger.LogError(c.Exception, $"{sceneName} failed to convert: {c.Exception.Message ?? "unknown"}");
                                                // log all the inner exceptions if any
                                                if (c.Exception.InnerExceptions != null && c.Exception.InnerExceptions.Count != 0)
                                                    Array.ForEach(c.Exception.InnerExceptions.ToArray(),
                                                        e => _logger.LogError(e, "Exception while " + $"{sceneName}"));
                                            }
                                            return c.Result;
                                        });
                                    if (tempConvertionResult == null)
                                        return;

                                    // prepare the final scene file
                                    _logger.LogDebug("preparing final output file, Input=\"{input}\", Output=\"{output}\"", tempOutputFilePath, outputFilePath);
                                    var finalConversionOptions = $"-i \"{tempOutputFilePath}\" -c copy -movflags +faststart \"{outputFilePath}\"";
                                    _logger.LogDebug($"Starting final conversion with options: {finalConversionOptions}");

                                    // process the final file
                                    await _finalVideoConvertion.Start(finalConversionOptions)
                                        .ContinueWith(c =>
                                        {
                                            if (c.IsCompletedSuccessfully)
                                            {
                                                _logger.LogDebug($"'{sceneName}' converted in {c.Result.Duration}");
                                                // delete the temp file
                                                new FileInfo(tempOutputFilePath).Delete();
                                            }
                                            else if (c.Exception != null)
                                            {
                                                _logger.LogError(c.Exception, $"{sceneName} failed to convert: {c.Exception.Message ?? "unknown"}");
                                                // log all the inner exceptions if any
                                                if (c.Exception.InnerExceptions != null && c.Exception.InnerExceptions.Count != 0)
                                                    Array.ForEach(c.Exception.InnerExceptions.ToArray(),
                                                        e => _logger.LogError(e, "Exception while " + $"{sceneName}"));
                                            }
                                        });

                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, $"error while processing the ffmpeg conversion '{sceneName}'");
                                }
                                finally
                                {
                                    _semaphore.Release();
                                    App.Current.Dispatcher.Invoke(() => CurrentProgress += lastFFmpegProgress *  perChunkProgress);
                                }
                            }));

                        }
                    }
                }
                // wait for all the conversions to complete
                await Task.WhenAll(conversions);
                // show the message box
                MessageBox.Show($"Extraction completed successfully\nExported at: {outputDir}", "Shift Extraction Tool",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            finally
            {
                // end processing
                IsProcessing = false;
            }
        }

        #endregion

        #region Helper Method

        internal static string GetAppVersion()
        {
            var version = Assembly.GetExecutingAssembly()
                                  .GetName()
                                  .Version;
            return version?.ToString(3) ?? "Version not found";
        }

        internal static (double offset, double duration, int recordingIndex) CalculateOffsetFromRecordings(RecordingEntity[] R, DateTime detectionStart, TimeSpan detectionDuration)
        {
            TimeSpan offset = default;
            int index = 0;

            for (int i = 0; i < R.Length; i++)
            {
                DateTime end = R[i].EndDate;

                if (end == default)
                {
                    if (i < R.Length - 1)
                    {
                        end = R[i + 1].StartDate.Subtract(TimeSpan.FromTicks(1));
                    }
                    else
                    {
                        end = DateTime.Now;
                    }
                }

                if (detectionStart >= R[i].StartDate && detectionStart <= end)
                {
                    if (detectionStart.Add(detectionDuration) > end)
                    {
                        throw new InvalidDataException($"Clip overruns bounds of recording - " +
                            $"start {detectionStart:T}, duration {detectionDuration.TotalSeconds}, end {end:T}");
                    }

                    index = i;

                    offset = detectionStart - R[i].StartDate;
                }
            }

            return (offset.TotalSeconds, detectionDuration.TotalSeconds, index);
        }

        internal static List<TimeSpan> SplitDurationIntoTwoHourChunks(TimeSpan duration)
        {
            var chunks = new List<TimeSpan>();
            TimeSpan twoHourChunk = TimeSpan.FromHours(2);

            while (duration >= twoHourChunk)
            {
                chunks.Add(twoHourChunk);
                duration -= twoHourChunk;
            }

            // Add remaining duration if it's less than 2 hours
            if (duration > TimeSpan.Zero)
            {
                chunks.Add(duration);
            }

            return chunks;
        }

        private void VideoConvertion_OnDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (e.Data != null)
                _logger.LogDebug("FFmpeg output: {data}", e.Data);
        }

        #endregion

    }
}
