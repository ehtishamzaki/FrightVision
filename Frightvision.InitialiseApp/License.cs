using FrightVision.Licensing.DESKey;
using System.Reflection;
using System.Runtime.Intrinsics.Arm;
using static System.Net.Mime.MediaTypeNames;
using System.Security.Cryptography;
using Microsoft.Win32;
using System.Security.Principal;

namespace Frightvision.InitialiseApp
{
    internal static class License
    {
        private static DeskeyAppSettings _settings;

        static License()
        {
            _settings = new DeskeyAppSettings();
        }

        internal static void Init()
        {
            Console.WriteLine("Initialising DESkey Dongle with details:");

            try
            {
                foreach (var prop in _settings.GetType().GetProperties())
                {
                    if (prop.PropertyType == typeof(Microsoft.Extensions.Configuration.IConfigurationSection))
                    {
                        continue;
                    }

                    object p = prop.GetValue(_settings) ?? string.Empty;
                    string value = 
                        (prop.PropertyType == typeof(byte[])) 
                        ? $"{BitConverter.ToString((byte[])p)}"
                        : (prop.PropertyType == typeof(ushort) || prop.PropertyType == typeof(byte))
                        ? $"0x{p:X4}"
                        : p.ToString() ?? string.Empty;


                    Console.WriteLine($"- {prop.Name}: {value}");
                }
            }
            catch (Exception ex) 
            {
                Console.WriteLine($"There was a problem while getting the dongle settings: {ex}");

                return;
            }

            Guid customerId = _settings.CustomerId ?? Guid.NewGuid();

            if (_settings.CustomerId is null) 
            {
                Console.WriteLine($"No valid Customer ID was supplied, will use generated value: '{customerId}'");
            }

#if RELEASE

            WindowsPrincipal principal = new (WindowsIdentity.GetCurrent());
            bool isAdmin = principal.IsInRole(WindowsBuiltInRole.Administrator);

            if (isAdmin == false)
            {
                Console.WriteLine("This feature requires Registry Access and should be run as Administrator");

                return;
            }
#endif

            Console.WriteLine("\nPress 'Y' to continue");

            while (Console.ReadKey(intercept: true).Key != ConsoleKey.Y) { }

            #region Find Dongle

            DK2 dongle = new();

            if (dongle.DriverInstalled() == false)
            {
                Console.WriteLine("The DESkey drivers are not installed, aborting..");

                return;
            }

            ushort dataReg = dongle.Find(_settings.Id, _settings.PrivateKey);

            if (dataReg == 0x0000)
            {
                Console.WriteLine("Could not find a DESkey dongle with the supplied credentials. Aborting..");

                return;
            }

            Console.WriteLine($"Dongle found with register 0x{dataReg:X4}");

            #endregion // Find Dongle

            #region Check for ovewrite

            Guid exisiting = Guid.Empty;
            bool overwritePrmpt;

            try
            {
                byte[] customerIdBuffer = new byte[16];

                dongle.ReadMemory(dataReg, _settings.Id, _settings.Seed, _settings.CustomerIdAddress, customerIdBuffer, (ushort)customerIdBuffer.Length);

                //A factory-fresh dongle should have random data in this region
                //Which means parsing a Guid should fail, but is not guarannteed
                //This might prompt for an overwrite confirmation even on a blank
                //dongle, but that's not the end of the world
                exisiting = new Guid(customerIdBuffer);

                if (exisiting == Guid.Empty)
                {
                    throw new ArgumentException();
                }

                Console.WriteLine($"Found an existing customer ID: {exisiting}");

                overwritePrmpt = true;
            }
            catch (ArgumentException)
            {
                overwritePrmpt = false;

                Console.WriteLine("Dongle is uninitialised");
            }
            
            if (overwritePrmpt) 
            {
                Console.WriteLine("Do you want to overwrite the customer data for this dongle? (y/n)");

                ConsoleKey promptKey;

                do
                {
                    promptKey = Console.ReadKey().Key;

                } while (promptKey != ConsoleKey.Y && promptKey != ConsoleKey.N) ;

                if (promptKey == ConsoleKey.N)
                {
                    Console.WriteLine("Aborted.");

                    return;
                }
            }

            #endregion // Check for ovewrite

            #region Check Password

            Console.WriteLine("Please enter the dongle password to continue:");

            int retries = 3;

        passwordEntry:

            var pass = string.Empty;
            ConsoleKey key;
            
            do
            {
                var keyInfo = Console.ReadKey(intercept: true);
                key = keyInfo.Key;

                if (key == ConsoleKey.Backspace && pass.Length > 0)
                {
                    Console.Write("\b \b");
                    pass = pass[0..^1];
                }
                else if (!char.IsControl(keyInfo.KeyChar))
                {
                    Console.Write("*");
                    pass += keyInfo.KeyChar;
                }
            } while (key != ConsoleKey.Enter);

            Console.WriteLine();

            //Do a trial write to private memory to check the password

            //Random choose a byte in the private memory region
            ushort randoAddress = (ushort)new Random().Next(0x10, 0xCF);
            byte[] response = new byte[1];

            try
            {
                const byte TestByte = 0xAA;

                dongle.WriteMemory(dataReg, _settings.Id, _settings.Seed, randoAddress, new byte[] { TestByte }, 1, pass.ToBytes());
                dongle.ReadMemory(dataReg, _settings.Id, _settings.Seed, randoAddress, response, 1);

                if (response[0] != TestByte)
                {
                    response[0] = 0x00;
                    throw new Exception();
                }

                Console.WriteLine("Password is good");
            }
            catch
            {
                Console.WriteLine("Dongle write failed");
                
                if (retries == 1)
                {
                    Console.WriteLine("Too many password attempts, goodbye!");

                    return;
                }
                else
                {
                    retries--;

                    Console.WriteLine("Please re-enter password");

                    goto passwordEntry;
                }
            }

            #endregion // Check Password

            #region Write Dongle

            Console.WriteLine("Writing License to dongle");

            try
            {
                //We have to write-read everything as the write method doesn't report failure
                byte[] validWriteResponse = new byte[32];

                //write customer ID
                byte[] customerIdBytes = customerId.ToByteArray();
                dongle.WriteMemory(dataReg, _settings.Id, _settings.Seed, _settings.CustomerIdAddress, customerIdBytes, (ushort)customerIdBytes.Length, pass.ToBytes());
                dongle.ReadMemory(dataReg, _settings.Id, _settings.Seed, _settings.CustomerIdAddress, validWriteResponse, (ushort)customerIdBytes.Length);

                if (customerIdBytes.SequenceEqual(validWriteResponse.Take(customerIdBytes.Length)) == false)
                {
                    throw new Exception($"Customer ID write failed to address 0x{_settings.CustomerIdAddress:X4}");
                }

                //write expiry date
                byte[] dateBuffer = BitConverter.GetBytes(_settings.ExpiryDate.ToFileTimeUtc());
                dongle.WriteMemory(dataReg, _settings.Id, _settings.Seed, _settings.ExpiryAddress, dateBuffer, (ushort)dateBuffer.Length, pass.ToBytes());
                dongle.ReadMemory(dataReg, _settings.Id, _settings.Seed, _settings.ExpiryAddress, validWriteResponse, (ushort)dateBuffer.Length);

                if (dateBuffer.SequenceEqual(validWriteResponse.Take(dateBuffer.Length)) == false)
                {
                    throw new Exception($"Expiry Date write failed to address 0x{_settings.ExpiryAddress:X4}");
                }

                //write last access to public memory
                dateBuffer = BitConverter.GetBytes(DateTime.Now.ToFileTimeUtc());
                dongle.WriteMemory(dataReg, _settings.Id, _settings.Seed, _settings.LastAccessAddress, dateBuffer, (ushort)dateBuffer.Length, Array.Empty<byte>());
                dongle.ReadMemory(dataReg, _settings.Id, _settings.Seed, _settings.LastAccessAddress, validWriteResponse, (ushort)dateBuffer.Length);

                if (dateBuffer.SequenceEqual(validWriteResponse.Take(dateBuffer.Length)) == false)
                {
                    throw new Exception($"Last Access Date write failed to address 0x{_settings.LastAccessAddress:X4}");
                }
            }
            catch (Exception e) 
            {
                Console.WriteLine($"There was a problem while writing to the dongle: {e}");

                return;
            }

            Console.WriteLine("Done!");

            #endregion // Write Dongle

            #region Write Registry

            RegistryDongleConfigSource registryConfig = new(registryKeyName: nameof(FrightVision));

            Console.WriteLine($"Writing Registry Configuration to {RegistryDongleConfigSource.RegistryPath}:{nameof(FrightVision)}");

            if (registryConfig.RegistryKeyExists())
            {
                Console.WriteLine("Existing Configuration in registry, press Y to overwrite (you probably should)");

                while (Console.ReadKey(intercept: true).Key != ConsoleKey.Y) { }
            }

            byte[] configBytes = Utils.MakeConfigurationBytes(_settings.Id, _settings.PrivateKey, _settings.Seed, _settings.LastAccessAddress, _settings.ExpiryAddress,
                                          _settings.CustomerIdAddress, customerId.ToByteArray());

            Console.WriteLine($"Writing configuration string : '{Convert.ToHexString(configBytes)}' as protected data");

            try
            {
                string encryptedConfig = 
                    Convert.ToBase64String(
                        ProtectedData.Protect(
                            configBytes,
                            optionalEntropy: new byte[64] { //Magic!
                                52, 0, 100, 0, 54, 0, 53, 0, 57, 0, 99, 0, 100, 0, 99, 0,
                                101, 0, 100, 0, 97, 0, 48, 0, 52, 0, 97, 0, 51, 0, 48, 0,
                                98, 0, 51, 0, 48, 0, 53, 0, 50, 0, 50, 0, 50, 0, 54, 0,
                                52, 0, 97, 0, 98, 0, 50, 0, 57, 0, 49, 0, 50, 0, 53, 0 },
                            scope: DataProtectionScope.LocalMachine));

                registryConfig.SetConfiguration(encryptedConfig);
            }
            catch (Exception e)
            {
                Console.WriteLine($"There was a problem while writing to the registry: {e}");

                return;
            }

            #endregion // Write Registry

            Console.WriteLine("License Initialisation Succesful!");
        }
    }
}
