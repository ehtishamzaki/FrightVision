using System.Runtime.InteropServices;

namespace FrightVision.Licensing.DESKey
{
    public class DK2RU32
    {
        [DllImport("dk2ru32.dll", EntryPoint = "DK2CalculateMemoryUpdateSize")]
        public static extern uint CalculateMemoryUpdateSize(ushort wByteCount,
                                                                [MarshalAs(UnmanagedType.LPArray)] byte lpdwUpdateLength);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2GenerateMemoryUpdate")]
        public static extern uint GenerateMemoryUpdate([MarshalAs(UnmanagedType.LPArray)] byte DKId,
                                                           [MarshalAs(UnmanagedType.LPArray)] byte DK2Pkey,
                                                           ushort wSeed,
                                                           ushort wAddress,
                                                           ushort wSecretCounter,
                                                           [MarshalAs(UnmanagedType.LPArray)] byte DK2Password,
                                                           [MarshalAs(UnmanagedType.LPArray)] byte DUSN,
                                                           [MarshalAs(UnmanagedType.LPArray)] byte Buffer,
                                                           ushort wByteCount,
                                                           [MarshalAs(UnmanagedType.LPArray)] byte UpdateBuffer,
                                                           [MarshalAs(UnmanagedType.U8)] uint dwUpdateLength);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2GenerateCounterUpdate")]
        public static extern uint GenerateCounterUpdate([MarshalAs(UnmanagedType.LPArray)] byte DKId,
                                                            [MarshalAs(UnmanagedType.LPArray)] byte DK2Pkey,
                                                            ushort wSeed,
                                                            [MarshalAs(UnmanagedType.LPArray)] byte DK2Password,
                                                            [MarshalAs(UnmanagedType.LPArray)] byte DUSN,
                                                            [MarshalAs(UnmanagedType.U8)] uint DownCounter,
                                                            [MarshalAs(UnmanagedType.LPArray)] byte UpdateBuffer,
                                                            [MarshalAs(UnmanagedType.U8)] uint dwUpdateLength);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2Update")]
        public static extern uint Update([MarshalAs(UnmanagedType.LPArray)] byte UpdateBuffer,
                                             [MarshalAs(UnmanagedType.U8)] uint dwUpdateLength);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2UpdateToFile")]
        public static extern uint UpdateToFile([MarshalAs(UnmanagedType.LPArray)] byte UpdateBuffer,
                                                   [MarshalAs(UnmanagedType.U8)] uint dwUpdateLength,
                                                   [MarshalAs(UnmanagedType.LPArray)] byte Filename);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2UpdateFromFile")]
        public static extern uint UpdateFromFile([MarshalAs(UnmanagedType.LPArray)] byte FileName);

        [DllImport("dk2ru32.dll", EntryPoint = "DK2ExtractUpdateFromfile")]
        public static extern uint ExtractUpdateFromfile([MarshalAs(UnmanagedType.LPArray)] byte FileName,
                                                            [MarshalAs(UnmanagedType.LPArray)] byte UpdateBuffer,
                                                            [MarshalAs(UnmanagedType.U8)] uint dwUpdateLength);
    }
}