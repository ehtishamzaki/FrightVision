using FrightVision.Data;
using FrightVision.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FrightVision.Devices.RfidReaders
{
    public interface IReaderParameters
    {
        public void UpdateReaderEntity(ReaderConfigurationEntity entity);
    }
}
