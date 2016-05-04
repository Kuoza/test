using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class TimeElapsed_0
    {
        private DateTime t0;

        public TimeElapsed_0()
        {
            t0 = DateTime.Now;
        }

        public TimeSpan Elapsed()
        {
            DateTime t1 = DateTime.Now;
            TimeSpan e = (t1 - t0);
            t0 = t1;
            return e;
        }
    }

    public class TimeElapsed
    {
        private Stopwatch t0;

        public TimeElapsed()
        {
            t0 = new Stopwatch();
            t0.Start();
        }

        public TimeSpan Elapsed()
        {
            DateTime t1 = DateTime.Now;
            TimeSpan e = t0.Elapsed;
            t0.Restart();
            return e;
        }

        public TimeSpan ElapsedWoRestart()
        {
            return t0.Elapsed;
        }
    }
}
