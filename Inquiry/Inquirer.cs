using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace Karst
{
    public enum InquirerStatus { Ok, InitConnectionError, Initialization, NoConnection, FlashEraseNeeding, FlashErasing, Downloading }

    public abstract class Inquirer
    {
        /// <summary>
        /// Длина массивов сбора данных
        /// </summary>
        //public int Length = 65536;   // ~10 мин.  = 2 ^ 16 - 1
        public int Length = 4194304;   // = 2 ^ 22 (41943 сек ~ 11 hours)    (32 Мб = 131072 страниц * 0.3 сек = 39321,6 сек)
        /// <summary>
        /// Очередной индекс в массивах для сбора данных
        /// </summary>
        public long Index { get; set; }
        /// <summary>
        /// Время между ближайшими индексами данных, мс, по умолчанию 50 Гц
        /// </summary>
        public int Resolution = 20;

        /// <summary>
        /// Время начала опроса, соответствует 0-му индексу
        /// </summary>
        public DateTime StartTime { get; set; }

        private DateTime LastCheckTime;

        /// <summary>
        /// Название опросчика (для лог-сообщений)
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Вести ли опрос
        /// </summary>
        protected volatile bool DoInquiry = true;

        public InquirerStatus Status = InquirerStatus.Ok;

        public Inquirer()
        {
            Index = 0;
            LastCheckTime = DateTime.Now;
        }

        public abstract event EventHandler<DataRecievedEventArgs> DataReceived;

        /// <summary>
        /// Остановить работу потока
        /// </summary>
        public void Stop()
        {
            DoInquiry = false;
        }

        public abstract void Start();

        /// <summary>
        /// Ожидание, пока не наступит время StartTime
        /// </summary>
        public void WaitForStart()
        {
            while (StartTime > DateTime.Now) Thread.Sleep(10);
        }

        /// <summary>
        /// TODO: Проверять изменение системного времени
        /// </summary>
        public void CheckTimeChange()
        {
            DateTime Now = DateTime.Now;
            TimeSpan diff = Now - LastCheckTime;    // разница
            if (Math.Abs(diff.TotalSeconds) > 10)
            {
                // дейстовать, если разница более 10 сек.
                //App.AccelInquiryL.StartTime = App.AccelInquiryR.StartTime = App.HVInquiry.StartTime = this.StartTime + diff;
            }
            // !! ЕЩЕ был косяк, что при выходе на докачку происходит LagFlashPage > FlashPage  - использовать это?
            LastCheckTime = Now;
        }

        /// <summary>
        /// Вычисляет индекс в массиве, соответствующий заданному времени, относительно StartTime
        /// </summary>
        /// <param name="dt"></param>
        /// <returns></returns>
        public long GetActualIndex(DateTime dt)
        {
            return (long)((dt - StartTime).TotalMilliseconds / Resolution);
        }

        /// <summary>
        /// Вычисляет актуальный индекс в массиве, соответствующий текущему времени, относительно StartTime
        /// </summary>
        /// <returns></returns>
        public long GetActualIndex()
        {
            return GetActualIndex(DateTime.Now);
        }

        /// <summary>
        /// Возвращает метку времени, соответствующую заданному индексу
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public DateTime GetIndexTime(long index)
        {
            return (StartTime.AddMilliseconds(index * Resolution));
        }

        /// <summary>
        /// Возвращает отставание данных по времени относительно текущего системного времени
        /// </summary>
        /// <returns></returns>
        public TimeSpan GetDataLagTime()
        {
            return (DateTime.Now - GetIndexTime(Index));
        }

        /// <summary>
        /// Переводит число индексов во временной промежуток
        /// </summary>
        /// <param name="indexes"></param>
        /// <returns></returns>
        public TimeSpan Indexes2Time(long indexes)
        {
            return new TimeSpan(indexes * Resolution * 10000);
        }
    }
}
