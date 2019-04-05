using AtmelDevice;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    /// <summary>
    /// Связь с Modbus SSI-RS485 для чтения скорости и положения
    /// </summary>
    public class SSI_HVDevice : HVDevice 
    {
        public SSI_HVDevice()
        {
            BaudRate = 115200;
            _CanReadHVSimultaneous = true;
            Modbus.AutoClearBuffers = false;

            // read port immediately
            this.ReadIntervalTimeout = Win32.MAXDWORD;
            this.ReadTotalTimeoutConstant = 0;

            this._ProcessingNeeded = true;
        }


        /// <summary>
        /// Адрес Modbus in broadcast post
        /// </summary>
        public byte ModbusAddress = 0;

        /// <summary>
        /// Буфер для ответа
        /// </summary>
        private byte[] answer = new byte[4096];

        /// <summary>
        /// Indicator of package, [0, 16, 0, 0, 0, 4, 8, 10bytes more]
        /// </summary>
        private byte[] indicator = new byte[] { 0, 16, 0, 0, 0, 4, 8 } ;
        private int postLength = 17;

        public override bool ReadHV(out int Hsk, out int Vsk)
        {
            Hsk = 0; Vsk = 0;

            // read everything we have in buffer immediately
            int read = Stream.Read(answer, 0, answer.Length);
            if (read >= postLength)
            {
                // look for package 
                read -= postLength - indicator.Length;      // = 10
                read -= 1;
                int ii = indicator.Length - 1;
                while (read >= 0 && ii >= 0)
                {
                    if (answer[read] == indicator[ii])
                    {
                        // continue to look for indicator in reverse order
                        ii--;
                        if (ii < 0)
                        {
                            // seems like we found package, check CRC
                            byte[] crc = Modbus.CRC(answer, read, postLength - 2);
                            if ((crc[0] != answer[read + postLength - 2]) || (crc[1] != answer[read + postLength - 1]))
                            {
                                // bad CRC, search next
                                ii = indicator.Length - 1;
                            }
                        }
                    } else
                    {
                        // search for indicator again from its ending
                        ii = indicator.Length - 1;
                    }
                    read--;
                }
                if (ii < 0)
                {
                    // indicator array is found fully
                    // move `read` index forward
                    read += indicator.Length + 1;
                    
                    Hsk = answer[read] << 24 | answer[read + 1] << 16 | answer[read + 2] << 8 | answer[read + 3];
                    Vsk = answer[read + 4] << 24 | answer[read + 5] << 16 | answer[read + 6] << 8 | answer[read + 7];

                    this._LastReceivedDate = DateTime.Now;
                    return true;
                }
                else
                {
                    // we received data but package was not found
                    return false;
                }
            }
            else
            {
                // no data in com's answer
                // remember the date
                return false;
            }
        }
    }
}
