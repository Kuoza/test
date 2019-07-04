using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class VirtualHVDevicePlaceholder : VirtualHVDevice
    {
        public VirtualHVDevicePlaceholder()
        {

        }

        public override bool ReadHV(out int Hsk, out int Vsk)
        {
            Hsk = 0;
            Vsk = 0;

            return false;
        }
    }
}
