using FrightVision.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Devices.RfidReaders.Face
{
    internal class FaceTagData : TagData
    {

        public string Url { get; set; }

        public string IPAddress { get; set; }

        public int RSSI { get; set; } = 100;

        public override Tag GetTag()
        {
            return new Tag()
            {
                EPC = Encoding.Unicode.GetString(EPC),
                SignalStrength = RSSI,
                ReaderName = "FaceDetection Reader"
            };
        }

        public override void UpdateModel(ref Tag tag)
        {
            tag.SignalStrength = RSSI;
        }

        public static bool operator ==(FaceTagData left, FaceTagData right)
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

        public static bool operator !=(FaceTagData left, FaceTagData right)
        {
            return !(left == right);
        }

        public override bool Equals(object? obj)
        {
            return obj is FaceTagData tag && tag == this;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

    }

    internal class FaceTagDataRecord
    {
        public FaceTagData Tag { get; set; }

        public DateTime Touched { get; set; }

        public int Count { get; set; }

        public FaceTagDataRecord(FaceTagData tag)
        {
            Tag = tag;
        }
    }

}
