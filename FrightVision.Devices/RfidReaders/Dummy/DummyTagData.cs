using FrightVision.Models;

namespace FrightVision.Devices.RfidReaders.Dummy
{
    public class DummyTagData : TagData
    {
        public float SignalStrength { get; set; }

        public override Tag GetTag()
        {
            return new Tag()
            { 
                EPC = BitConverter.ToString(EPC ?? Array.Empty<byte>()),
                SignalStrength = SignalStrength
            };
        }

        public override void UpdateModel(ref Tag tag)
        {
            tag.SignalStrength = SignalStrength;
        }
    }
}
