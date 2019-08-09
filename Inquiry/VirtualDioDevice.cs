using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class VirtualDioDevice : DioDevice
    {
        public override bool InitCommPort()
        {
            return true;
        }

        public override bool ReadState()
        {
            return true;
        }

        protected override bool UpdateState()
        {
            return true;
        }

        public override bool ClosePort()
        {
            return true;
        }
    }
}
