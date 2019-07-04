using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AtmelDevice;

namespace Karst
{
    public class VirtualDevicePlaceholder : VirtualDevice
    {
        public VirtualDevicePlaceholder() : base()
        {
        }

        public override Signals[] ReadFlashPages(int address, int startPage, int pages, ref int pagesRead)
        {
            return new Signals[0];
        }        
    }
}
