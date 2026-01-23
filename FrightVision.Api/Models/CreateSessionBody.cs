using Newtonsoft.Json;

namespace FrightVision.Api.Models
{
    public class CreateSessionBody
    {
        [JsonProperty(Required = Required.Always)]
        public string SessionCode { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? TelephoneNumber { get; set; }

        public DateTime? PaymentAt { get; set; }

        public DateTime? SessionStart { get; set; }

        public DateTime? SessionEnd { get; set; }
    }
}
