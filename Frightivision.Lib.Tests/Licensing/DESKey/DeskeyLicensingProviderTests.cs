using Frightivision.Lib.Tests.Licensing.DESKey;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace FrightVision.Licensing.DESKey.Tests
{
    [TestClass()]
    public class DeskeyLicensingProviderTests
    {
        private static byte[] MagicSalt = new byte[64] { 52, 0, 100, 0, 54, 0, 53, 0, 57, 0, 99, 0, 100, 0, 99, 0, 101, 0, 100, 0, 97, 0, 48, 0, 52, 0, 97, 0, 51, 0, 48, 0, 98, 0, 51, 0, 48, 0, 53, 0, 50, 0, 50, 0, 50, 0, 54, 0, 52, 0, 97, 0, 98, 0, 50, 0, 57, 0, 49, 0, 50, 0, 53, 0 };
    
        private readonly Guid FrightVisionRackCustomerID = Guid.Parse("d95f76d5-e2f9-46a7-9c21-9ff9ea3176eb");

        //key, id, seed, access, expiry
        [TestMethod]
        [DataRow("0431323334026C6A01B301070130")]
        public void Dongle_Correct_Expiry_Date_Salt_And_Config(string rawConfigString)
        {
            byte[] configBytes = Convert.FromHexString(rawConfigString);
            string encryptedString = Crypt(configBytes);
            DateTime programmedExpiryDate = DateTime.Parse("1/1/2024 13:50:01");

            Debug.WriteLine($"{nameof(Dongle_Correct_Expiry_Date_Salt_And_Config)} - Registry String: {encryptedString}");

            DummyDongleConfigSource configSource = new(encryptedString);
            DeskeyLicensingProvider license = new(configSource);

            Assert.IsTrue(programmedExpiryDate > DateTime.Now);

            license.Activate();

            Assert.AreEqual(true, license.IsActive);
            Assert.AreEqual(null, license.Message);
            Assert.AreEqual(programmedExpiryDate, license.ExpiryDate);
        }

        [TestMethod]
        public void Dongle_With_Factory_Production_Credentials_Test()
        {
            DateTime FrightVisionRackExpiryDate = DateTime.Parse("2024/02/14 00:00:00");

            byte[] configBytes = Utils.MakeConfigurationBytes(
                id: "u,".ToBytes(),
                pkey: new byte[] { 0x31, 0x32, 0x33, 0x34},
                seed: 179,
                access_addr: 0x07,
                expiry_add: 0x30,
                customer_id_addr: 0x69,
                customerId: FrightVisionRackCustomerID.ToByteArray());

            string encryptedString = Crypt(configBytes);

            Debug.WriteLine($"{nameof(Dongle_With_Factory_Production_Credentials_Test)} - Registry String: {encryptedString}");

            DummyDongleConfigSource configSource = new(encryptedString);
            DeskeyLicensingProvider license = new(configSource);

            Assert.IsTrue(FrightVisionRackExpiryDate > DateTime.Now);   

            license.Activate();

            Debug.WriteLine($"{nameof(Dongle_With_Factory_Production_Credentials_Test)} - License Message: {license.Message ?? "None"}");

            Assert.AreEqual(true, license.IsActive);
            Assert.AreEqual(null, license.Message);
            Assert.AreEqual(FrightVisionRackExpiryDate, license.ExpiryDate);
        }

        /* 
         * Incorrect salt
         * empty config string
         * wrong data types in config string
         * empty values in config string
         * missing fields in config string
         * wrong key/customerid
         */ 

        private static string Crypt(byte[] text)
        {
            return Convert.ToBase64String(
                ProtectedData.Protect(
                    text,
                    optionalEntropy: MagicSalt,
                    scope: DataProtectionScope.LocalMachine));
        }
    }
}