using Microsoft.Win32;

namespace FrightVision.Licensing.DESKey
{
    public class RegistryDongleConfigSource : IDongleConfigSource
    {
        public const string RegistryPath = @"SOFTWARE\Videobooth\FrightVision";

        private string _regKey;

        public RegistryDongleConfigSource(string registryKeyName)
        {
            _regKey = registryKeyName;
        }

        public string GetConfigurationString()
        {
            if (RegistryKeyExists() == false)
            {
                throw new LicensingException("Frightvision was not installed correctly");
            }

            return (string)Registry.LocalMachine.OpenSubKey(RegistryPath)!.GetValue(_regKey)!;
        }

        public bool RegistryKeyExists()
        {
            return Registry.LocalMachine.OpenSubKey(RegistryPath) is RegistryKey k &&
                   string.IsNullOrEmpty(k.GetValue(_regKey) as string) == false;
        }

        public void SetConfiguration(string configString)
        {
            if (RegistryKeyExists() == false)
            {
                RegistryKey newKey = Registry.LocalMachine.CreateSubKey(RegistryPath);

                newKey.SetValue(_regKey, configString);
            }
            else
            {
                Registry.LocalMachine.OpenSubKey(RegistryPath)!.SetValue(_regKey, configString);
            }
        }
    }
}
