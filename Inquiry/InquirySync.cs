using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class InquirySync
    {
        public bool Enabled { get; set; }

        /// <summary>
        /// helper to run main method thread-safety
        /// </summary>
        private object lockObject = new object();

        private AccelInquiry ActiveInquirer = null;
        private bool ActiveWorks = false;

        public bool IsActive(AccelInquiry inquirer)
        {
            if (!this.Enabled) return true;
            return (inquirer == this.ActiveInquirer);
        }

        public bool HandleConnection(AccelInquiry inquirer)
        {
            // always return true if it's disabled
            if (!this.Enabled) return true;

            // thread-safe
            lock (lockObject)
            {
                // allow for the first time
                if (this.ActiveInquirer == null)
                {
                    this.ActiveInquirer = inquirer;
                    this.ActiveWorks = true;
                    return true;
                }

                // called thread is active
                if (this.ActiveInquirer == inquirer)
                {
                    // check status, if it's good - continue to work
                    if (this.ActiveWorks 
                        && (inquirer.Status == InquirerStatus.Ok || inquirer.Status == InquirerStatus.Downloading) 
                        && inquirer.Device.Modbus.LastModbusResult == AtmelDevice.ModbusResult.OK)
                    {
                        this.ActiveWorks = true;
                        return true;
                    }
                    else
                    {
                        // bad status - allow to pass control to another threads
                        this.ActiveWorks = false;
                        // close connection
                        if (inquirer.Device.Initialized) inquirer.Device.Close();
                        // forbid inquiry for called thread
                        return false;
                    }
                }
                else
                {
                    // called thread is not active
                    if (this.ActiveWorks)
                    {
                        return false;
                    }
                    else
                    {
                        // switch to called thread
                        this.ActiveInquirer = inquirer;
                        this.ActiveWorks = true;
                        // init connection
                        //inquirer.Device.Init();
                        return true;
                    }
                }
            }
        }
    }
}
