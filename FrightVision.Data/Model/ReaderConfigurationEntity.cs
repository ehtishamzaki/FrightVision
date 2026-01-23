using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("ReaderConfiguration")]
    public class ReaderConfigurationEntity : EquatableEntityBase
    {

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public string? VersionInfo { get; set; }

        public ReaderTypeEnum ReaderType { get; set; } = ReaderTypeEnum.Dummy;

        public LinkType CommsLinkType { get; set; } = LinkType.Ethernet;

        public string IpAddress { get; set; } = "0.0.0.0";

        public int EthPort { get; set; }

        public byte DeviceAddress { get; set; }
        
        public bool BeepEnabled { get; set; }

        public int AntennaPower { get; set; }

        public int InventoryAlgorithm { get; set; }

        public int QValue { get; set; }

        public enum LinkType
        {
            Unknown = 0,
            Serial,
            Ethernet
        }

    }

    public enum ReaderTypeEnum
    {
        Unknown = 0,
        SysIOT,
        Silion,
        Dummy,
        FaceApp
    }
}
