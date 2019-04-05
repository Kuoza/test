using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AtmelDevice;
using System.IO;

namespace Karst
{
    public class HVDevice
    {
        /// <summary>
        /// Название COM-порта
        /// </summary>
        public string ComPortNumber { get; set; }
        /// <summary>
        /// Частота опроса по COM-порту
        /// </summary>
        public uint BaudRate { get; set; }

        protected bool _CanReadHVSimultaneous = false;
        /// <summary>
        /// Можно ли читать Hsk и Vsk одновременно за один запрос
        /// </summary>
        public bool CanReadHVSimultaneous { get { return _CanReadHVSimultaneous; } }

        protected bool _ProcessingNeeded = false;
        /// <summary>
        /// Requires processing
        /// </summary>
        public bool ProcessingNeeded { get { return _ProcessingNeeded; } }

        protected DateTime _LastReceivedDate = new DateTime();
        /// <summary>
        /// datetime of last received package
        /// </summary>
        public DateTime LastReceivedDate { get { return _LastReceivedDate; } }

        // дескриптор COM-порта
        protected IntPtr Port;
        /// <summary>
        /// Открыт ли COM-порт
        /// </summary>
        public bool PortOpened = false;

        public Modbus Modbus = new Modbus();

        // поток, ассоциированный с COM-портом или NetworkStream
        protected Stream Stream;

        protected uint ReadIntervalTimeout = 40;
        protected uint ReadTotalTimeoutConstant = 50;
        protected uint WriteTotalTimeoutConstant = 40;

        public HVDevice()
        {
            BaudRate = 9600;
            _CanReadHVSimultaneous = false;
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

        public virtual bool ReadHsk(out int Hsk)
        {
            throw new NotSupportedException();
        }

        public virtual bool ReadVsk(out int Vsk)
        {
            throw new NotSupportedException();
        }

        public virtual bool ReadHV(out int Hsk, out int Vsk)
        {
            if (CanReadHVSimultaneous)
                throw new NotSupportedException();
            throw new NotSupportedException();
        }
    }
}
