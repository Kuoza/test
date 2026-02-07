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

        public override bool InitSocket()
        {
            return true;
        }

        public override bool? ReadIsFlashErasing()
        {
            return false;
        }

        public override Signals[] ReadFlashPages(int address, int startPage, int pages, ref int pagesRead)
        {
            // return this.ReadFlashPagesRandom(address, startPage, pages, ref pagesRead);
            return this.ReadFlashPagesSamePlaces(address, startPage, pages, ref pagesRead);
        }

        public Signals[] ReadFlashPagesRandom(int address, int startPage, int pages, ref int pagesRead)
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
                    int rnd = (int)(Now.Ticks % 1000);
                    int v = rnd / 3 + i;
                    int vX = v, vY = v, vZ = v;
                    if (rnd > 990)      
                    {
                        vX = vY = rnd + i;     
                    } else if (rnd > 980)
                    {
                        vX = rnd + i;
                    } else if (rnd > 970)       // 3% cases of alarms
                    {
                        vY = rnd + i;
                    }
                    //v = newTick;
                    Sigs[i].AllSignals = new int[] { vX, vY, vZ - 400, 1000 };
                }
                return Sigs;
            }
            else return new Signals[0];
        }

        public Signals[] ReadFlashPagesSamePlaces(int address, int startPage, int pages, ref int pagesRead)
        {
            DateTime Now = DateTime.Now;

            if ((this == App.DeviceL && App.HVInquiry.Hl_last < App.HVInquiry.Hr_last) || (this == App.DeviceR && App.HVInquiry.Hr_last < App.HVInquiry.Hl_last))   //1.0.0.17
            {
                this.Modbus.LastModbusResult = ModbusResult.NoAnswer;
                return null;
            }
            else
            {

                int newTick = (int)((Now - StartTime).TotalMilliseconds / 400);
                if (newTick > oldTick)
                {
                    oldTick = newTick;
                    Signals[] Sigs = new Signals[40];
                    for (int i = 0; i < 40; i++)
                    {
                        Sigs[i] = new Signals();
                        int rnd = (int)(Now.Ticks % 1000);
                        int v = rnd / 30 + i;
                        int vX = v, vY = v, vZ = v;
                        if (Math.Abs(App.HVInquiry.Hl_last + 50.0) < 3.0)
                        {
                            //vX = vY = 900;
                            vX = 900;
                        }
                        if (Math.Abs(App.HVInquiry.Hl_last + 100.0) < 3.0)
                        {
                            vX = 800;
                        }
                        if (Math.Abs(App.HVInquiry.Hl_last + 150.0) < 3.0)
                        {
                            vY = 700;
                        }

                        //v = newTick;
                        Sigs[i].AllSignals = new int[] { vX, vY, vZ - 400, 1000 };
                    }
                    return Sigs;
                }
                else return new Signals[0];
            }
       }

        public override Signals[][] ReadManyFlashPages(int address, int startPage1, int pages1, int startPage2, int pages2, ref int pagesRead1, ref int pagesRead2)
        {
            pagesRead2 = 0;
            return new Signals[][] {
                this.ReadFlashPages(address, startPage1, pages1, ref pagesRead1),
                new Signals[0]
                    };
            //return base.ReadManyFlashPages(address, startPage1, pages1, startPage2, pages2, ref pagesRead1, ref pagesRead2);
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
