using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    public class EventEntity
    {
        [Key]
        public int Id { get; set; }

        public int TagId { get; set; }

        public TagEntity Tag { get; set; }

        public int SceneId { get; set; }

        [ForeignKey(nameof(SceneId))]
        public virtual SceneEntity Scene { get; set; }

        public int ShiftId { get; set; }

        [ForeignKey(nameof(ShiftId))]
        public virtual ShiftEntity Shift { get; set; }

        public EventType Type { get; set; }

        [DataType(DataType.Date)]
        public DateTime TimeStamp { get; set; }

        public enum EventType
        {
            Unknown = 0,
            Detected,
            Undetected
        }
    }
}
