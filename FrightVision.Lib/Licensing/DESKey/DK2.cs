namespace FrightVision.Licensing.DESKey
{
    public class DK2
    {
        private static bool _is64Bit = false;

        public DK2() // Initializer
        {
            _is64Bit = IntPtr.Size == 8;  // what bitness is the application running in 32 or 64? - handles AnyCPU build option
        }

        public bool DriverInstalled()
        {
            if (_is64Bit == false)
                return DK2_32.DriverInstalled();
            else
                return DK2_64.DriverInstalled();
        }

        public ushort Find(byte[] DK2Id, byte[] DK2PKey)
        {
            if (_is64Bit == false)
                return DK2_32.Find(DK2Id, DK2PKey);
            else
                return DK2_64.Find(DK2Id, DK2PKey);
        }

        public void RandomNumbers(ushort DataReg, byte[] DK2Id, ushort Seed, byte[] Buffer, ushort Count)
        {
            if (_is64Bit == false)
                DK2_32.ReadRandomNumbers(DataReg, DK2Id, Seed, Buffer, Count);
            else
                DK2_64.ReadRandomNumbers(DataReg, DK2Id, Seed, Buffer, Count);
        }

        public void ThroughEncryption(ushort DataReg, byte[] DK2Id, ushort Seed, byte[] Buffer, ushort Count)
        {
            if (_is64Bit == false)
                DK2_32.ThroughEncryption(DataReg, DK2Id, Seed, Buffer, Count);
            else
                DK2_64.ThroughEncryption(DataReg, DK2Id, Seed, Buffer, Count);
        }


        public void ReadMemory(ushort DataReg, byte[] DK2Id, ushort Seed, ushort Address, byte[] MemoryBuffer, ushort Count)
        {
            if (_is64Bit == false)
                DK2_32.ReadMemory(DataReg, DK2Id, Seed, Address, MemoryBuffer, Count);
            else
                DK2_64.ReadMemory(DataReg, DK2Id, Seed, Address, MemoryBuffer, Count);
        }

        public void WriteMemory(ushort DataReg, byte[] DK2Id, ushort Seed, ushort Address, byte[] MemoryBuffer, ushort Count, byte[] Password)
        {
            if (_is64Bit == false)
                DK2_32.WriteMemory(DataReg, DK2Id, Seed, Address, MemoryBuffer, Count, Password);
            else
                DK2_64.WriteMemory(DataReg, DK2Id, Seed, Address, MemoryBuffer, Count, Password);
        }

        public void ReadDownCounter(ushort DataReg, byte[] DK2Id, byte[] DownCounter)
        {
            if (_is64Bit == false)
                DK2_32.ReadDownCounter(DataReg, DK2Id, DownCounter);
            else
                DK2_64.ReadDownCounter(DataReg, DK2Id, DownCounter);
        }

        public bool Success()
        {
            if (_is64Bit == false)
                return DK2_32.Success();
            else
                return DK2_64.Success();
        }

        public uint GetLastError()
        {
            if (_is64Bit == false)
                return DK2_32.GetLastError();
            else
                return DK2_64.GetLastError();
        }

        public uint RemoteUpdateFromFileUnicode(string Filename)
        {
            if (_is64Bit == false)
                return DK2_32.RemoteUpdateFromFileUnicode(Filename);
            else
                return DK2_64.RemoteUpdateFromFileUnicode(Filename);
        }
    }
}

