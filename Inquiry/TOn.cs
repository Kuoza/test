using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public enum TriggerMode { Off, On };

    /* The timer with delayed switching on.
     * Consider a bit. Triggers only once after delay
     */
    public class TOnOff
    {
        public TimeSpan delay = new TimeSpan();

        public bool previousState { get; set; }

        public DateTime OnFrom = new DateTime(0);

        public long DelayElapsedCount = 0;

        public TriggerMode TriggerMode {
            get
            {
                return (TriggerValue) ? TriggerMode.On : TriggerMode.Off;
            }
            set
            {
                TriggerValue = value == TriggerMode.On;
            }
        }
        private bool TriggerValue = true;

        public TOnOff(TimeSpan delay, TriggerMode triggerMode = TriggerMode.On, bool initialState = false)
        {
            this.previousState = initialState;
            this.delay = delay;
            this.TriggerMode = triggerMode;
        }

        public bool IsOn(bool newState)
        {
            bool result = false;
            if (newState == this.TriggerValue)
            {
                if (OnFrom.Ticks > 0)
                {
                    if (DateTime.Now - OnFrom > delay)
                    {
                        DelayElapsedCount++;
                        // trigger only once on the first condition fulfillment
                        result = (DelayElapsedCount == 1);
                    }
                }
                else
                {
                    // start timer
                    OnFrom = DateTime.Now;
                }
            }
            else
            {
                // reset counter of `delay` condition fulfillment
                DelayElapsedCount = 0;

                if (OnFrom.Ticks > 0)
                {   // reset timer that didn't trigger
                    OnFrom = new DateTime(0);
                }
            }

            this.previousState = newState;
            return result;
        }

    }
}
