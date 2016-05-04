using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AtmelDevice;

namespace Karst
{
    public class VirtualDevice : DeviceAccel
    {
        private DateTime StartTime;
        private int oldTick = 0;
        public VirtualDevice()
        {
            StartTime = DateTime.Now;
        }

        public override bool InitCommPort(bool WaitBeforePortOpen)
        {
            return true;
        }

        public override Signals[] ReadFlashPages(int address, int startPage, int pages, ref int pagesRead)
        {
            DateTime Now = DateTime.Now;
            int newTick = (int)((Now - StartTime).TotalMilliseconds / 400);
            if (newTick > oldTick)
            {
                oldTick = newTick;
                Signals[] Sigs = new Signals[40];
                for (int i = 0; i < 40; i++)
                {
                    Sigs[i] = new Signals();
                    int v = Now.Millisecond + i;
                    //v = newTick;
                    Sigs[i].AllSignals = new int[] { v, v, v, 1000 };
                }
                return Sigs;
            }
            else return new Signals[0];
        }

        public override bool SetAdcParam(int AdcStep, int FastChannels, int ZeroA, int SlowChannels, int Kus)
        {
            return true;
        }

        public override bool StartMeasure(bool UseFlash)
        {
            return true;
        }

        public override bool StopMeasure()
        {
            return true;
        }

        public override int ReadFlashAddrWrite()
        {
            return 0;
        }

        public override bool? DoesFlashNeedErase()
        {
            return false;
        }

        public override bool SetAccelFilterParam(int AccelFreq, int FilterFreq)
        {
            return true;
        }
    }
}
