using FrightVision.Data;
using FrightVision.Data.Model;
using Defs = FrightVision.Devices.RfidReaders.SysIOT.PacketDefinitions;

namespace FrightVision.Devices.RfidReaders.SysIOT
{
    public record SysIotReaderParameters : IReaderParameters
    {
        [SysIotParameterGet(Defs.CMD_GET_MODULE_INFO, new byte[] { Defs.MODULE_HARDWARE_VERSION_FIELD })]
        public string? VersionInfo { get; set; }

        [SysIotParameterGet(Defs.MISC_CONFIG, Defs.READER_OPERATION_GET, new byte[] { 0x03, 0x22, 0x01 })]
        [SysIotParameterSet(Defs.MISC_CONFIG, Defs.READER_OPERATION_SET, new byte[] { 0x03, 0x22, 0x01 })]
        public bool? IsBeepEnabled { get; set; }

        [SysIotParameterGet(Defs.CMD_GET_POWER)]
        [SysIotParameterSet(Defs.CMD_SET_POWER)]
        public ushort? AntennaPower { get; set; }

        public SysIotReaderParameters() { }

        public SysIotReaderParameters(ReaderConfigurationEntity entity)
        {
            IsBeepEnabled = entity.BeepEnabled;
            AntennaPower = (ushort)(entity.AntennaPower * 100);
            VersionInfo = entity.VersionInfo;
        }
        
        public void UpdateReaderEntity(ReaderConfigurationEntity entity)
        {
            if (AntennaPower != null)
            {
                entity.AntennaPower = AntennaPower.Value / 100;
            }
         
            if (IsBeepEnabled != null)
            {
                entity.BeepEnabled = IsBeepEnabled.Value;
            }

            if (VersionInfo != null)
            {
                entity.VersionInfo = VersionInfo;
            }
        }
    }
}
