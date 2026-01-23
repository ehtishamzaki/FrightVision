using FrightVision.Data;
using FrightVision.Data.Model;
using FrightVision.Devices;
using FrightVision.Models;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Web;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Events;
using Xabe.FFmpeg.Exceptions;

namespace FrightVision.Agents
{
    public class RecordingAgent : AgentBase
    {
        private CancellationTokenSource _canceller;

        private readonly string _recordingsRoot;
        
        private CameraConfigurationEntity _camera;

        private ShiftEntity _shift;

        private Conversion? _videoStream;

        private Task? _videoStreamTask;

        private AutoResetEvent _recordingStartedEvent;

        private AutoResetEvent _recordingStoppedEvent;

        private AppSettings _appSettings = new();

        public RecordingEntity? RecordingEntity { get; private set; }

        public event Action<Exception?> RecordingFaulted;

        public RecordingAgent(ShiftEntity shift, SceneEntity scene, ILogger logger) : base(scene, logger)
        {
            //todo: Validate entities

            _camera = scene.CameraConfig;
            _shift = shift;

            _canceller = new CancellationTokenSource();
#if DEBUG
            _recordingsRoot = "D:\\FV_Record";
#else
            _recordingsRoot = _appSettings.Config["videoCapturePath"] ?? string.Empty;
#endif
            _recordingStartedEvent = new AutoResetEvent(false);
            _recordingStoppedEvent = new AutoResetEvent(false);

            LogPrefix += $"[RecordingAgent:{(_camera.CameraType == IpCameraType.Dummy ? $"809{_camera.Channel - 1}" : _camera.RstpPort)}] ";
        }

        public override async Task InitialiseAsync()
        {
            if (Status == DeviceStatus.Disconnected ||
                Status == DeviceStatus.Unknown ||
                Status == DeviceStatus.Error)
            {
                using (var db = new DatabaseContext())
                {
                    db.Attach(_scene);
                    db.Attach(_shift);

                    long now = DateTime.Now.ToFileTimeUtc();

                    RecordingEntity = new RecordingEntity()
                    {
                        Shift = _shift,
                        Scene = _scene,
                        SequenceFileLocation = $".\\segments\\shift_{_shift.Id}\\scene_{_scene.Id}\\{now}\\sequence.m3u8",
                        SegmentLocation = $".\\segments\\shift_{_shift.Id}\\scene_{_scene.Id}\\{now}",
                    };

                    db.Recordings!.Add(RecordingEntity);

                    db.SaveChanges();

                    LogInfo($"Initialised recording: {RecordingEntity.SequenceFileLocation}");
                }

                _videoStream = new Conversion();
                
                if (_canceller.IsCancellationRequested && _canceller.TryReset() == false)
                {
                    _canceller.Dispose();
                    _canceller = new CancellationTokenSource();
                }

                Status = DeviceStatus.Standby;
            }

            await Task.CompletedTask;
        }

        public override async Task StartAsync()
        {
            if (_videoStream == null || Status != DeviceStatus.Standby || RecordingEntity == null)
            {
                LogWarning("Attempted to start recording before it was initialised");

                return;
            }

            _ = int.TryParse(_appSettings.Config["videoCaptureSegmentSize"] ?? "5", out var segTime);

            var sequenceFile = new FileInfo(_recordingsRoot + RecordingEntity.SequenceFileLocation);

            Directory.CreateDirectory(_recordingsRoot + RecordingEntity.SegmentLocation);

            segTime = segTime < 0 ? 0 : segTime;

            //Dummy video stream is a bit different
            string streamEndpoint = _camera.CameraType switch
            {
                IpCameraType.Dummy =>
                    $"udp -i \"rtsp://:809{_camera.Channel - 1}/stream\"",
                _ =>
                    $"tcp -i \"rtsp://{_camera.Username}:{HttpUtility.UrlEncode(_camera.Password)}" +
                    $"@{_camera.IpAddress}:{_camera.RstpPort}/live\""
            };

            string args = $"-rtsp_transport {streamEndpoint} -map 0 -c copy ";

            if (_camera.CameraType == IpCameraType.Uniview)
            {
                //Audio stream requires explicit copying with Uniview cameras
                args += "-af asetpts='if(eq(N\\,0)\\,PTS\\,if(eq(PTS\\,0)+eq(PTS\\,PREV_INPTS)\\,PREV_OUTPTS+S\\,max(PTS\\,PREV_INPTS+1)))' -ar 48000 -c:a aac ";
            }

            args += $"-muxpreload 0 -muxdelay 0 -crf 25 " +
                $"-f segment -segment_time {segTime} -segment_format_options mpegts_flags=+initial_discontinuity " +
                $"-segment_list {sequenceFile.FullName} -segment_list_flags +live+cache -segment_list_size 0 " +
                $"-segment_list_type hls " +
                $"{_recordingsRoot + RecordingEntity.SegmentLocation.Replace(".\\", "\\")}\\fv2_seg-{_camera.SerialNumber}-{DateTime.Today:ddMMyy}-%05d.ts";            

            _videoStream.OnDataReceived += OnDataReceived;

            LogDebug($"ffmpeg args: {args}");

            //Conceptually this hides the task as though it were another device
            _videoStreamTask = _videoStream.Start(args, _canceller.Token).ContinueWith(OnRecordingStopped);

            int timeout = 20;



            await Task.Run(() =>
            {
                //Wait until ffmpeg process reports back
                if (_recordingStartedEvent.WaitOne(timeout: TimeSpan.FromSeconds(timeout)) == false)
                {
                    Status = DeviceStatus.Error;

                    throw new DeviceException($"Recording not started after {timeout}s");
                }
            });
        }

        public override async Task StopAsync()
        {
            if (_videoStreamTask == null)
            {
                LogWarning("Attempted to stop recording that is already stopped");

                Status = DeviceStatus.Disconnected;

                return;
            }
            
            _canceller.Cancel();

            await _videoStreamTask;

            _videoStreamTask?.Dispose();
            _videoStreamTask = null;

            Status = DeviceStatus.Disconnected;
        }

        private void OnDataReceived(object sender, System.Diagnostics.DataReceivedEventArgs e)
        {
            if (Status != DeviceStatus.Connected && 
                e.Data is string payload && payload.Contains("size="))
            {
                using (var db = new DatabaseContext())
                {
                    db.Attach(RecordingEntity!);

                    if (RecordingEntity!.StartDate == default)
                    {
                        RecordingEntity.StartDate = DateTime.Now;

                        db.SaveChanges();
                    }
                }

                _recordingStartedEvent.Set();

                LogInfo("Recording started");

                Status = DeviceStatus.Connected;
            }
        }

        private void OnRecordingStopped(Task<IConversionResult> recordingTask)
        {
            using (var db = new DatabaseContext())
            {
                db.Attach(RecordingEntity!);

                RecordingEntity!.EndDate = DateTime.Now;

                db.SaveChanges();
            }

            if (recordingTask.IsFaulted && recordingTask.Exception is Exception ex)
            {
                ex = (ex.InnerException is not null) ? ex.InnerException : ex;

                Status = DeviceStatus.Error;
                
                RecordingFaulted?.Invoke(ex);
            }
            else
            {
                Status = DeviceStatus.Disconnected;

                string message = "Stream Stopped";

                if (recordingTask.IsCanceled)
                {
                    _recordingStoppedEvent.Set();
                }
                else
                {
                    message += " unexpectedly, attemping restart";

                    RecordingFaulted?.Invoke(default);
                }

                LogInfo(message);
            }            
        }
    }
}
