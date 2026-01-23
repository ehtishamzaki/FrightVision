namespace FrightVision.Api.Models
{
    public class SessionResponse
    {
        public Guid Id { get; set; }

        public ICollection<ClipResponse> Previews { get; set; } = new List<ClipResponse>();
    }
}
