using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("Clips")]
    public class ClipEntity
    {
        [Key]
        public Guid Id { get; set; }

        public string Label { get; set; }

        public string Url { get; set; }

        [DataType(DataType.Date)]
        public DateTime StartTime { get; set; } = default;

        public int Offset { get; set; }

        public int Duration { get; set; }

        public Guid SessionId { get; set; }

        [ForeignKey(nameof(SessionId))]
        public virtual SessionEntity Session { get; set; }
        
    }
}
