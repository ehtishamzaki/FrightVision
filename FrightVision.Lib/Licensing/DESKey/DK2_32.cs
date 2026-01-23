using System.Runtime.InteropServices;

namespace FrightVision.Licensing.DESKey
{
    public class DK2_32
    {
        [DllImport("dk2win32.dll", EntryPoint = "DK2DriverInstalled")]
        public static extern bool DriverInstalled();

        [DllImport("dk2win32.dll", EntryPoint = "FindDK2")]
        public static extern ushort Find([MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                         [MarshalAs(UnmanagedType.LPArray)] byte[] DK2PKey);

        [DllImport("dk2win32.dll", EntryPoint = "DK2ReadRandomNumbers")]
        public static extern void ReadRandomNumbers(ushort DataReg,
                                                    [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                                    ushort Seed,
                                                    [MarshalAs(UnmanagedType.LPArray)] byte[] RandBuffer,
                                                    ushort ByteCout);

        [DllImport("dk2win32.dll", EntryPoint = "DK2ThroughEncryption")]
        public static extern void ThroughEncryption(ushort DataReg,
                                                    [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                                    ushort Seed,
                                                    [MarshalAs(UnmanagedType.LPArray)] byte[] EncBuffer,
                                                    ushort ByteCout);

        [DllImport("dk2win32.dll", EntryPoint = "DK2ReadMemory")]
        public static extern void ReadMemory(ushort DataReg,
                                             [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                             ushort Seed,
                                             ushort Address,
                                             [MarshalAs(UnmanagedType.LPArray)] byte[] ReadMemoryBuffer,
                                             ushort ByteCount);

        [DllImport("dk2win32.dll", EntryPoint = "DK2WriteMemory")]
        public static extern void WriteMemory(ushort DataReg,
                                              [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                              ushort Seed,
                                              ushort Address,
                                              [MarshalAs(UnmanagedType.LPArray)] byte[] ReadMemoryBuffer,
                                              ushort ByteCount,
                                              [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Password);

        [DllImport("dk2win32.dll", EntryPoint = "DK2ReadDownCounter")]
        public static extern void ReadDownCounter(ushort DataReg,
                                                      [MarshalAs(UnmanagedType.LPArray)] byte[] DK2Id,
                                                      [MarshalAs(UnmanagedType.LPArray)] byte[] DownCounter);

        [DllImport("dk2win32.dll", EntryPoint = "DK2Success")]
        public static extern bool Success();

        [DllImport("dk2win32.dll", EntryPoint = "DK2GetLastError")]
        public static extern uint GetLastError();

        [DllImport("dk2win32.dll", EntryPoint = "DK2RemoteUpdateFromFileUnicode")]
        public static extern uint RemoteUpdateFromFileUnicode([MarshalAs(UnmanagedType.LPWStr)] string Filename);

    }
}

