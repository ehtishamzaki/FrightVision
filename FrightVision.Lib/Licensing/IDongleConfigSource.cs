using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Licensing
{
    public interface IDongleConfigSource
    {
        public string GetConfigurationString();
    }
}
