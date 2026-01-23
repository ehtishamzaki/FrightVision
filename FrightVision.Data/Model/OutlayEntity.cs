using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    public class OutlayEntity
    {
        public const string ProductionOutlayKey = "default_frightvision_outlay";

        [Key]
        public int Id { get; set; }

        public string Name { get; set; }

        public string Description { get; set; }

        public DateTime Created { get; set; }

        public ICollection<SceneEntity> Scenes { get; set; }

        public ICollection<ShiftEntity> Shifts { get; set; }

        public Guid? GlobalConfigurationId { get; set; }

        [ForeignKey(nameof(GlobalConfigurationId))]
        public virtual GlobalConfigurationEntity GlobalConfiguration { get; set; }

    }
}
