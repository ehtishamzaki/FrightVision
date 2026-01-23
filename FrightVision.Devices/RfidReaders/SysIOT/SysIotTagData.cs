using FrightVision.Models;

namespace FrightVision.Devices.RfidReaders.SysIOT
{
    public class SysIotTagData : TagData
    {
        public ushort ProtocolControl { get; set; }

        public ushort CRC { get; set; }

        public int RSSI { get; set; }
            
        public byte AntennaNumber { get; set; }

        public override Tag GetTag()
        {
            return new Tag()
            {
                EPC = BitConverter.ToString(EPC ?? Array.Empty<byte>()),
                SignalStrength = RSSI,
                ReaderName = $"SysIOT Device, Antenna {AntennaNumber}"
            };
        }

        public override void UpdateModel(ref Tag tag)
        {
            tag.SignalStrength = RSSI;
        }

        public static bool operator ==(SysIotTagData left, SysIotTagData right)
        {
            var leftValues = left
                    .GetType()
                    .GetProperties()
                    .Select(p => p.GetValue(left));

            var rightValues = right
                                .GetType()
                                .GetProperties()
                                .Select(p => p.GetValue(right));

            return leftValues.SequenceEqual(rightValues);
        }

        public static bool operator !=(SysIotTagData left, SysIotTagData right)
        {
            return !(left == right);
        }

        public override bool Equals(object? obj)
        {
            return obj is SysIotTagData tag && tag == this;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}
