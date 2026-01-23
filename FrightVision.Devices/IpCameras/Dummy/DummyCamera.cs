using System.Drawing.Drawing2D;
using FrightVision.Data;
using System.Diagnostics;
using FrightVision.Data.Model;

namespace FrightVision.Devices.IpCameras.Dummy
{
    public class DummyCamera : ICamera
    {
        private Process? _vidProcess;

        public event Action<string>? CameraNotification;

        public CameraConfigurationEntity Configuration { get; set; }

        public string SerialNumber => $"Dummy_Camera_Channel_{Configuration.Channel}_Port_{Configuration.RstpPort}";

        public DummyCamera(CameraConfigurationEntity config)
        {
            Configuration = config;
        }
        ~DummyCamera()
        {
            _vidProcess?.Kill();
        }

        public void Initialise()
        {

        }

        public void StartPreview(IntPtr viewport)
        {
            var bmp = new Bitmap(320, 240);

            var rectf = new RectangleF(0, 0, 320, 240);

            var g = Graphics.FromImage(bmp);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawString("Test Channel " + Configuration.Channel, new Font("Bahnschrift", 30), Brushes.Black, rectf);

            g.Flush();

            var pb = Control.FromHandle(viewport) as PictureBox;

            pb.Image = bmp;

            //Quietly start VLC process
            var strCmdText = $"-I dummy --dummy-quiet .\\Resources\\test_vid_{Configuration.Channel}.mp4 " +
                             $"--sout=\"#rtp{{sdp=rtsp://:809{Configuration.Channel - 1}/stream}}\"";
            _vidProcess = Process.Start("vlc.exe", strCmdText);
        }

        public void StopPreview()
        {
            _vidProcess?.Kill();
        }
    }
}
