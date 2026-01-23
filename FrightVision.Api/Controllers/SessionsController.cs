using FrightVision.Api.Models;
using FrightVision.Data.Migrations;
using FrightVision.Data.Model;
using FrightVision.Lib.Auxiliary;
using FrightVision.Licensing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using System.Diagnostics;
using Xabe.FFmpeg;

namespace FrightVision.Api.Controllers
{
    [Route("api/Sessions")]
    [ApiController]
    public class SessionsController : ControllerBase
    {
        private static SemaphoreSlim _semaphore;

        private readonly Data.DatabaseContext _db;

        private readonly ApiConfig _config;

        private readonly ILicensingProvider _license;

        public SessionsController(Data.DatabaseContext db, IOptions<ApiConfig> config, ILicensingProvider license)
        {
            _db = db;
            _config = config.Value;
            _license = license;
            _semaphore ??= new SemaphoreSlim(_config.MaxFFmpegConcurrentConversions, _config.MaxFFmpegConcurrentConversions);
        }

        [HttpPost]
        public async Task<ActionResult<SessionResponse>> CreateSession([FromBody] ICollection<string> epcs, [FromQuery] int shiftOffset = 0)
        {
            Log.Debug("{funcName} called with {shiftOffset}={shiftOffsetNum} and {Count} EPCs: {epcs}",
                nameof(CreateSession), nameof(shiftOffset), shiftOffset, epcs.Count, epcs.ToList());

            try
            {
                // make sure the database is created
                // also check and migrate the database
                if (!_db.HasLatestMigration<improved_efmodel>())
                    _db.Database.Migrate();
                // check if need to seed the data
                _db.SeedData();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Unable to configure the database");
                return Problem("The API is not yet configured", statusCode: 500);
            }

            //todo: API instances should be related to the capture outlay, currently uses the default
            var outlay = _db.Outlays
                .Include(e => e.GlobalConfiguration)
                .FirstOrDefault(o => o.Description == OutlayEntity.ProductionOutlayKey);

            if (outlay == default)
                return Problem("Couldn't find production outlay record", statusCode: 500);
            Log.Debug($"Got Global Configuration '{outlay.GlobalConfiguration.Id}'");

            var shift = await _db.Shifts
                .OrderByDescending(s => s.Created)
                .Skip(shiftOffset)
                .FirstAsync();
            _db.Scenes.Load();

            var maxCycleTimestamp = DateTime.Now.AddMinutes(_config.AttractionCycleTimeInMinutes * -1);
            var sceneEvents = _db.Events
                .Where(e => e.ShiftId == shift.Id)
                .Where(e => e.TimeStamp > maxCycleTimestamp)
                .OrderByDescending(e => e.TimeStamp)
                .Select(e => new
                {
                    e.Scene,
                    e.Tag,
                    e.TimeStamp,
                    e.Type
                })
                .AsEnumerable()
                .Where(s => epcs.Any(x => s.Tag.EPC.StartsWith(x)))
                .ToList();

            var scenes = sceneEvents
                .Select(se => se.Scene)
                .Distinct();

            // get all the tags from scene events
            var tags = sceneEvents
                .Select(e => e.Tag)
                .DistinctBy(t => t.EPC)
                .ToList();

            Guid sessionId = Guid.NewGuid();
            string sessionLogPrefix = $"[session:{sessionId.ToString("N")[..5]}] ";

            SessionEntity sessionEntity = new()
            {
                Id = sessionId,
                Created = DateTime.Now,
                Clips = new List<ClipEntity>(),
                Tags = tags
            };

            Log.Information(sessionLogPrefix + $"Session created with {sessionEntity.Tags.Count()} tag(s) in shift '{shift.Id}' ({shift.Name})");

            List<Task> conversions = [];
            List<ClipResponse> clips = [];

            CancellationTokenSource conversionTimeOut = new(_config.ConversionTimeoutSeconds * 1000);            
            DirectoryInfo tempDir = Directory.CreateDirectory($"{_config.SessionTempOutputPath}\\session_{sessionId}");            

            Log.Debug(sessionLogPrefix + $"Temp output dir: {tempDir}");
            Log.Debug(sessionLogPrefix + $"{scenes.Count()} scene(s) found");
            int sceneNumber = 1;

            foreach (var scene in scenes.OrderBy(s => s.Name))
            {
                string normalisedSceneName = $"scene_{sceneNumber++}";
                Log.Debug(sessionLogPrefix + $"Making clip for scene '{scene.Description}' ({scene.Name}) as '{normalisedSceneName}.mp4'");

                Guid clipId = Guid.NewGuid();
                string clipPath = string.Empty;
                string clipLogPrefix = $"[clip:{clipId.ToString("N")[..5]}] ";

                ClipEntity clip = new()
                {
                    Id = clipId,
                    StartTime = DateTime.Now,
                    Label = normalisedSceneName
                };

                RecordingEntity[] recordings = _db.Recordings
                            .Where(r => r.ShiftId == shift.Id)
                            .Where(r => r.SceneId == scene.Id)
                            .Where(r => r.StartDate != default)
                            .OrderBy(r => r.StartDate)
                            .ToArray();
                Log.Debug(clipLogPrefix + $"Recording count {recordings.Length} found for scene_{sceneNumber - 1}");

                Dictionary<string, int> tagCount = epcs.ToDictionary(x => x, x => 0);
                
                var events = sceneEvents
                    .Where(se => se.Scene == scene)
                    .ToArray();
                Log.Debug(clipLogPrefix + $"Events count {events.Length} found for scene_{sceneNumber - 1}");

                int cycleTime = outlay.GlobalConfiguration.ClipGroupingBufferTime;
                cycleTime = (cycleTime < 0) ? 0 : cycleTime;
                
                Log.Debug($"Using Attraction CycleTime of {cycleTime}s");

                for (int i = 0; i < events.Length; i++)
                {
                    string tagKey = events[i].Tag.EPC;
                    if (!tagCount.ContainsKey(tagKey))
                        tagKey = tagCount.Keys.FirstOrDefault(x => tagKey.StartsWith(x)) ?? string.Empty;
                    
                    if (string.IsNullOrWhiteSpace(tagKey))
                        continue;
                    Log.Debug(clipLogPrefix + $"Checking Event '{i + 1}' with tag {tagKey} for scene_{sceneNumber - 1}");

                    if (events[i].Type == EventEntity.EventType.Undetected)
                        tagCount[tagKey]++;
                    else if (events[i].Type == EventEntity.EventType.Detected)
                        tagCount[tagKey]--;
                    Log.Debug(clipLogPrefix + $"Event '{i + 1}' with tag '{tagKey}' count {tagCount[tagKey]} for scene_{sceneNumber - 1}");

                    // check if all tags counter is zero
                    if (tagCount.All(x => x.Value == 0))
                    {

                        // checking if there are more events and 
                        // difference is more than specified seconds
                        if (i < events.Length - 2)
                        {
                            var timePassed = (events[i].TimeStamp - events[i + 1].TimeStamp).TotalSeconds;
                            Log.Debug(clipLogPrefix + $"Event '{i + 1}' total time passed '{timePassed}' for scene_{sceneNumber - 1}");

                            //Bridge to next event if not enough time has passed
                            if (timePassed < cycleTime)
                                continue;
                        }

                        DateTime start = events[i].TimeStamp;
                        TimeSpan duration = (events.First().TimeStamp - start);
                        (double offset, double length, int recordingIndex) adjustedClipValues;
                        try
                        {
                            //Sum the cuts between recordings so we can adjust the offset and select the right recording file
                            adjustedClipValues = ClipHelper.CalculateOffsetFromRecordings(recordings, start, duration);
                        }
                        catch (InvalidDataException ex)
                        {
                            Log.Error(ex, "Error in {name}, start time: '{startTime}', Duration: '{duration}'\nRecording Id's: ",
                                nameof(ClipHelper.CalculateOffsetFromRecordings), start, duration, 
                                string.Join(',', recordings.Select(x => x.Id)));
                            return Problem($"Couldn't find tag events that correspond with a recording: '{ex.Message}'", statusCode: 404);
                        }
                        
                        //Return a finished copy of the playlist
                        string sequencePath =  $"{_config.LocalVideoRoot}\\" +
                                               $"{recordings[adjustedClipValues.recordingIndex].SequenceFileLocation.Replace(".\\", "")}";
                        FileInfo sequenceFile = new(sequencePath);
    
                        clipPath = sequenceFile.DirectoryName + $"\\clip_{clipId}.m3u8";

                        System.IO.File.Copy(sequenceFile.FullName, clipPath);                        
                        System.IO.File.AppendAllLines(clipPath, new string[] { "#EXT-X-ENDLIST" });

                        Log.Debug(clipLogPrefix + $"Finalised playlist file: '{clipPath}'");

                        int finalOffset = (int)adjustedClipValues.offset + scene.LeadIn;

                        _db.Entry(scene).Reload();

                        clip.StartTime = start;
                        clip.Offset = (finalOffset < 0) ? 0 : finalOffset;
                        clip.Duration = (int)adjustedClipValues.length + scene.LeadOut;
                        clip.Url = $"file:\\\\{Request.HttpContext.Request.Host.Host}\\{tempDir.FullName.Remove(0, 3)}\\{clip.Label}.mp4";

                        break;
                    }
                }

                if (clip.StartTime == default || string.IsNullOrEmpty(clip.Url))
                {
                    var badTags = tagCount.Where(t => t.Value != 0).Select(t => t.Key);

                    Log.Error(clipLogPrefix + $"Could not find valid detection events when generating clip {clip.Label}, skipping..");
                    Log.Debug(clipLogPrefix + $"Affected tags: {string.Join(", ", badTags)}");

                    continue;
                }

                // prepare the scene file paths
                var tempInputFile = $"{tempDir.FullName}\\temp-{clip.Label}.mp4";
                var outputFile = $"{tempDir.FullName}\\{clip.Label}.mp4";

                // generate the FFmpeg arguments based on offset
                // only Add watermark if license is not active
                // based on https://3.basecamp.com/4972257/buckets/21079996/card_tables/cards/7297283229#__recording_7631055504
                string options = clip.Offset switch
                {
                    <= 47700 => _license.IsActive
                        ? $"-live_start_index 0 -copyts -start_at_zero -ss {clip.Offset} -t {clip.Duration} -i {clipPath} -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\""
                        : $"-live_start_index 0 -copyts -start_at_zero -ss {clip.Offset} -t {clip.Duration} -i {clipPath} -i Resources/watermark.png " +
                          $"-filter_complex \"[1][v]scale2ref=w=oh*mdar:h=ih*100/100[wm][v];[v][wm]overlay=x=W-w:y=H-h\" -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\"",
                    <= 95440 => _license.IsActive
                        ? $"-live_start_index 0 -ss {clip.Offset} -t {clip.Duration} -i {clipPath} -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\""
                        : $"-live_start_index 0 -ss {clip.Offset} -t {clip.Duration} -i {clipPath} -i Resources/watermark.png " +
                          $"-filter_complex \"[1][v]scale2ref=w=oh*mdar:h=ih*100/100[wm][v];[v][wm]overlay=x=W-w:y=H-h\" -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\"",
                    _ => _license.IsActive
                        ? $"-live_start_index 0 -ss 95440 -i {clipPath} -c copy -map 0 -avoid_negative_ts disabled -f mp4 -movflags +frag_keyframe+delay_moov pipe:1 | " +
                          $"ffmpeg -f mp4 -copyts -ss {clip.Offset - 95440 - 20} -i pipe:0 -vf trim={clip.Offset - 95440}:duration={clip.Duration},setpts=PTS-STARTPTS -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\""
                        : $"-live_start_index 0 -ss 95440 -i {clipPath} -i Resources/watermark.png " +
                          $"-filter_complex \"[1][v]scale2ref=w=oh*mdar:h=ih*100/100[wm][v];[v][wm]overlay=x=W-w:y=H-h\" -c copy -map 0 -avoid_negative_ts disabled -f mp4 -movflags +frag_keyframe+delay_moov pipe:1 | " +
                          $"ffmpeg -f mp4 -copyts -ss {clip.Offset - 95440 - 20} -i pipe:0 -vf trim={clip.Offset - 95440}:duration={clip.Duration},setpts=PTS-STARTPTS -c:v libx264 -profile:v main -preset veryfast " +
                          $"-avoid_negative_ts make_zero -movflags +delay_moov -y \"{tempInputFile}\"",
                };

                Log.Debug(clipLogPrefix + $"Starting conversion with options: {options}");

                var _tempVideoConvertion = new Conversion();
                var _finalVideoConvertion = new Conversion();
                _tempVideoConvertion.OnDataReceived += VideoConvertion_OnDataReceived;
                _finalVideoConvertion.OnDataReceived += VideoConvertion_OnDataReceived;
                
                conversions.Add(Task.Run(async () =>
                {
                    try
                    {
                        // check the current max conversion limit
                        await _semaphore.WaitAsync();
                        // start the ffmpeg conversion
                        var tempConvertionResult = await _tempVideoConvertion.Start(options, conversionTimeOut.Token)
                            .ContinueWith(c =>
                            {
                                if (c.IsCompletedSuccessfully)
                                    Log.Debug(clipLogPrefix + $"'{clip.Label}' converted in {c.Result.Duration}");
                                else if (c.Exception != null)
                                {
                                    Log.Error(c.Exception, clipLogPrefix + $"{clip.Label} failed to convert: {c.Exception.Message ?? "unknown"}");
                                    // log all the inner exceptions if any
                                    if (c.Exception.InnerExceptions != null && c.Exception.InnerExceptions.Count != 0)
                                        Array.ForEach(c.Exception.InnerExceptions.ToArray(),
                                            e => Log.Error(e, "Exception while " + clipLogPrefix + $"{clip.Label}"));
                                }
                                return c.Result;
                            });
                        if (tempConvertionResult == null)
                            return;

                        // prepare the final scene file
                        Log.Debug(clipLogPrefix + "preparing final output file, Input=\"{input}\", Output=\"{output}\"", tempInputFile, outputFile);
                        var finalConversionOptions = $"-i \"{tempInputFile}\" -c copy -movflags +faststart \"{outputFile}\"";
                        Log.Debug(clipLogPrefix + $"Starting final conversion with options: {finalConversionOptions}");

                        // process the final file
                        await _finalVideoConvertion.Start(finalConversionOptions, conversionTimeOut.Token)
                            .ContinueWith(c =>
                            {
                                if (c.IsCompletedSuccessfully)
                                {
                                    Log.Debug(clipLogPrefix + $"'{clip.Label}' converted in {c.Result.Duration}");
                                    // delete the temp file
                                    new FileInfo(tempInputFile).Delete();
                                }
                                else if (c.Exception != null)
                                {
                                    Log.Error(c.Exception, clipLogPrefix + $"{clip.Label} failed to convert: {c.Exception.Message ?? "unknown"}");
                                    // log all the inner exceptions if any
                                    if (c.Exception.InnerExceptions != null && c.Exception.InnerExceptions.Count != 0)
                                        Array.ForEach(c.Exception.InnerExceptions.ToArray(),
                                            e => Log.Error(e, "Exception while " + clipLogPrefix + $"{clip.Label}"));
                                }
                            });

                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, $"error while processing the ffmpeg conversion '{clip.Label}'");
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                }));

                sessionEntity.Clips.Add(clip);
                clips.Add(new ClipResponse(clip));

                Log.Debug(clipLogPrefix + $"Properties:");
                foreach (var prop in clip.GetType().GetProperties())
                    Log.Debug(clipLogPrefix + $"{prop.Name} : {prop.GetValue(clip)}");
            }

            _db.Sessions.Add(sessionEntity);
            _db.SaveChanges();

            SessionResponse response = new()
            {
                Id = sessionId,
            };

            try
            {                
                await Task.WhenAll(conversions);
            }
            catch (AggregateException ex) when (ex.InnerException is OperationCanceledException)
            {
                const string error = "API Timed out while converting video";

                Log.Error(sessionLogPrefix + $"{error}");

                return Problem(error, statusCode: 500);
            }
            catch (Exception ex)
            {
                Log.Error(sessionLogPrefix + $"Request failed: {ex.Message}");

                return Problem(ex.Message, statusCode: 500);
            }

            if (conversions.Any(c => !c.IsCompletedSuccessfully))
            {
                const string error = "Not all conversions were successful";

                Log.Error(sessionLogPrefix + $"{error}");
                
                return Problem(error, statusCode: 500);
            }

            // filter the previews for response
            clips = (_config.ForceClipOrderByScene 
                ? clips.OrderBy(p => p.SceneLabel)
                : clips.OrderBy(p => p.StartTime)).ToList();

            for (int i = 0; i < clips.Count; i++)
            {
                if (_config.PreviewScenes.Contains(i + 1) == false)
                {
                    continue;
                }
                       
                response.Previews.Add(clips[i]);
            }
            
            clips.Clear();

            Log.Information(sessionLogPrefix + $"Conversion completed with {response.Previews.Count} preview(s)");

            return response;
        }

        [HttpPut("{id}/Redeem")]
        public async Task<ActionResult> RedeemVideo([FromRoute] Guid id, [FromBody] CreateSessionBody session)
        {
            Log.Debug($"{nameof(RedeemVideo)} called for '{id}'");
            foreach (var prop in session.GetType().GetProperties())
            {
                Log.Debug($"[session:{id}] {prop.Name} : {prop.GetValue(session)}");
            }

            _db.Tags.Load();

            var sessionEntity = _db.Sessions
                .Include(s => s.Clips)
                .Include(s => s.Tags)
                .FirstOrDefault(s => s.Id == id);

            if (string.IsNullOrEmpty(session.SessionCode))
            {
                Log.Error($"[session:{id}] No session ID/QR Code");

                BadRequest("Please provide a session ID/QR Code");
            }

            if (sessionEntity == null)
            {
                return NotFound($"Session '{id}' not found");
            }

            sessionEntity.SessionCode = session.SessionCode;
            sessionEntity.Email = session.Email;
            sessionEntity.TelephoneNumber = session.TelephoneNumber;
            sessionEntity.PaymentAt = session.PaymentAt;
            sessionEntity.Start = session.SessionStart;
            sessionEntity.End = session.SessionEnd;

            try
            {
                var sessionTempDir = new DirectoryInfo($"{_config.SessionTempOutputPath}\\session_{id}");

                Log.Debug($"[session:{id}] Temp Session Directory: {sessionTempDir.FullName}");

                if (!sessionTempDir.Exists)
                {
                    string msg = $"Temporary session directory at '{sessionTempDir.FullName}' not found";

                    Log.Error($"[session:{id}] {msg}");

                    return NotFound(msg);
                }
                    
                // add the session xml to output directory
                var xml = new SessionManifest(sessionEntity);

                xml.Save(Path.Combine(sessionTempDir.FullName, $"{session.SessionCode}.xml"));

                // create the session folder on the landing directory
                string outPath = Path.Combine(_config.SessionOutputPath, session.SessionCode);

                Directory.CreateDirectory(outPath);
                Log.Debug($"[session:{id}] Output path: '{outPath}'");
                
                // move the temporary directory contents to landing directory                    
                foreach (string dirPath in Directory.GetDirectories(sessionTempDir.FullName, "*", SearchOption.AllDirectories))
                {
                    Directory.CreateDirectory(dirPath.Replace(sessionTempDir.FullName, outPath));
                }
                        
                //Copy all the files & Replaces any files with the same name
                foreach (string newPath in Directory.GetFiles(sessionTempDir.FullName, "*.*", SearchOption.AllDirectories))
                {
                    System.IO.File.Copy(newPath, newPath.Replace(sessionTempDir.FullName, outPath), overwrite: true);
                }
                        
                sessionTempDir.Delete(true);
                
                _db.SaveChanges();
                
                return Ok();
            }
            catch (Exception ex)
            {
                Log.Error($"[session:{id}] {ex.Message}");


                return Problem($"{ex}: {ex.Message}", statusCode: 500);
            }
        }

        #region Private

        private void VideoConvertion_OnDataReceived(object sender, DataReceivedEventArgs e)
        {
            if (e.Data != null)
                Log.Verbose("FFmpeg output: {data}", e.Data);
        }

        #endregion
    }
}

