namespace FrightVision.Devices.RfidReaders.SysIOT
{
    public struct ReaderResponseFrame
    {
        public byte SOFH;

        public byte SOFL;

        public byte RAddr;

        public byte Length;

        public byte CmdH;

        public byte CmdL;

        public byte Status;

        public byte[] Parameters;

        public byte CRCH;

        public byte CRCL;

        public ReaderResponseFrame(bool init)
        {
            SOFH = 0;
            SOFL = 0;
            RAddr = 0;
            Length = 0;
            CmdH = 0;
            CmdL = 0;
            Status = 0;
            Parameters = new byte[256];
            CRCH = 0;
            CRCL = 0;
        }

        public byte[] ToBytes()
        {
            var ret = new List<byte>();

            ret.Add(SOFH);
            ret.Add(SOFL);
            ret.Add(RAddr);
            ret.Add(Length);
            ret.Add(CmdH);
            ret.Add(CmdL);
            ret.Add(Status);
            ret.AddRange(Parameters);
            ret.Add(CRCH);
            ret.Add(CRCL);
            
            return ret.ToArray();
        }
    }
}
