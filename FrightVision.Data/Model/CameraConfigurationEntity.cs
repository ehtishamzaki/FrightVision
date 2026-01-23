using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("CameraConfiguration")]
    public class CameraConfigurationEntity : EquatableEntityBase
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public IpCameraType CameraType { get; set; } = IpCameraType.Dummy;

        public string IpAddress { get; set; } = string.Empty;

        public ushort RstpPort { get; set; }

        public ushort MonitoringPort { get; set; }

        public int Channel { get; set; }

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        [NotMapped]
        public string SerialNumber { get; set; } = string.Empty;

    }

    public enum IpCameraType
    {
        Unknown = 0,
        HikVision,
        Dahua,
        Dummy,
        Uniview
    }
}