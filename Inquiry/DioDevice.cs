using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AtmelDevice;
using System.IO;

namespace Karst
{
    public class DioDevice
    {
        /// <summary>
        /// Название COM-порта
        /// </summary>
        public string ComPortNumber { get; set; }
        /// <summary>
        /// Частота опроса по COM-порту
        /// </summary>
        public uint BaudRate { get; set; }

        // дескриптор COM-порта
        protected IntPtr Port;
        /// <summary>
        /// Открыт ли COM-порт
        /// </summary>
        public bool PortOpened = false;

        // module address
        public string IpcConAddress = "01";

        public uint UpLMask = 0x01;
        public uint UpRMask = 0x02;
        public uint ModeRevisionMask = 0x04;
        public uint RelayControlMask = 0x08;

        public bool UpLInverse = false;
        public bool UpRInverse = false;
        public bool ModeRevisionInverse = false;
        public bool RelayControlInverse = false;

        // поток, ассоциированный с COM-портом или NetworkStream
        protected Stream Stream;

        protected const int ReadIntervalTimeout = 40;
        protected const int ReadTotalTimeoutConstant = 500;//1.0.0.9
        protected const int WriteTotalTimeoutConstant = 40;

        protected bool _UpL = false;
        protected bool _UpR = false;
        protected bool _ModeRevision = false;
        protected bool _RelayControl = false;

        public bool UpL { get { return (UpLInverse)? !_UpL : _UpL; } }
        public bool UpR { get { return (UpRInverse)? !_UpR : _UpR; } }
        public bool ModeRevision { get { return (ModeRevisionInverse)? !_ModeRevision : _ModeRevision; } }
        public bool RelayControl { get { return (RelayControlInverse)? !_RelayControl : _RelayControl; } }

        protected bool _ForbiddenState = false;
        /// <summary>
        /// Состояние реле "Запрет пуска"
        /// </summary>
        public bool ForbiddenState
        {
            get
            {
                return _ForbiddenState;
            }
        }

        protected DateTime _LastReceivedDate = new DateTime();
        /// <summary>
        /// datetime of last received package
        /// </summary>
        public DateTime LastReceivedDate { get { return _LastReceivedDate; } }


        public DioDevice()
        {
            BaudRate = 9600;
        }

        /// <summary>
        /// Инициализация COM-порта
        /// </summary>
        /// <returns></returns>
        public virtual bool InitCommPort()
        {
            // открытие порта
            Port = Win32.CreateFile(@"\\.\" + ComPortNumber, Win32.GENERIC_READ | Win32.GENERIC_WRITE, 0, IntPtr.Zero,
                Win32.OPEN_EXISTING, 0, IntPtr.Zero);
            if (Port == (IntPtr)Win32.INVALID_HANDLE_VALUE) return false;

            PortOpened = true;
            //if (Win32.SetupComm(Port, 4096, 4096) == 0) return false;

            DCB dcb = new DCB();
            if (Win32.GetCommState(Port, dcb) == 0) return false;
            dcb.BaudRate = this.BaudRate;
            dcb.ByteSize = 8;
            dcb.Parity = 0;
            dcb.StopBits = 0;
            if (Win32.SetCommState(Port, dcb) == 0) return false;

            if (!Win32.SetCommTimeouts(Port, ReadIntervalTimeout, ReadTotalTimeoutConstant, WriteTotalTimeoutConstant))
                return false;

            Win32.SetCommMask(Port, Win32.EV_TXEMPTY);

            this.Stream = new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(Port, true), FileAccess.ReadWrite);

            return true;
        }

        /// <summary>
        /// Закрытие COM-порта
        /// </summary>
        /// <returns></returns>
        public virtual bool ClosePort()
        {
            bool res = (Win32.CloseHandle(Port) > 0);
            Port = IntPtr.Zero;
            PortOpened = false;
            return res;
        }

        public virtual bool SetStartForbState(bool forbidden)
        {
            this._ForbiddenState = forbidden;

            //Console.Beep(400, 2000);

            return this.UpdateState();
        }

        private object lockObj = new object();

        public virtual bool ReadState()
        {
            string post = "@" + IpcConAddress + "\r";
            // send command to module
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(post);
            byte[] readBuf = new byte[250];
            int read = 0;
            lock (lockObj)
            {
                // send post
                Stream.Write(bytes, 0, bytes.Length);
                // get module answer
                read = Stream.Read(readBuf, 0, readBuf.Length);
            }
            // check module answer
            if (read >= 6 && readBuf[read - 6] == '>' && readBuf[read - 1] == '\r')
            {
                string sData1 = System.Text.Encoding.UTF8.GetString(readBuf, read - 5, 2);
                string sData2 = System.Text.Encoding.UTF8.GetString(readBuf, read - 3, 2);
                try
                {
                    int outputState = int.Parse(sData1, System.Globalization.NumberStyles.HexNumber);
                    // TODO: inverse inputs, add setting
                    int inputState = int.Parse(sData2, System.Globalization.NumberStyles.HexNumber);
                    this._UpL = (inputState & this.UpLMask) > 0;
                    this._UpR = (inputState & this.UpRMask) > 0;
                    this._ModeRevision = (inputState & this.ModeRevisionMask) > 0;
                    this._RelayControl = (inputState & this.RelayControlMask) > 0;

                    this._LastReceivedDate = DateTime.Now;
                }
                catch (SystemException)
                {
                    return false;
                }
                return true;
            }
            else
                return false;
        }

        protected virtual bool UpdateState()
        {
            // module address
            int outputState = (_ForbiddenState) ? 1 : 0;
            string digitalOutput = outputState.ToString("X2");
            string post = "@" + IpcConAddress + digitalOutput + "\r";
            // send command to module
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(post);
            byte[] readBuf = new byte[250];
            int read = 0;
            lock (lockObj)
            {
                Stream.Write(bytes, 0, bytes.Length);
                // get module answer
                read = Stream.Read(readBuf, 0, readBuf.Length);
            }
            // check module answer
            if (read >= 2 && readBuf[read - 2] == '>' && readBuf[read - 1] == '\r')
                return true;
            else
                return false;
        }

        private string getCheckSum()
        {
            return "";
        }
    }
}
