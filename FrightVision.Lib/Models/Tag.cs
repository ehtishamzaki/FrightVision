using FrightVision.Data.Model;
namespace FrightVision.Models
{
    public class Tag : TagEntity
    {
        private DateTime _created;

        public string? ReaderName { get; set; }

        public TimeSpan TimePeriodInRange
        {
            get
            {
                return DateTime.Now - _created;
            }
        }

        public TimeSpan TotalTimePeriod { get; private set; }

        public float SignalStrength { get; set; }


        public Tag()
        {
            _created = DateTime.Now;
        }
    }
}
