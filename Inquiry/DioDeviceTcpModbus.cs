using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AtmelDevice;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows;

namespace Karst
{
    public class DioDeviceTcpModbus : DioDevice
    {

        public DioDeviceTcpModbus()
        {
            this.Modbus.HasEcho = false;
        }

        public static uint ReadTimeoutBeforeFirstByte = 250;

        /// <summary>
        /// IP-адрес и порт при соединении по TCP/IP
        /// </summary>
        public string IpEndPoint { get; set; }
        protected IPEndPoint ipe;
        protected Socket socket=null;   //v1.0.0.40 =null
        /// <summary>
        /// Открыто ли TCP соединение
        /// </summary>
        public bool Initialized = false;

        public Modbus Modbus = new Modbus();
        public byte ModbusAddr = 1;

        public override bool InitCommPort()
        {
            return this.InitSocket();
        }

        public override bool ClosePort()
        {
            return this.CloseSocket();
        }

        /// <summary>
        /// Открывает TCP-соединение
        /// </summary>
        /// <returns></returns>
        public virtual bool InitSocket()
        {
            try
            {
                string[] addr = IpEndPoint.Split(':');
                ipe = new IPEndPoint(IPAddress.Parse(addr[0]), Int32.Parse(addr[1]));
            }
            catch (SystemException)
            {
                throw new ArgumentException("Не удается разобрать ip-адрес. Проверьте настройки приложения.");
            }

            try
            {
                if (this.socket == null)    //v1.0.0.40
                    this.socket = new Socket(ipe.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                IAsyncResult result = this.socket.BeginConnect(ipe, null, null);
                bool success = result.AsyncWaitHandle.WaitOne((int)ReadTotalTimeoutConstant, true);
                if (!success)
                {
                    // connect timeout
                    socket.Close();
                    socket = null;  //v1.0.0.40
                    return false;
                }
                NetworkStream ns = new NetworkStream(socket);
                // TODO: Think about. ReadTime was set to ReadTotalTimeoutConstant
                ns.ReadTimeout = (int)ReadTimeoutBeforeFirstByte;
                ns.WriteTimeout = (int)WriteTotalTimeoutConstant;
                this.Modbus.ReadIntervalTimeout = (int)ReadIntervalTimeout;
                this.Modbus.ReadTimeoutBeforeFirstByte = (int)ReadTimeoutBeforeFirstByte;
                this.Stream = ns;
                Initialized = true;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Закрытие сокета
        /// </summary>
        /// <returns></returns>
        public bool CloseSocket()
        {
            // closing NetworkStream
            try
            {
                if (Stream != null) this.Stream.Close();
                if (socket != null)
                {
                    this.socket.Close();
                    socket = null;  //v1.0.0.40
                }
            }
            catch (IOException exc)
            {
                string msg = App.Logger.LogError(this.IpEndPoint + ": ОШИБКА при закрытии NetworkStream!", exc);
                MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError(this.IpEndPoint + ": КРИТИЧЕСКАЯ ОШИБКА при закрытии NetworkStream!", exc);
                MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            Initialized = false;
            return true;
        }


        private object lockObj = new object();

        public override bool ReadState()
        {
            // 4.5.2. 02 (0x02) Read Discrete Inputs
            byte[] bytes = Modbus.PackInMBAPHeader(Modbus.PackPost(ModbusAddr, 2, 0, 8, false));
            // ModbusResult res = Modbus.Post(Stream, post, answer, out DataIndex, out read);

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
            if (read >= 10 && readBuf[read - 10] == 1 && readBuf[read - 5] == 4)        // first byte = 1, size = 4
            {
                try
                {
                    int inputState = readBuf[read - 1];
                    // inverse happens in properties reading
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

        protected override bool UpdateState()
        {
            // what send to output
            int outputState = (_ForbiddenState) ? 0xFF00 : 0;
            // send command to module
            // 4.5.5. 05 (0x05) Write Single Coil
            byte[] bytes = Modbus.PackInMBAPHeader(Modbus.PackPost(ModbusAddr, 5, 0, (ushort)outputState, false));

            byte[] readBuf = new byte[250];
            int read = 0;
            lock (lockObj)
            {
                Stream.Write(bytes, 0, bytes.Length);
                // get module answer
                read = Stream.Read(readBuf, 0, readBuf.Length);
            }
            // check module answer
            if (read >= 12 && readBuf[read - 12] == 1 && readBuf[read - 5] == 5)    // addr = 1, func = 5
                return true;
            else
                return false;
        }

    }
}
