using System.Security.Cryptography;

namespace FrightVision.Licensing.DESKey
{
    public class DeskeyLicensingProvider : ILicensingProvider
    {
        private IDongleConfigSource _configSource;

        /// <summary>
        /// Dongle
        /// </summary>
        private DK2 _xxxxxxx = new();

        /// <summary>
        /// Registry Installation String
        /// </summary>
        private string _xxxxxxxxxxx = string.Empty;

        /// <summary>
        /// Data Register
        /// </summary>
        private ushort _xxxxxxxx = 0x0000;

        private bool? _active = null;

        public DateTime? ExpiryDate { get; set; }

        public string? Message { get; private set; }

        public string? DongleIdentifier { get; private set; }

        public bool IsActive => _active ?? false;

        public DeskeyLicensingProvider(IDongleConfigSource configSource)
        {
            _configSource = configSource;
        }

        public void Activate()
        {
            //Only allow activation to run once, or the dongle is locked
            //todo: can we close the dongle connection and remove this condition? 
            if (_active is not null)
            {
                return;
            }

            try
            {
                if (_xxxxxxx.DriverInstalled() == false)
                {
                    throw new LicensingException("DESKey2 drivers not installed");
                }

                //Get dongle access details from registry
                _xxxxxxxxxxx = _configSource.GetConfigurationString();

                //Detect the dongle
                _xxxxxxxx = _xxxxxxx.Find(xxxxxxx(1), xxxxxxx(0));

                if (_xxxxxxxx == 0x0000)
                {
                    throw new LicensingException("Couldn't find dongle");
                }

                 if (xxxxxxx(6).SequenceEqual(this.xxxxxxxxx()) == false)
                {
                    throw new LicensingException("Invalid Customer ID");
                }

                DongleIdentifier = Convert.ToBase64String(xxxxxxx(6)).Substring(10, 10).ToUpperInvariant();

                var xxxxxxxx = DateTime.Now;

                //Check that the system date hasn't been put back to evade the expiry date
                var xxxxxxxxx = xxxxxxxx.ToUniversalTime() < xxxxxx();

                if (xxxxxxxxx)
                {
                    throw new LicensingException("Invalid system config");
                }

                //update the Last Accessed Date
                xxxxxxx(xxxxxxxx);

                //Check we haven't expired
                //N.B - All Dongle-resident times are in UTC
                ExpiryDate = xxxxxxx();

                if (xxxxxxxx.ToUniversalTime() > ExpiryDate)
                {
                    throw new LicensingException($"License Expired on {ExpiryDate:G}");
                }

                _active = true;
            }
            catch (LicensingException e)
            {
                Message = e.Message;

                _active = false;
            }
        }

        /// <summary>
        /// Parse Installation String
        /// </summary>
        private byte[] xxxxxxx(int xxxxxxxxxxxxxx)
        {
            IEnumerable<byte> xxxxxxxxxxxxx;

            try
            {
                xxxxxxxxxxxxx = ProtectedData.Unprotect(
                    Convert.FromBase64String(_xxxxxxxxxxx ?? string.Empty),
                    optionalEntropy: new byte[64] {
                        52, 0, 100, 0, 54, 0, 53, 0, 57, 0, 99, 0, 100, 0, 99, 0,
                        101, 0, 100, 0, 97, 0, 48, 0, 52, 0, 97, 0, 51, 0, 48, 0,
                        98, 0, 51, 0, 48, 0, 53, 0, 50, 0, 50, 0, 50, 0, 54, 0,
                        52, 0, 97, 0, 98, 0, 50, 0, 57, 0, 49, 0, 50, 0, 53, 0 }, //magic
                    scope: DataProtectionScope.LocalMachine);
            }
            catch (Exception ex)
            {
                throw new LicensingException("Frightvision was not installed correctly", ex);
            }

            for (int xxxxxxxxxxx = 0; xxxxxxxxxxx < xxxxxxxxxxxxxx; xxxxxxxxxxx++)
            {
                xxxxxxxxxxxxx = xxxxxxxxxxxxx.Skip(xxxxxxxxxxxxx.First() + 1);
            }

            return xxxxxxxxxxxxx.Skip(1).Take(xxxxxxxxxxxxx.First()).ToArray();
        }

        /// <summary>
        /// Get Last Access Date from Dongle
        /// </summary>
        private DateTime xxxxxx()
        {
            var xxxxxxxxxxxx = new byte[8];

            _xxxxxxx.ReadMemory(_xxxxxxxx,
                xxxxxxx(1), //id
                xxxxxxx(2)[0], //seed
                xxxxxxx(3)[0], //last_access register
                xxxxxxxxxxxx,
                (ushort)xxxxxxxxxxxx.Length);

            //DateTime long representation is 8 bytes
            return DateTime.FromFileTimeUtc(BitConverter.ToInt64(xxxxxxxxxxxx.ToArray()));
        }

        /// <summary>
        /// Get CustomerID bytes from Dongle
        /// </summary>
        private byte[] xxxxxxxxx()
        {
            var xxxxxxxxxxxx = new byte[16];

            _xxxxxxx.ReadMemory(_xxxxxxxx,
                xxxxxxx(1), //id
                xxxxxxx(2)[0], //seed
                xxxxxxx(5)[0], //customerID register
                xxxxxxxxxxxx,
                (ushort)xxxxxxxxxxxx.Length);

            //DateTime long representation is 16 bytes
            return xxxxxxxxxxxx;
        }

        /// <summary>
        /// Get Expiry Date from Dongle
        /// </summary>
        /// <returns></returns>
        private DateTime xxxxxxx()
        {
            var xxxxxxxxxxxx = new byte[8];

            _xxxxxxx.ReadMemory(_xxxxxxxx,
                xxxxxxx(1), //id
                xxxxxxx(2)[0], //seed
                xxxxxxx(4)[0], //expiry address
                xxxxxxxxxxxx,
                (ushort)xxxxxxxxxxxx.Length);

            return DateTime.FromFileTimeUtc(BitConverter.ToInt64(xxxxxxxxxxxx.ToArray()));
        }

        /// <summary>
        /// Update Last Access Date on Dongle
        /// </summary>
        private void xxxxxxx(DateTime xxxxxx)
        {
            _xxxxxxx.WriteMemory(_xxxxxxxx,
                xxxxxxx(1), //id
                xxxxxxx(2)[0], //seed
                xxxxxxx(3)[0], //last access address
                BitConverter.GetBytes(xxxxxx.ToFileTimeUtc()), 8, //new date 
                Array.Empty<byte>()); //password not required for public memory
        }
    }
}
