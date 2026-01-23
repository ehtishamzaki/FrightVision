using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("Shift")]
    public class ShiftEntity
    {
        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        [DataType(DataType.Date)]
        public DateTime Created { get; set; }

        [DataType(DataType.Date)]
        public DateTime Ended { get; set; }

        public int OutlayId { get; set; }

        [ForeignKey(nameof(OutlayId))]
        public virtual OutlayEntity Outlay { get; set; }

        public ICollection<RecordingEntity> Recordings { get; set; }

        public ICollection<EventEntity> Events { get; set; }

    }
}
