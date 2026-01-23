using System.Text;

namespace FrightVision.Devices.RfidReaders.SysIOT
{
    internal class Utilities
    {
        #region Members

        private static int ReaderRespFrameParserSt = 0;

        private static byte RdRespFrmParamsLen;

        private static byte RdRespFrmParamsIndex = 0;

        public static ReaderResponseFrame ReaderRespFramePacket = new ReaderResponseFrame(init: true);

        #endregion

        #region Commands

        public static string RFID_Q_ReadMulti(byte yDeviceAddr, byte InventoryAlgorithm, byte Qvalue, ushort loopNum)
        {
            var args = new byte[] { Qvalue, (byte)(loopNum & 0xFF00 >> 8), (byte)(loopNum & 0xFF) };
            
            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.CMD_MULTI_ID, InventoryAlgorithm, args);
        }

        public static string RFID_Q_StopRead(byte yDeviceAddr)
        {
            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.CMD_STOP_MULTI);
        }

        public static string RFID_Q_GetReaderFirmWare(byte yDeviceAddr)
        {
            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.CMD_GET_MODULE_INFO);
        }

        public static string RFID_Q_Reset(byte yDeviceAddr)
        {
            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.CMD_TEST_RESET);
        }


        public static string RFID_Q_GetParameter(byte yDeviceAddr)
        {
            string deviceAddr = yDeviceAddr.ToString("X2");
            string cmdH = PacketDefinitions.CMD_GET_SELECT_PARA;
            string cmdL = "00";
            string text = "";
            int paramLength = text.Length / 2;
            return SysIot_BuildFrameString(deviceAddr, cmdH, cmdL, text, paramLength);
        }

        public static string RFID_Q_GetBeep(byte yDeviceAddr)
        {
            var parameters = new byte[] { 0x03, 0x22, 0x01 };

            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.MISC_CONFIG, 0x01, parameters);
        }

        public static string RFID_Q_SetBeep(byte yDeviceAddr, bool beepOn)
        {
            var ps = new byte[] { 0x03, 0x22, 0x01, (byte)(beepOn ? 1 : 0) };

            return SysIot_BuildFrameString(yDeviceAddr, PacketDefinitions.MISC_CONFIG, parameters: ps);
        }

        #endregion

        #region Frame Builders

        public static string SysIot_BuildFrameString(byte DeviceAddr, byte CmdH, byte CmdL = 0x00, byte[]? parameters = null)
        {
            parameters ??= Array.Empty<byte>();
            
            return SysIot_BuildFrameString(DeviceAddr.ToString("X2"), CmdH.ToString("X2"), CmdL.ToString("X2"), BitConverter.ToString(parameters), parameters.Length);
        }

        public static string SysIot_BuildFrameString(string DeviceAddr, string CmdH, string CmdL, string Parameters, int ParamLength)
        {
            if (DeviceAddr == null || CmdH == null || CmdL == null)
            {
                return "";
            }

            DeviceAddr = DeviceAddr.Replace(" ", "");
            if (DeviceAddr.Length == 1)
            {
                DeviceAddr = "0" + DeviceAddr;
            }

            CmdH = CmdH.Replace(" ", "");
            if (CmdH.Length == 1)
            {
                CmdH = "0" + CmdH;
            }

            CmdL = CmdL.Replace(" ", "");
            if (CmdL.Length == 1)
            {
                CmdL = "0" + CmdL;
            }

            int num = ParamLength + 5;
            string text = "AAAA" + DeviceAddr + num.ToString("X2") + CmdH + CmdL;
            int num2 = 0;
            try
            {
                if (Parameters != null)
                {
                    Parameters = Parameters.Replace(" ", "");
                    Parameters = Parameters.Replace("-", "");
                    if (Parameters.Length == 1)
                    {
                        Parameters = "0" + Parameters;
                    }

                    num2 = Parameters.Length / 2;
                    Parameters = Parameters.Substring(0, num2 * 2);
                }

                text += Parameters;
                string text2 = CalcCRC16CheckSum(text);
                text += text2;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Build Command Frame Convert error " + ex);
            }

            return AutoAddSpace(text);
        }

        public static int ReaderRespFrameParser(byte DevicAddr, byte rxPacket)
        {
            byte[] array = new byte[256];
            int result = -1;
            switch (ReaderRespFrameParserSt)
            {
                case 0:
                    if (rxPacket == 170)
                    {
                        ReaderRespFramePacket.SOFH = rxPacket;
                        ReaderRespFrameParserSt = 1;
                    }
                    else
                    {
                        ReaderRespFrameParserSt = 0;
                    }

                    break;
                case 1:
                    if (rxPacket == 170)
                    {
                        ReaderRespFramePacket.SOFL = rxPacket;
                        ReaderRespFrameParserSt = 2;
                    }
                    else
                    {
                        ReaderRespFrameParserSt = 0;
                    }

                    break;
                case 2:
                    if (rxPacket == DevicAddr || rxPacket == byte.MaxValue)
                    {
                        ReaderRespFramePacket.RAddr = rxPacket;
                        ReaderRespFrameParserSt = 3;
                    }
                    else
                    {
                        ReaderRespFrameParserSt = 0;
                    }

                    break;
                case 3:
                    ReaderRespFramePacket.Length = rxPacket;
                    if (ReaderRespFramePacket.Length >= 6)
                    {
                        RdRespFrmParamsLen = (byte)(ReaderRespFramePacket.Length - 6);
                        ReaderRespFrameParserSt = 4;
                    }
                    else
                    {
                        ReaderRespFramePacket.Length = 0;
                        ReaderRespFrameParserSt = 0;
                    }

                    break;
                case 4:
                    ReaderRespFramePacket.CmdH = rxPacket;
                    ReaderRespFrameParserSt = 5;
                    break;
                case 5:
                    ReaderRespFramePacket.CmdL = rxPacket;
                    ReaderRespFrameParserSt = 6;
                    break;
                case 6:
                    ReaderRespFramePacket.Status = rxPacket;
                    RdRespFrmParamsIndex = 0;
                    if (ReaderRespFramePacket.Length > 6)
                    {
                        ReaderRespFrameParserSt = 7;
                    }
                    else
                    {
                        ReaderRespFrameParserSt = 8;
                    }

                    break;
                case 7:
                    ReaderRespFramePacket.Parameters[RdRespFrmParamsIndex] = rxPacket;
                    RdRespFrmParamsIndex++;
                    if (RdRespFrmParamsIndex >= RdRespFrmParamsLen)
                    {
                        ReaderRespFrameParserSt = 8;
                    }
                    else
                    {
                        ReaderRespFrameParserSt = 7;
                    }

                    break;
                case 8:
                    ReaderRespFramePacket.Parameters[RdRespFrmParamsIndex] = rxPacket;
                    ReaderRespFramePacket.CRCH = rxPacket;
                    RdRespFrmParamsIndex++;
                    ReaderRespFrameParserSt = 9;
                    break;
                case 9:
                    ReaderRespFramePacket.Parameters[RdRespFrmParamsIndex] = rxPacket;
                    ReaderRespFramePacket.CRCL = rxPacket;
                    RdRespFrmParamsIndex++;
                    array = ReaderRespFramePacket.ToBytes();
                    result = ((CRC16CheckSum(array, ReaderRespFramePacket.Length + 3) != 0) ? (-2) : 0);
                    ReaderRespFrameParserSt = 0;
                    break;
                default:
                    ReaderRespFrameParserSt = 0;
                    break;
            }

            return result;
        }

        public static ReaderResponseFrame GetReaderResponsFrameStructFromHexBuffer(byte[] RespFrame)
        {
            ReaderResponseFrame result = new ReaderResponseFrame(init: true);
            byte b = 0;
            result.SOFH = RespFrame[0];
            result.SOFL = RespFrame[1];
            result.RAddr = RespFrame[2];
            result.Length = RespFrame[3];
            result.CmdH = RespFrame[4];
            result.CmdL = RespFrame[5];
            result.Status = RespFrame[6];
            b = 7;
            for (byte b2 = 0; b2 < result.Length - 6; b2 = (byte)(b2 + 1))
            {
                result.Parameters[b2] = RespFrame[b++];
            }

            result.CRCH = RespFrame[b++];
            result.CRCL = RespFrame[b++];
            return result;
        }

        #endregion

        #region Data Converters

        public static byte[] GetHexBytes(string hexString, out int discarded)
        {
            discarded = 0;
            string text = "";
            foreach (char c in hexString)
            {
                if (Uri.IsHexDigit(c))
                {
                    text += c;
                }
                else
                {
                    discarded++;
                }
            }

            if (text.Length % 2 != 0)
            {
                discarded++;
                text = text.Substring(0, text.Length - 1);
            }

            return HexToByte(text);
        }

        public static byte[] HexToByte(string hexString)
        {
            if (string.IsNullOrEmpty(hexString))
            {
                hexString = "00";
            }

            byte[] array = new byte[hexString.Length / 2];
            for (int i = 0; i < array.Length; i++)
            {
                array[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            }

            return array;
        }

        public static byte[] StringToHexByte(string text)
        {
            text = text.Replace(" ", "");
            text += (text.Length % 2 != 0) ? "0" : "";
            byte[] array = new byte[text.Length / 2];
            int i = 0;
            for (int num = array.Length; i < num; i++)
            {
                array[i] = Convert.ToByte(text.Substring(i * 2, 2), 16);
            }

            return array;
        }

        public static string ToHexString(byte[] bytes, int iLength)
        {
            string result = string.Empty;
            if (bytes != null)
            {
                StringBuilder stringBuilder = new StringBuilder();
                if (bytes.Length < iLength)
                {
                    iLength = bytes.Length;
                }

                for (int i = 0; i < iLength; i++)
                {
                    stringBuilder.Append(bytes[i].ToString("X2"));
                }

                result = stringBuilder.ToString();
            }

            return result;
        }

        #endregion

        #region Miscellaneous

        public static string AutoAddSpace(string Str)
        {
            string text = string.Empty;
            if (Str == null || Str.Length == 0)
            {
                return text;
            }

            int i;
            for (i = 0; i <= Str.Length - 2; i += 2)
            {
                text = text + Str[i] + Str[i + 1] + " ";
            }

            if (Str.Length % 2 != 0)
            {
                text = text + "0" + Str[i];
            }

            return text;
        }

        public static string CalcCRC16CheckSum(string data)
        {
            byte[] array = new byte[256];
            int dataLen = data.Length / 2;
            array = StringToHexByte(data);
            array = GetHexBytes(data, out var _);
            ushort num = CRC16CheckSum(array, dataLen);
            array[0] = (byte)((uint)(num >> 8) & 0xFFu);
            array[1] = (byte)(num & 0xFFu);
            return ToHexString(array, 2);
        }

        public static ushort CRC16CheckSum(byte[] ptr, int DataLen)
        {
            int num = 0;
            ushort num2 = ushort.MaxValue;
            while (DataLen-- != 0)
            {
                byte b = (byte)((int)num2 / 256);
                num2 = (ushort)(num2 << 8);
                num2 = (ushort)(num2 ^ CRC_Table[b ^ ptr[num]]);
                num++;
            }

            return num2;
        }

        private static ushort[] CRC_Table = new ushort[256]
        {
            0, 4129, 8258, 12387, 16516, 20645, 24774, 28903, 33032, 37161,
            41290, 45419, 49548, 53677, 57806, 61935, 4657, 528, 12915, 8786,
            21173, 17044, 29431, 25302, 37689, 33560, 45947, 41818, 54205, 50076,
            62463, 58334, 9314, 13379, 1056, 5121, 25830, 29895, 17572, 21637,
            42346, 46411, 34088, 38153, 58862, 62927, 50604, 54669, 13907, 9842,
            5649, 1584, 30423, 26358, 22165, 18100, 46939, 42874, 38681, 34616,
            63455, 59390, 55197, 51132, 18628, 22757, 26758, 30887, 2112, 6241,
            10242, 14371, 51660, 55789, 59790, 63919, 35144, 39273, 43274, 47403,
            23285, 19156, 31415, 27286, 6769, 2640, 14899, 10770, 56317, 52188,
            64447, 60318, 39801, 35672, 47931, 43802, 27814, 31879, 19684, 23749,
            11298, 15363, 3168, 7233, 60846, 64911, 52716, 56781, 44330, 48395,
            36200, 40265, 32407, 28342, 24277, 20212, 15891, 11826, 7761, 3696,
            65439, 61374, 57309, 53244, 48923, 44858, 40793, 36728, 37256, 33193,
            45514, 41451, 53516, 49453, 61774, 57711, 4224, 161, 12482, 8419,
            20484, 16421, 28742, 24679, 33721, 37784, 41979, 46042, 49981, 54044,
            58239, 62302, 689, 4752, 8947, 13010, 16949, 21012, 25207, 29270,
            46570, 42443, 38312, 34185, 62830, 58703, 54572, 50445, 13538, 9411,
            5280, 1153, 29798, 25671, 21540, 17413, 42971, 47098, 34713, 38840,
            59231, 63358, 50973, 55100, 9939, 14066, 1681, 5808, 26199, 30326,
            17941, 22068, 55628, 51565, 63758, 59695, 39368, 35305, 47498, 43435,
            22596, 18533, 30726, 26663, 6336, 2273, 14466, 10403, 52093, 56156,
            60223, 64286, 35833, 39896, 43963, 48026, 19061, 23124, 27191, 31254,
            2801, 6864, 10931, 14994, 64814, 60687, 56684, 52557, 48554, 44427,
            40424, 36297, 31782, 27655, 23652, 19525, 15522, 11395, 7392, 3265,
            61215, 65342, 53085, 57212, 44955, 49082, 36825, 40952, 28183, 32310,
            20053, 24180, 11923, 16050, 3793, 7920
        };

        #endregion
    }
}
