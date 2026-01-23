using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Licensing.DESKey
{
    public static class Utils
    {
        public static byte[] MakeConfigurationBytes(byte[] id, byte[] pkey, byte seed, ushort access_addr, ushort expiry_add, ushort customer_id_addr,byte[] customerId)
        {
            List<byte> ret = new();

            ret.Add((byte)pkey.Count());
            ret.AddRange(pkey);
            ret.Add((byte)id.Count());
            ret.AddRange(id);
            ret.Add(0x01);
            ret.Add(seed);
            ret.Add(0x01);
            ret.Add((byte)access_addr);
            ret.Add(0x01);
            ret.Add((byte)expiry_add);
            ret.Add(0x01);
            ret.Add((byte)customer_id_addr);
            ret.Add((byte)customerId.Count());
            ret.AddRange(customerId);

            return ret.ToArray();
        }

        public static string MakeConfigurationString(byte[] id, byte[] pkey, byte seed, ushort access_addr, ushort expiry_add, ushort customer_id_addr ,byte[] customerId) 
        {
            return BitConverter.ToString(
                    MakeConfigurationBytes(id, pkey, seed, access_addr, expiry_add, customer_id_addr, customerId)
                ).Replace("-", string.Empty);
        }

        public static byte[] ToBytes(this string buffer)
        {
            return Encoding.UTF8.GetBytes(buffer);
        }
    }
}
