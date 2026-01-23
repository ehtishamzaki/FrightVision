namespace FrightVision.Devices.RfidReaders
{
    public abstract class TagData
    {
        public byte[] EPC { get; set; }

        public abstract Models.Tag GetTag();

        public abstract void UpdateModel(ref Models.Tag tag);

        public TagData()
        {
            EPC = [];
        }
    }
}
