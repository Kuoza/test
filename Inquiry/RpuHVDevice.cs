using AtmelDevice;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    /// <summary>
    /// Связь непосредственно с РПУ для чтения скорости и положения
    /// </summary>
    public class RpuHVDevice : HVDevice 
    {
        public RpuHVDevice()
        {
            BaudRate = 9200;
            _CanReadHVSimultaneous = true;
            Modbus.AutoClearBuffers = false;
        }

        /// <summary>
        /// Виртуальный адрес при обращении к РПУ по протоколу Modbus
        /// </summary>
        public byte ModbusAddress = 17;

        /// <summary>
        /// Буфер для ответа
        /// </summary>
        private byte[] answer = new byte[64];

        public override bool ReadHV(out int Hsk, out int Vsk)
        {
            Hsk = 0; Vsk = 0;
            // подготовка посылки
            byte[] post = Modbus.PackReadRegs(ModbusAddress, 256, 3);
            int i, read;
            // отправка
            if ((Modbus.Post(Stream, post, answer, out i, out read) == ModbusResult.BadCRC) && (read == 11))
            {
                i = 3;
                Vsk = (short)(answer[i + 1] << 8 | answer[i]);
                Hsk = answer[i + 5] << 24 |  answer[i + 4] << 16 | answer[i + 3] << 8 | answer[i + 2];

                this._LastReceivedDate = DateTime.Now.AddTicks(-this.Modbus.WaitForAnswer.Ticks / 2);
                return true;
            }
            else return false;
        }
    }
}
