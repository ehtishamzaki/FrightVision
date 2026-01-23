namespace FrightVision.Api.Models
{
    public class ClipResponse
    {
        public Guid Id { get; set; }

        public string SceneLabel { get; set; }

        public string SourceUrl { get; set; }

        public DateTime StartTime { get; set; }

        public ClipResponse(Data.Model.ClipEntity entity)
        {
            Id = entity.Id;
            SceneLabel = entity.Label;
            SourceUrl = entity.Url;
            StartTime = entity.StartTime;
        }
    }
}
