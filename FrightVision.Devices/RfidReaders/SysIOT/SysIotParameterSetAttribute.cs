namespace FrightVision.Devices.RfidReaders.SysIOT
{
    [AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = true)]
    public sealed class SysIotParameterSetAttribute : Attribute
    {
        public SysIotParameterSetAttribute(byte cmdH, byte[]? cmdParams = null)
        {
            _cmdHi = cmdH;
            _cmdLo = 0x00;
            _cmdParams = cmdParams ?? Array.Empty<byte>();
        }

        public SysIotParameterSetAttribute(byte cmdH, byte cmdL, byte[]? cmdParams = null)
        {
            _cmdHi = cmdH;
            _cmdLo = cmdL;
            _cmdParams = cmdParams ?? Array.Empty<byte>();
        }

        private readonly byte _cmdHi;
        private readonly byte _cmdLo;
        private readonly byte[] _cmdParams;

        public byte UpperCommandByte => _cmdHi;
        
        public byte LowerCommandByte => _cmdLo;        

        public byte[] CommandParameters => _cmdParams;
    }
}
