using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("Recording")]
    public class RecordingEntity
    {
        [Key]
        public int Id { get; set; }

        public int SceneId { get; set; }

        [ForeignKey(nameof(SceneId))]
        public virtual SceneEntity Scene { get; set; }

        public int ShiftId { get; set; }

        [ForeignKey(nameof(ShiftId))]
        public virtual ShiftEntity Shift { get; set; }

        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        public string SequenceFileLocation { get; set; }

        public string SegmentLocation { get; set; }
    }
}
