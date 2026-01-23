using FrightVision.Licensing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Frightivision.Lib.Tests.Licensing.DESKey
{
    internal class DummyDongleConfigSource : IDongleConfigSource
    {
        public string ConfigString { get; set; }

        public DummyDongleConfigSource(string configString)
        {
            ConfigString = configString;
        }

        public string GetConfigurationString()
        {
            return ConfigString;
        }
    }
}
