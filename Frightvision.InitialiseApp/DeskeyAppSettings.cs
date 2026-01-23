using FrightVision;
using Microsoft.Extensions.Configuration;

namespace Frightvision.InitialiseApp
{
    internal class DeskeyAppSettings : AppSettings
    {
        IConfigurationSection _licenseRoot;

        public byte[] Id => Convert.FromBase64String(_licenseRoot.GetSection("id").Value);

        public byte[] PrivateKey => Convert.FromBase64String(_licenseRoot.GetSection("privateKey").Value);

        public Guid? CustomerId
        {
            get
            {
                if (Guid.TryParse(_licenseRoot.GetSection("customerId").Value, out var guid))
                {
                    return guid;
                }
                else
                {
                    return null;
                }
            }
        }

        public DateTime ExpiryDate => DateTime.Parse(_licenseRoot.GetSection("expiryDate").Value);

        public byte Seed => byte.Parse(_licenseRoot.GetSection("seed").Value);

        public ushort LastAccessAddress => ushort.Parse(_licenseRoot.GetSection("lastAccessAddress").Value);

        public ushort ExpiryAddress => ushort.Parse(_licenseRoot.GetSection("expiryAddress").Value);

        public ushort CustomerIdAddress => ushort.Parse(_licenseRoot.GetSection("customerIdAddress").Value);

        public DeskeyAppSettings() : base()
        {
            _licenseRoot = _root.GetSection("Licensing");
        }
    }
}
