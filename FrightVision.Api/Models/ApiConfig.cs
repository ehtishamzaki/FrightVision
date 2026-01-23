namespace FrightVision.Api.Models
{
    public class ApiConfig
    {
        public string LocalVideoRoot { get; set; } = @"C:\frightvision";

        public string SessionTempOutputPath { get; set; } = @"C:\frightvision\session_manifests";

        public string SessionOutputPath { get; set; } = @"C:\frightvision\Landing";

        public int ConversionTimeoutSeconds { get; set; } = 60;

        public int[] PreviewScenes { get; set; } = Array.Empty<int>();

        public int AttractionCycleTimeInMinutes { get; set; } = 60;
        
        public bool ForceClipOrderByScene { get; set; } = false;

        public int ConversionPoolSize { get; set; } = 5;

        public int ConversionQueueSize { get; set; } = 20;

        public int MaxFFmpegConcurrentConversions { get; set; } = 10;
    }
}
