namespace FrightVision.Licensing
{
#if DEBUG
    public class DummyLicensingProvider : ILicensingProvider
    {
        public string DongleIdentifier => "1234567";

        void ILicensingProvider.Activate()
        {
        }

        public string? Message => (IsActive == false)
            ? $"License expired on {ExpiryDate:G}"
            : null;

        public DateTime? ExpiryDate { get; }

        public bool IsActive => DateTime.Now < ExpiryDate;

        public DummyLicensingProvider(DateTime expiryDate)
        {
            ExpiryDate = expiryDate;
        }
    }
#endif
}
