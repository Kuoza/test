using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class VirtualHVDevice : HVDevice
    {
        private DateTime StartTime;

        public VirtualHVDevice()
        {
            _CanReadHVSimultaneous = true;
            StartTime = DateTime.Now;
        }

        public override bool InitCommPort()
        {
            return true;
        }

        public override bool ClosePort()
        {
            return true;
        }

        public override bool ReadHV(out int Hsk, out int Vsk)
        {
            DateTime Now = DateTime.Now;
            int ticks = (int)((Now - StartTime).TotalMilliseconds / 100);   // 0.1sec quantums
            int period = 600;   // 60 sec period
            int ta = (ticks % period);   // diagram absolute time
            int t = ta % 100;   //  diagram relative range time
            
            int sign = 1;
            if (ta >= period / 2) { ta -= period / 2; sign = -1; }

            if (ta < 100)        {   Vsk = t * 10;   Hsk = (Vsk / 2) * t; }
            else if (ta < 200) { Vsk = 1000; Hsk = 1000 / 2 * 100 + 1000 * t; }
            else { Vsk = 1000 - t * 10; Hsk = 1000 * 100 * 3 / 2 + (1000 + Vsk) / 2 * t; }

            Vsk *= sign * -1;
            Hsk *= sign;
            if (sign < 0) Hsk = 1000 * 100 * 2 + Hsk;

            Hsk = -Hsk;

            return true;
        }
    }
}
