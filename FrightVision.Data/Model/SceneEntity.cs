using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("Scene")]
    public class SceneEntity
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int OutlayId { get; set; }

        [ForeignKey(nameof(OutlayId))]
        public virtual OutlayEntity Outlay { get; set; }

        public int ReaderConfigId { get; set; }

        [ForeignKey(nameof(ReaderConfigId))]
        public virtual ReaderConfigurationEntity ReaderConfig { get; set; }

        public int CameraConfigId { get; set; }

        [ForeignKey(nameof(CameraConfigId))]
        public virtual CameraConfigurationEntity CameraConfig { get; set; }

        public ICollection<RecordingEntity> Recordings { get; set; }

        public ICollection<EventEntity> Events { get; set; }

        /// <summary>
        /// Ordinal string for previews and backend stuff
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Human-Readable Scene Description
        /// </summary>
        public string Description { get; set; }

        public int LeadIn { get; set; }

        public int LeadOut { get; set; }

    }
}
