using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;
using System.IO;
using AtmelDevice;
using System.Collections;

namespace Karst
{
    public class AccelInquiry : Inquirer
    {
        public static bool DetailedLogs = false;

        public CycledArray<int> X;
        public CycledArray<int> Y;
        public CycledArray<int> Z;
        public double BatteryVolts;
        public byte BatteryPerc;    //v1.0.0.40

        public bool DoDownload = true;
        public bool DoSynchronize = true;
        public bool DoLogDownload = true;

        // 0,25 .. 0,4   60db
        //private double[] filtCoef = new double[] { 
        //    0.000492533899458843,
        //    -0.000819436175768393,
        //    -0.00131954365062016,
        //    0.00525848097442605,
        //    -0.00395864993713902,
        //    -0.00801067114611073,
        //    0.0201884663560991,
        //    -0.00921857399355925,
        //    -0.0303701683487472,
        //    0.058998863114677,
        //    -0.0144413294670837,
        //    -0.121012561730905,
        //    0.279043322501306,
        //    0.64930410934074,
        //    0.279043322501306,
        //    -0.121012561730905,
        //    -0.0144413294670837,
        //    0.058998863114677,
        //    -0.0303701683487472,
        //    -0.00921857399355925,
        //    0.0201884663560991,
        //    -0.00801067114611073,
        //    -0.00395864993713902,
        //    0.00525848097442605,
        //    -0.00131954365062016,
        //    -0.000819436175768393,
        //    0.000492533899458843
        //    };
        private double[] filtCoef = new double[] { 
    -0.00347971546329866,
    -0.00480727625834734,
    -0.00517091982678806,
    -0.00368348968463449,
    0.000512338239726317,
    0.00804307123172199,
    0.0191126614970045,
    0.0333667178610304,
    0.0498519142769118,
    0.0670918535585024,
    0.0832758212614728,
    0.0965309326183032,
    0.105227484835238,
    0.108257211706313,
    0.105227484835238,
    0.0965309326183032,
    0.0832758212614728,
    0.0670918535585024,
    0.0498519142769118,
    0.0333667178610304,
    0.0191126614970045,
    0.00804307123172199,
    0.000512338239726317,
    -0.00368348968463449,
    -0.00517091982678806,
    -0.00480727625834734,
    -0.00347971546329866
            };

    //            private double[] filtCoef = new double[] { 
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //0.09090909090909090909090909090909,
    //        };

        public int Xoffset { get; set; }
        public int Yoffset { get; set; }
        public int Zoffset { get; set; }

        /// <summary>
        /// Допустимый интервал в секундах, в течение которого нет соединения с устройством. По истечении времени - инициализация
        /// </summary>
        public int NoConnectionLegalSecs { get; set; }

        /// <summary>
        /// Сколько в кодах АЦП  1000mg
        /// </summary>
        public int Adc1000mg { get; set; }

        public int Xmap { get; set; }
        public int Ymap { get; set; }
        public int Zmap { get; set; }

        public string FilterParam1 { get; set; }
        public string FilterParam2 { get; set; }
        public string HWVersion { get; set; }   //1.0.0.22
        public string SWVersion { get; set; }   //1.0.0.22

        /// <summary>
        /// Знак для оси Z, позволяюющий ее инвертировать
        /// </summary>
        public int Zsign { get; set; }

        /// <summary>
        /// Время между выполнением двух циклов потока
        /// </summary>
        public TimeSpan LastCyclePeriod;

        /// <summary>
        /// Время между событиями получения данных
        /// </summary>
        public TimeSpan LastDataPeriod;

        /// <summary>
        /// Время между событиями получения данных
        /// </summary>
        public TimeSpan LastResponseTime;

        /// <summary>
        /// Объект для управления устройством
        /// </summary>
        internal DeviceAccel Device;

        internal InquirySync InquirySync;

        /// <summary>
        /// Сколько страниц флэш (256 б.) читаем за один запрос
        /// </summary>
        public int LagPagesPerRequest = 14;
        /// <summary>
        /// Задержка перед выполнением следующего цикла чтения данных (мс)
        /// </summary>
        public const int PauseBetweenPosts = 5;
        /// <summary>
        /// На сколько должно разбежаться время (мс), чтобы произошла синхронизация
        /// </summary>
        public int SyncTimeRange = 0;     // Resolution * 20 в конструкторе
        /// <summary>
        /// Время, когда произошла последняя синхронизация времени
        /// </summary>
        public DateTime LastSyncTime = DateTime.Now;
        /// <summary>
        /// Период времени между событияим синхронизации времени
        /// </summary>
        public TimeSpan MinSyncPeriod = new TimeSpan(0, 0, 30);     // синхронизация не чаще 1 раза за 30 сек.
        /// <summary>
        /// Общее количество страниц в контроллере
        /// </summary>
        public const int TotalPages = 65536 * 2;

        private int FlashAddr;
        private int FlashPage;
        /// <summary>
        /// Запаздывающая страница флэш (с нее идет докачка)
        /// </summary>
        private int LagFlashPage;
        /// <summary>
        /// Циклический массив флагов - закачана страница или нет (указателем является FlashPage)
        /// </summary>
        private CycledArray<bool> ReceivedPages = new CycledArray<bool>(TotalPages);
        /// <summary>
        /// Запаздывающая страница флэш в ReceivedPages с минимальным номером
        /// </summary>
        private int MinLagFlashPage = Int32.MaxValue;

        /// <summary>
        /// Индекс, с которого докачиваются данные
        /// </summary>
        public long LagIndex { get; set; }

        /// <summary>
        /// Количество измерительных каналов
        /// </summary>
        protected int Channels;

        /// <summary>
        /// Флаг, позволяющий перезапустить опрос
        /// </summary>
        protected bool DoRestartInquiry = false;

        /// <summary>
        /// Флаг, позволяющий перезагрузить контроллера
        /// </summary>
        protected bool DoReboot = false;

        /// <summary>
        /// Синтетическая проверка Докачки
        /// </summary>
        public bool DownloadModeDebug = false;

        /// <summary>
        /// Метка времени, когда произошла перезагрузка
        /// </summary>
        protected DateTime RebootTime = DateTime.MinValue;

        /// <summary>
        /// Флаг, останавливать ли замер по закрытию программы
        /// </summary>
        public bool DoStopWhenExit = false;

        /// <summary>
        /// Флаг, дающий команду останавить замер и заснуть
        /// </summary>
        protected bool DoStop = false;

        /// <summary>
        /// Короткое имя Inquirer для логов L/R
        /// </summary>
        public string ShortName;

        public DateTime NextMaxUpdate = new DateTime();

        public override event EventHandler<DataRecievedEventArgs> DataReceived;
        public event EventHandler<DataRecievedEventArgs> OldDataReceived;

        public AccelInquiry(DeviceAccel device)
        {
            Channels = Signals.SignalsCount;
            X = new CycledArray<int>(Length);
            Y = new CycledArray<int>(Length);
            Z = new CycledArray<int>(Length);

            Xmap = 0;
            Ymap = 1;
            Zmap = 2;

            Zsign = 1;

            // Digital filter (obsolette)
            /*
            // DSH accelerometer: 100Hz, axises enabled
            FilterParam1 = "01100111";
            // filter 50Hz (11), other bits - default
            FilterParam2 = "11000000";
             */

            // Analog filter
            FilterParam1 = "00001101";  // 13 = default
            FilterParam2 = "00000000";

            SyncTimeRange = Resolution * 20;
            
            Device = device;
            Status = InquirerStatus.Initialization;
        }

        /// <summary>
        /// Инициализирует устройство для опроса
        /// </summary>
        [Obsolete()]
        public void InitDevice()
        {
            // получить объект устройства 
            bool init = Device.InitCommPort(false);
            if (!init)
                throw new IOException("Невозможно открыть COM-порт " + Device.ComPortNumber + ".");

            // применяем новые параметры АЦП
            int Times = 2;
            while ((Times-- > 0) && (!Device.SetAdcParam(Resolution * 25, Signals.FastSignalsBin, 0, Signals.SlowSignalsBin, 1))) Thread.Sleep(PauseBetweenPosts);                
            
            if (Times == 0)
                throw new SystemException("Ошибка при установке связи с платой акселлеромента.");
        }

        private bool TryTimes(bool Condition, int RetryTimes)
        {
            int Times = RetryTimes + 1;
            while ((--Times > 0) && !Condition) Thread.Sleep(PauseBetweenPosts);
            if ((!DoInquiry) || (Times == 0)) return false;
            return true;
        }

        private void FillZeros(DateTime ToTime)
        {
            // новый индекс, до которого заполняем массивы нулями
            long newIndex = GetActualIndex(ToTime);
            // пропущенное - заполняем нулями
            for (long i = Index; i < newIndex; i++)
            {
                X[i] = 0; 
                Y[i] = 0; 
                Z[i] = 0;

                // TODO: in case of DEBUG mode - put download speed for left controller to graphs of right one
                if (DownloadModeDebug && this == App.AccelInquiryR)
                {
                    Z[i] = App.AccelInquiryL.Device.Modbus.BytesPerSecond;
                }
                // DEBUG END
            }
            // данные пропущены - запись в лог
            double skipSec = Indexes2Time(newIndex - Index).TotalSeconds;
            if (skipSec > 1.9)
                App.Logger.Log(this.Name, "Пропуск данных без возможности докачки, не будет докачено: " + skipSec.ToString("F2") + " сек.");

            // обновляем индекс, возбуждаем событие
            DataRecievedEventArgs drea = new DataRecievedEventArgs(Index, newIndex - Index);
            Index = newIndex;
            if (DataReceived != null) DataReceived(this, drea);
        }

        /// <summary>
        /// Полная последовательная инициализация устройства:
        /// открытие COM-порта, остановка возможно идущего замера, установка параметров АПЦ, запуск замера
        /// </summary>
        /// <returns></returns>
        public bool FullDeviceInit(out DateTime MeasureStartTime)
        {
            int RetryTimes = 2;     // число попыток выполнения операции
            MeasureStartTime = DateTime.MinValue;

            // закрыть/открыть COM-порт
            bool init = Device.Init();
            if (!init)
            {
                Status = InquirerStatus.InitConnectionError;
                return false;
            }

            // остановка замера (вдруг идет?)
            if (!TryTimes(
                Device.StopMeasure(), RetryTimes)) 
                return false;

            // установка параметров АЦП
            if (!TryTimes(
                Device.SetAdcParam(Resolution * 25, Signals.FastSignalsBin, 0, Signals.SlowSignalsBin, 0), RetryTimes)
                ) return false;

            // установка параметров фильтрации (цифровоЙ, аналоговый)
            if (!TryTimes(
                Device.SetAccelFilterParam(Convert.ToInt32(FilterParam1, 2), Convert.ToInt32(FilterParam2, 2)),
                RetryTimes)
                ) return false;

            //// чтение HW SW версий    1.0.0.22
            int hw, sw;
            TryTimes(
                Device.ReadVersionsHWSW(out hw, out sw),
                RetryTimes);
            HWVersion = (hw == -1) ? "   " : hw.ToString("D3");
            SWVersion = (sw == -1) ? "   " : sw.ToString("D3");
            if (hw > 3)
            {
                HWVersion = "---";  //PC1+PC2 со сдвигом <=3 четыре варианта железа: 0..3 иначе прошивка для старого железа ---
                SWVersion = "---";
            }

            //// чтение параметров фильтрации
            //int f1, f2;
            //if (!TryTimes(
            //    Device.ReadAccelFilterParam(out f1, out f2),
            //    RetryTimes)
            //    ) return false;
            //FilterParam1 = Convert.ToString(f1, 2);
            //FilterParam2 = Convert.ToString(f2, 2);

            //// тип акселлерометра
            //AccelerometerType? accelType;
            //if (!TryTimes(
            //    (accelType = Device.ReadAccelType()) != null,
            //    RetryTimes)
            //    ) return false;

            // перед запуском замера смотрим, не идет ли очистка флэш в данный момент
            bool? isErasing;
            if (!TryTimes(
                (isErasing = Device.ReadIsFlashErasing()) != null, RetryTimes)
                ) return false;
            if (isErasing == true && Status != InquirerStatus.FlashErasing)
            {
                Status = InquirerStatus.FlashErasing;
                App.Logger.Log(this.Name, "Флэш-память начала очищаться.");
            }
            if (isErasing == false && Status == InquirerStatus.FlashErasing)
            {
                App.Logger.Log(this.Name, "Флэш-память очищена.");
                Status = InquirerStatus.NoConnection;
            }
            if (isErasing != false) return false;

            // проверка флага необходимости очистки флэш
            bool? needErase;
            if (!TryTimes(
                (needErase = Device.DoesFlashNeedErase()) != null, RetryTimes)
                ) return false;
            if (needErase == true && Status != InquirerStatus.FlashErasing)
            {
                if (Status != InquirerStatus.FlashEraseNeeding)
                {
                    App.Logger.Log(this.Name, "Выставлен флаг: Требуется очистка флэш-памяти");
                    Status = InquirerStatus.FlashEraseNeeding;
                }

                // пытаемся очистить флэш
                if (TryTimes(
                    Device.SetCmdEraseFlash(true), 
                    RetryTimes))
                {
                    App.Logger.Log(this.Name, "Запущена очистка флэш-памяти");
                    Status = InquirerStatus.FlashErasing;
                }

                return false;
            }

            // запуск замера 
            if (!TryTimes(
                Device.StartMeasure(true), RetryTimes)
                ) return false;
            // теоретически можно вычесть время пересылки ответа от контроллера
            MeasureStartTime = DateTime.Now.AddTicks( - Device.Modbus.WaitForAnswer.Ticks / 2);

            // параметры опроса
            if (!TryTimes(
                (FlashAddr = Device.ReadFlashAddrWrite()) >= 0,  RetryTimes)
                ) return false;

            // стартовая страница замера = 0
            FlashPage = 0;

            // причина перезагрузки/включения
            byte? bootState;
            if (TryTimes(
                (bootState = Device.ReadBootState()) != null, RetryTimes)
                )
            {
                App.Logger.Log(this.Name, "Замер запущен. Причина включения контроллера = " + bootState.Value.ToString("X") + "h");
                if (Device.ClearBootState())
                {
                    App.Logger.Log(this.Name, "Сброс причины включения. Причина включения контроллера = 0");
                }
            }
            
            // результат - запущен 
            return true;
        }

        /// <summary>
        /// Основной метод выполнения потока
        /// </summary>
        public override void Start()
        {
            // выделяем буфер. размер ~ чтобы опрос был примерно раз в секунду, и должен быть кратным 32
            //buf = new short[DataStep * 2];
            int Errors = 0;             // число ошибок подряд
            int DataSpaceCount = 0;     // количество раз отставания данных (возвратов подряд пустых страниц)
            int RebootsCount = 0;       // counter of sending Defrag command which reboots WiFi module
            int InitInquiryAttempts = 0;

            TimeElapsed teCycle = new TimeElapsed(), 
                teResponse = new TimeElapsed(), 
                teData = new TimeElapsed();
            long SafeIndex;

            Signals[] lastSigs = new Signals[0];
            int filtLen = filtCoef.Length / 2;
            //Index = -filtLen;

            bool WasClearPage = false;      // прошлый запрос ок, вернулась пустая страница
            DateTime dtWasClearPage = DateTime.Now;

            bool DoInit = true;

            try
            {
                // ожидание запуска измерений
                WaitForStart();

                while (DoInquiry)    // пока поток не останавливают, продолжать опрос
                {
                    CheckTimeChange();
                    LastCyclePeriod = teCycle.Elapsed();

                    // ask Sync manager to get access to port 
                    //попросите менеджера синхронизации получить доступ к порту
                    bool wasActive = this.InquirySync.IsActive(this);
                    if (this.InquirySync.HandleConnection(this))
                    {
                        if (!wasActive)
                        {
                            // if we just handle port (become active), we have to init it
                            //если мы просто обрабатываем порт (становимся активными), нам нужно его инициализировать
                            bool init = Device.Init();
                            if (DetailedLogs || !init) 
                                App.Logger.Log(this.Name, "Получил управление соединением, инициализация соединения: " + (init ? "ОК" : "ошибка"));
                        }
                    }
                    else
                    {
                        // another thread handles connection port
                        //другой поток обрабатывает порт подключения
                        if (wasActive)
                        {
                            string moreInfo = "";
                            if (this.Device.Modbus.LastModbusResult == ModbusResult.BadSize)
                            {
                                moreInfo = "  (bytes = " + this.Device.Modbus.LastReadBytes + ")";
                            }
                            if (DetailedLogs || this.Status != InquirerStatus.Ok)
                                App.Logger.Log(this.Name, "Передал управление соединением, статус опроса: " + this.Status + ".   Соединение: " + this.Device.Modbus.LastModbusResult + moreInfo );
                        }
                        Thread.Sleep(PauseBetweenPosts);
                        Thread.Sleep(100);  //v1.0.0.38
                        continue;
                    }

                    // Перезагрузка, если требуется
                    if (DoReboot)
                    {
                        bool ok = TryTimes(Device.RebootProgram(), 6);
                        App.Logger.Log(this.Name, "Ручная перезагрузка контроллера. " + (ok? "ОК" : "ошибка"));
                        DoReboot = false;
                        App.Logger.Log("Пауза 60 сек.");
                        RebootTime = DateTime.Now;
                    }
                    // Остановка замера, если есть такая команда
                    if (DoStop)
                    {
                        bool ok = TryTimes(Device.StopMeasure(), 6);
                        App.Logger.Log(this.Name, "Ручная остановка замера в контроллере. " + (ok ? "ОК" : "ошибка"));
                        DoStop = false;
                        App.Logger.Log("Пауза 60 сек.");
                        RebootTime = DateTime.Now;
                        DoInit = true;
                    }
                    // Организация паузы после перезагрузки или остановки
                    if (RebootTime > DateTime.MinValue)
                    {
                        if ((DateTime.Now - RebootTime).TotalSeconds < 60) Thread.Sleep(10);
                        else RebootTime = DateTime.MinValue;
                        continue;
                    }

                    // Иницализация, если требуется
                    if (DoInit || DoRestartInquiry)
                    {
                        DateTime MeasureStartTime;
                        if (FullDeviceInit(out MeasureStartTime))
                        {
                            // замер только что успешно запущен
                            // пропущенное - заполняем нулями
                            FillZeros(MeasureStartTime);

                            Status = InquirerStatus.Ok;
                            DoInit = false;
                            DoRestartInquiry = false;
                            WasClearPage = false;
                            DataSpaceCount = 0;
                            InitInquiryAttempts = 0;
                            // логирование
                            App.Logger.Log(this.Name, "Замер запущен. Стартовая страница = " + (FlashAddr >> 8));
                        }
                        else
                        {
                            InitInquiryAttempts++;  //увелич попытки подключения неудачные

                            if (Status == InquirerStatus.InitConnectionError)
                            {
                                Status = InquirerStatus.NoConnection;
                                Thread.Sleep(1000);
                            }
                            if (Status != InquirerStatus.FlashEraseNeeding && Status != InquirerStatus.FlashErasing)
                                Status = InquirerStatus.NoConnection;

                            if (Status == InquirerStatus.NoConnection && InitInquiryAttempts % 300 == 3)
                            {
                                bool sent = Device.SendString("\n");
                                Thread.Sleep(200);
                                sent = Device.SendString("DEFRAG\n");
                                App.Logger.Log(this.Name, "Неудачная инициализация: Отправка беспроводному модулю команды DEFRAG..." + sent);
                            }

                            // нет соединения - нет данных до текущего момента
                            FillZeros(DateTime.Now);

                            continue;    
                        }
                    }

                    // проверка на отставание данных: если больше 4-х минут (сколько там в настройках), заполняем нулями пропущенное и запускаем опрос по новой                    
                    int LagThreshold = this.NoConnectionLegalSecs + 30;
                    if (this.NoConnectionLegalSecs != 0 && GetDataLagTime().TotalSeconds > LagThreshold)
                    {
                        // заполняем нулями пропущенный промежуток, возбуждаем событие
                        FillZeros(DateTime.Now);

                        // логирование
                        App.Logger.Log(this.Name, "Отставание передачи данных > " + LagThreshold + " сек. " + App.Logger.LogHVStr(this) + ". Инициализация");

                        // перезапуск замера
                        DoInit = true;
                        continue;
                    }

                    // при отсутствии соединения - повторить попытку соединения
                    if (Status == InquirerStatus.NoConnection) continue;

                    // чтение очередной страницы
                    int pagesRead = 0;
                    teResponse.Elapsed();
                    //if (FlashAddr == 32 * 1024 * 1024) FlashAddr = 0;
                    Signals[] sigs = null, lateSigs = null;
                    //sigs = Device.ReadFlashPages(FlashAddr, FlashPage, PagesPerRequest, ref pagesRead);

                    // если есть отставание данных более 4 сек, связь устройчивая (ошибок 0), раньше пришла непустая страница (есть что качать)
                    bool newBlock = false;  // флаг переходного состояния из нормального состояния в закачку
                    TimeSpan lagTime = GetDataLagTime();
                    if (this.DoDownload && lagTime.TotalSeconds > 4 && Errors == 0 && !WasClearPage && (Status == InquirerStatus.Ok || Status == InquirerStatus.Downloading))
                    {
                        // узнаем актуальную страницу и начинаем качать
                        int curPage = Device.ReadCurPageNumber();   // -1
                        if (curPage >= 0)
                        {
                            // при выходе на докачку из нормального режима - качаем с того места, где оборвалась связь
                            if (Status == InquirerStatus.Ok)
                            {
                                //LagFlashPage = FlashPage;  // - докачка вперед
                                LagFlashPage = curPage - LagPagesPerRequest;    // - Докачка Назад
                                if (LagFlashPage < 0) LagFlashPage = 0;
                                Status = InquirerStatus.Downloading;
                                LagIndex = GetActualIndex();    // реально LagIndex определяется позже, здесь его временно ставим в актульное по времени место (нужно для отображения)
                            }
                            // при выходе с докачки (связь была оборвана при докачке), продолжаем докачку с того же места
                            
                            // появляются недокачанные страницы
                            for (int i = FlashPage; i <= curPage; i++) ReceivedPages[i] = false;
                            if (FlashPage < MinLagFlashPage) MinLagFlashPage = FlashPage;

                            //  Текущий индекс можно передвигать кратно страницам, но тогда сломается синхронизация по времени
                            if ((DateTime.Now - dtWasClearPage).TotalMinutes > 5)
                            {
                                // если попытка синхронизации была давно (мы патологически не успееваем все скачать, качаем все время),
                                // тогда индекс смещается от системного времени
                                Index = GetActualIndex() - DeviceAccel.SamplesPerPage;
                                //Index = (GetActualIndex()/DeviceAccel.SamplesPerPage)*DeviceAccel.SamplesPerPage - DeviceAccel.SamplesPerPage;  //1.0.0.19
                            }
                            else
                            {
                                // в обычном случае индекс передвигается вместе со страницей
                                Index += (curPage - FlashPage) * DeviceAccel.SamplesPerPage;
                            }
                            FlashPage = curPage;
                            newBlock = true;

                            App.Logger.Log(this.Name, 
                                "Переход в режим докачки. Лаг = " + lagTime.TotalSeconds.ToString("F2") + " сек; " + 
                                "Всего нужно выкачать = " + this.GetDownloadAmount().TotalSeconds.ToString("F2") + " сек; " +
                                " СurPage = " + curPage + "; LagFlashPage = " + LagFlashPage);

                            // если всё качнётся, надо передвинуть индекс
                        }
                    }

                    // debug case: forcing download run
                    if (DownloadModeDebug && FlashPage > 20) Status = InquirerStatus.Downloading;

                    int pagesRead2 = 0;
                    int wantReadLagPages = 0;
                    if (Status == InquirerStatus.Downloading)
                    {
                        wantReadLagPages = LagPagesPerRequest;
                        // тут еще можно ограничить число читаемых страниц, если мы на границе дальнего недокачанного участка
                        while (ReceivedPages[LagFlashPage] && wantReadLagPages > 1 &&  LagFlashPage < FlashPage)
                        {   // не качаем уже скачанные страницы (уменьшаем число страниц для скачивания)
                            LagFlashPage++;
                            wantReadLagPages--;
                        }

                        // debug case: forcing download
                        if (DownloadModeDebug && FlashPage > 20)
                        {
                            LagFlashPage = 1;
                            wantReadLagPages = LagPagesPerRequest;
                        }

                        Signals[][] twoR = Device.ReadManyFlashPages(FlashAddr, FlashPage, 2, LagFlashPage, wantReadLagPages, ref pagesRead, ref pagesRead2);
                        if (twoR != null)
                        {
                            sigs = twoR[0];
                            //if (twoR[0] != null) App.Logger.Log(this.Name, "twoR[0].Length= " + twoR[0].Length); //1.0.0.20
                            lateSigs = twoR[1];
                            //if (twoR[1] != null) App.Logger.Log(this.Name, "twoR[1].Length= " + twoR[1].Length); //1.0.0.20
                        }
                        else sigs = null;
                    }
                    else 
                    {
                        sigs = Device.ReadFlashPages(FlashAddr, FlashPage, 1, ref pagesRead);
                        /*if (sigs != null)
                        {
                            App.Logger.Log(this.Name, "sigs.Length= " + sigs.Length); //1.0.0.20
                            if (sigs.Length>3)
                            { 
                            App.Logger.Log(this.Name, " sigs[0].AllSignals[Xmap]=" + sigs[0].AllSignals[Xmap]);//test first point
                            App.Logger.Log(this.Name, " sigs[1].AllSignals[Xmap]=" + sigs[1].AllSignals[Xmap]);//test first point
                            App.Logger.Log(this.Name, " sigs[2].AllSignals[Xmap]=" + sigs[2].AllSignals[Xmap]);//test first point
                            App.Logger.Log(this.Name, " sigs[3].AllSignals[Xmap]=" + sigs[3].AllSignals[Xmap]);//test first point
                            }
                        }*/
                    }

                    /*
                    {
                        //FlashAddr = 0;
                        //FlashPage = 10;

                        int pagesRead2 = 0;
                        Signals[][] twoR = Device.ReadManyFlashPages(FlashAddr, FlashPage, LagPagesPerRequest, FlashPage - 3, 2, ref pagesRead, ref pagesRead2);
                        if (twoR != null) sigs = twoR[0]; else sigs = null;

                        //if (sigs != null && sigs.Length == 0)
                        //{
                        //    int page = Device.ReadCurPageNumber();
                        //}
                        //sigs = Device.ReadFlashPages(FlashAddr, FlashPage - 2, 3, ref pagesRead);
                        //pagesRead = (pagesRead == 3) ? 1 : 0;
                    }
                     */

                    LastResponseTime = teResponse.Elapsed();

                    if (this.Device.Modbus.LastModbusResult == ModbusResult.BadFunc4)
                    {
                        App.Logger.Log(this.Name, "Запрошенные данные находятся в стираемой области.");//v1.0.0.34
                        //App.Logger.Log(this.Name, "Флеш стирается. Контроллер перезапустился. Инициализация.");
                        // v1.0.0.37 DoInit = true;
                        // v1.0.0.37 continue;
                    }

                    // если ответ не был получен
                    if (sigs == null)
                    {
                        double NoConnPeriod = (DateTime.Now - Device.Modbus.LastSuccessPostTime).TotalSeconds;

                        // ошибочный ответ
                        Thread.Sleep(PauseBetweenPosts);
                        WasClearPage = false;
                        /*if ((Device.Modbus.LastModbusResult != ModbusResult.BadFunc0) && (Device.Modbus.LastModbusResult != ModbusResult.BadFunc1)
                            && (Device.Modbus.LastModbusResult != ModbusResult.BadFunc2) && (Device.Modbus.LastModbusResult != ModbusResult.BadFunc3)
                            && (Device.Modbus.LastModbusResult != ModbusResult.BadFunc4))// && (Device.Modbus.LastModbusResult != ModbusResult.BadSizeWin))     //v1.0.0.34
                            Errors++;   v1.0.0.38*/
                        if ( //(Device.Modbus.LastModbusResult == ModbusResult.BadCRC) || (Device.Modbus.LastModbusResult == ModbusResult.BadSize3) ||
                            (Device.Modbus.LastModbusResult == ModbusResult.WinError) || (Device.Modbus.LastModbusResult == ModbusResult.NoAnswer)) //v1.0.0.38
                            Errors++;   //ошибка только если нет связи или винда ерор

                        // log all bad answers
                        if (DetailedLogs || this.Device.Modbus.LastModbusResult != ModbusResult.NoAnswer)                                                               //v1.0.0.44
                            App.Logger.Log(this.Name, "Ошибочный ответ: " + this.Device.Modbus.LastModbusResult + " " + this.Device.Modbus.LastReadBytes + " " + this.Device.Modbus.LastAnswerHexString);

                        try
                        {
                            // when Stream.Write fails due to closed socket 
                            if (Device.TransportProtocol == TransportProtocol.TCP &&
                            Device.Modbus.LastModbusResult == ModbusResult.WinError
                            || Device.Modbus.LastModbusResult == ModbusResult.NoAnswer  //v1.0.0.38
                            )
                            {
                                if (!Device.CheckSocketConnection())
                                {
                                    bool init = Device.Init();
                                    if (Errors % 20 == 1 || init)
                                        App.Logger.Log(this.Name, "Сокет был закрыт удаленной стороной. Установка нового TCP-соединения... " + init + "  (попытка #" + Errors + ")");

                                    /*
                                    // determine the case when socket can't be opened but ping is ok (then Wifi-com module is broken)
                                    if (!init && Device.CheckSocketByPing())
                                    {
                                        bool rebootResult = Device.RebootWifi();
                                        App.Logger.Log(this.Name, "Сокет не открывается, но пинг идет (попытка #" + Errors + "). Перезагрузка WiFi модуля... " + rebootResult);
                                    }
                                    */
                                }
                            }
                            // add more condition to reconnect socket after timeout or when ping works
                            /*if (Device.TransportProtocol == TransportProtocol.TCP &&
                                Device.Modbus.LastModbusResult == ModbusResult.NoAnswer &&
                                Errors >= 3)
                            {
                                if (Device.CheckSocketByPing())
                                {
                                    bool init = Device.Init();
                                    if (Errors % 20 == 1)  // || init
                                        App.Logger.Log(this.Name, "Пинг идет, но данные не поступают. Установка нового TCP-соединения... " + init + "  (попытка #" + Errors + ")");
                                    // here was a hypothesis that connection brakes due to too ofter queries. Hopefully that's not true
                                    // Thread.Sleep(1000);
                                }
                            }

                            // reboot WiFi when no connection each 300 sec 
                            if (Device.TransportProtocol == TransportProtocol.TCP  
                                && (Device.Modbus.LastModbusResult == ModbusResult.WinError || Device.Modbus.LastModbusResult == ModbusResult.NoAnswer)
                                && Device.Initialized)
                            {
                                if (NoConnPeriod >= (RebootsCount + 1) * 300)
                                {
                                    RebootsCount++;     // plan next reboot
                                    //bool sent = Device.SendString("\n");
                                    Thread.Sleep(1000);
                                    bool sent = Device.SendString("+");
                                    sent = Device.SendString("+");
                                    sent = Device.SendString("+");
                                    Thread.Sleep(1000);

                                    sent = Device.SendString("DEFRAG\n");
                                    //Thread.Sleep(1000);
                                    //sent = Device.SendString("DEFRAG\n");
                                    App.Logger.Log(this.Name, "Отправка беспроводному модулю команды DEFRAG..." + sent);

                                    Thread.Sleep(1000);
                                    sent = Device.SendString("+");
                                    sent = Device.SendString("+");
                                    sent = Device.SendString("+");
                                }
                            }   v1.0.0.38 */
                        }
                        catch (Exception exc)
                        {
                            App.Logger.LogError(this.Name + "Системная ошибка при проверке сокета... ", exc);
                        }

                        //if (Errors == 5)      
                        if ((Errors == 5) && (Device.Modbus.LastModbusResult == ModbusResult.NoAnswer))     //v1.0.0.33
                        {
                            App.Logger.Log(this.Name, "Устройство не ответило полной страницей 5 раз за  " + NoConnPeriod.ToString("F2") + " сек. ModbusResult = " + Device.Modbus.LastModbusResult + /*App.Logger.LogHVStr(this) +*/ ". Ожидание");
                        }
                        // если в течении NoConnectionLegalSecs секунд ни одной страницы получено не было                        
                        if (this.NoConnectionLegalSecs != 0 && NoConnPeriod > this.NoConnectionLegalSecs)
                        {
                            // переинициализировать устройство
                            Status = InquirerStatus.NoConnection;
                            DoInit = true;
                            Errors = 0;
                            // логирование
                            App.Logger.Log(this.Name, "Нет связи с устройством в течение " + this.NoConnectionLegalSecs + " сек. " + App.Logger.LogHVStr(this) + ". Инициализация");
                        }
                        continue;
                    }
                    else
                    {
                        if (Errors >= 5)
                        {
                            App.Logger.Log(this.Name, "Получен ответ от устройства. Связь восстановлена.");
                        }
                        Errors = 0;
                        RebootsCount = 0;
                    }

                    // получена пустая страница (новых данных нет)
                    if (sigs.Length == 0)
                    {
                        // наткнулись на пустую страницу, определим пробел между последними полученными данными
                        TimeSpan DataSpace = DateTime.Now - GetIndexTime(Index);
                        // при пропуске больше 10 секунд - переинициализация
                        if (DataSpace.TotalSeconds > 10)
                        {
                            DataSpaceCount++;
                            if (DataSpaceCount >= 3)
                            {
                                DoInit = true;
                                App.Logger.Log(this.Name, "Новые данные не поступают более 10 сек., но связь есть. " + App.Logger.LogHVStr(this) + 
                                    ". DataSpaceCount=" + DataSpaceCount + ". Инициализация");
                                DataSpaceCount = 0;
                            }
                        }
                        //if (Device.LastErrorMessage != "" && Device.LastErrorMessage != null)
                        //    App.Logger.Log(this.Name, "Ошибка! " + Device.LastErrorMessage);

                        // в обычных случаях - подождать и продолжить опрос
                        Thread.Sleep(20);
                        WasClearPage = true;
                        continue;
                    }
                    if (Device.LastErrorMessage != "" && Device.LastErrorMessage != null)   //перенес сюда в 1.0.0.17
                        App.Logger.Log(this.Name, "Ошибка! " + Device.LastErrorMessage);

                    long actIndex = GetActualIndex();
                    // сдвигаем
                    long addLength = sigs.Length;

                    // TODO: Maybe move it upper to empty space even if there is no connection
                    // Clean arrays in advance (fix issue with previous data in cycled array)
                    long cleanToIndex = GetActualIndex(DateTime.Now.AddMinutes(30));
                    //for (long j = Math.Max(actIndex, Index); j < cleanToIndex; j++)
                    for (long j = Math.Max(actIndex,Index); j < cleanToIndex; j++)      //1.0.0.20
                    {
                        // TODO: optimize performance here, it can be smarter with Array.Clear (implement it for CycleArray like in `CombinedSignals.CopyZero`)
                        X[j] = 0;
                        Y[j] = 0;
                        Z[j] = 0;
                    }

                    //// TEMP
                    //teData.Elapsed();
                    //CycledArray<int> NewX = new CycledArray<int>(65536);
                    ////int[] NewX = new int[65536];
                    //for (long i = 0; i < NewX.Length; i++)
                    //    NewX[i] = (int)i;
                    //LastDataPeriod = teData.Elapsed();

                    //teData.Elapsed();

                    // преобразование и буферизация полученных данных в основные массивы данных
                    // пока идет Заполенение массивов, индекс не обновляется
                    SafeIndex = Index;
                    FillTransform(SafeIndex, sigs, addLength);
                    lastSigs = sigs;
                    // Аккумулятор - суммируем для нахождения среднего
                    double batt = 0.0;
                    double value = 0.0; //v1.0.0.36
                    double MaxValue = 0.0;  //v1.0.0.36
                    //for (int i = 0; i < addLength; i++) batt += (double)(sigs[i].AllSignals[3] + 2048) / 4096 * 21.14;
                    //if (this.Device.TypeInputData > 0)   //1.0.0.29
                    //     for (int i = 0; i < addLength; i++) batt += (double)sigs[i].AllSignals[3];// + 2048 + 372.5) * (0.8 / 180); //для старого железа
                    //else  //для новой платы со знаковыми значениями с ацп
                    //    for (int i = 0; i < addLength; i++) batt += (double)sigs[i].AllSignals[3];// / 2048 * (9530 / 604) * 1.118 + 1.5; //1.0.0.29

                    if (this.Device.TypeInputData > 0)  //для старого железа  //->1.0.0.30
                    {
                        if (this.HWVersion == "002")     //ADXL354 + AD7888
                        {
                            if (this.Device.VmaxKdivAkkum == 0) this.Device.VmaxKdivAkkum = 15.349;  //3.3В*(953+261)/261 
                            if (this.Device.VoffsAkkum == 0) this.Device.VoffsAkkum = 2.5; //v1.0.0.36
                            for (int i = 0; i < addLength; i++)
                            {
                                value = ((double)sigs[i].AllSignals[3] + 2048) / 4096.0 * this.Device.VmaxKdivAkkum + this.Device.VoffsAkkum;
                                if (MaxValue < value)   //v1.0.0.36
                                    MaxValue = value;
                                //v1.0.0.41 if (value * (i + 1) < batt) //v1.0.0.36
                                //v1.0.0.41 value = batt / (i + 1);
                                batt += value;
                            }
                        }
                        else  //старое железо HWVersion == "---" или MMA1270 + AD7888 HWVersion == "003"
                        {
                            if (this.Device.VmaxKdivAkkum == 0) this.Device.VmaxKdivAkkum = 18.347;  //5.0В*(953+357)/357
                            if (this.Device.VoffsAkkum == 0) this.Device.VoffsAkkum = 4.65; //v1.0.0.36
                            for (int i = 0; i < addLength; i++)
                            {
                                value = ((double)sigs[i].AllSignals[3] + 2048) / 4096.0 * this.Device.VmaxKdivAkkum + this.Device.VoffsAkkum;
                                if (MaxValue < value)   //v1.0.0.36
                                    MaxValue = value;
                                //v1.0.0.41 if (value * (i + 1) < batt) //v1.0.0.36
                                //v1.0.0.41 value = batt / (i + 1);
                                batt += value;
                            }
                        }
                    }
                    else  //для новой платы со знаковыми значениями с ацп ADXL355 HWVersion == "001"
                    {
                        if (this.Device.VmaxKdivAkkum == 0) this.Device.VmaxKdivAkkum = 16.778;  //1.0В*(9530 + 604)/604
                        if (this.Device.VoffsAkkum == 0) this.Device.VoffsAkkum = 1.1; //v1.0.0.36
                        for (int i = 0; i < addLength; i++)
                        { 
                            value = (double)sigs[i].AllSignals[3] / 2048.0 * this.Device.VmaxKdivAkkum + this.Device.VoffsAkkum;
                            if (MaxValue < value) //v1.0.0.36
                                MaxValue = value;
                            //v1.0.0.41 if (value * (i + 1) < batt) //v1.0.0.36 если значение меньше текущего среднего
                            //v1.0.0.41 value = batt / (i + 1);     //то берем среднее - поджимаем наверх - отсекаем сопли-просадки
                            batt += value;
                        }
                    }  //<-1.0.0.30

                    // напряжение с аккумулятора на вывод
                    if (addLength > 0)
                    {
                        if (BatteryVolts > 0) BatteryVolts = (BatteryVolts + batt / addLength)*0.5;    //v1.0.0.36  усредняем с предыдущими показаниями
                        else BatteryVolts = batt / addLength;    //v1.0.0.36
                    }
                    else BatteryVolts = 0;

                    if (WasClearPage && Status != InquirerStatus.Downloading)   // в прошлый раз была успешно получена пустая страница, а теперь получена полная, значит данные актуальны
                    {
                        dtWasClearPage = DateTime.Now;
                        // Синхронизация. 
                        long diff = actIndex - SafeIndex - addLength;
                        if (this.DoSynchronize && Math.Abs(diff) > (SyncTimeRange / Resolution) &&      // 200 мс = 20 индексов
                            (LastSyncTime + MinSyncPeriod) < DateTime.Now)      // синхронизация не чаще, чем один раз в MinSyncPeriod
                        {
                            // подправить индекс на величину, не превышающей addLength - длины одной посылки
                            if (diff > addLength) diff = addLength;
                            if (diff < -addLength) diff = -addLength;
                            addLength += diff;
                            // логирование
                            App.Logger.Log(this.Name, "Синхронизация = " + diff * Resolution + " мс", LogMessageType.Synchronizing);
                            LastSyncTime = DateTime.Now;
                        }
                    }
                    //App.Logger.Log(this.Name, " actIndex="+ actIndex+ " SafeIndex=" + SafeIndex+ " addLength=" + addLength);    //1.0.0.20
                    //// Для фильтра: думать над временем. Index указывает на последние поступившие данные, но фильтр отстает
                    Index = SafeIndex + addLength;
                    // --- Index обновлен, появились новые данные

                    // обновляем показатели на форме и частично дорисовывем графики
                    LastDataPeriod = teData.Elapsed();
                    if (DataReceived != null) DataReceived(this, new DataRecievedEventArgs(SafeIndex, addLength, newBlock));

                    // следующая порция страниц
                    for (int i = 0; i < pagesRead; i++) ReceivedPages[FlashPage + i] = true;
                    FlashPage += pagesRead;
                    WasClearPage = false;
                    DataSpaceCount = 0;

                    // ---- Разбор докачанных данных ----
                    if (pagesRead2 > 0 && lateSigs != null)
                    {
                        // число страниц, отделяющих от актуальных данных
                        //int pages = (FlashPage - LagFlashPage) % TotalPages;
                        //if (pages < 0) pages += TotalPages;
                        int pages = (FlashPage - LagFlashPage);
                        // отстающий индекс определяется относительно текущего по количеству отстающих страниц
                        LagIndex = Index - pages * DeviceAccel.SamplesPerPage;
                        FillTransform(LagIndex, lateSigs, lateSigs.Length);

                        // событие
                        if (OldDataReceived != null) OldDataReceived(this, new DataRecievedEventArgs(LagIndex, lateSigs.Length, newBlock));

                        if (DoLogDownload)
                        {
                            App.Logger.Log(this.Name, String.Format(
                                "Докачка идет. LagFlashPage = {0}; pagesRead2 = {1}; FlashPage = {2}; LagIndex = {3}; Index = {4}",
                                LagFlashPage, pagesRead2, FlashPage - 1, LagIndex, SafeIndex)
                            );
                        }
                        int oldFlashPage = FlashPage - pagesRead;

                        // TODO: сейчас временно увеличиваем число прочитанных отстающих страниц на то, сколько их заказывали
                        // реально прочитали pagesRead2, остальные могли не дочитаться по ошибке (напр, пустые страницы)
                        for (int i = LagFlashPage; i < LagFlashPage + wantReadLagPages; i++) ReceivedPages[i] = true;
                        //LagFlashPage += wantReadLagPages; // докачка вперед
                        //LagFlashPage -= LagPagesPerRequest; // докачка назад

                        /*  -- Докачка Вперед --
                        // если наткнулись на уже скачанную ранее страницу,  
                        // ищем ближайшую пустую 
                        bool shift = false;
                        int oldLagFlashPage = LagFlashPage;
                        while (ReceivedPages[LagFlashPage] && LagFlashPage < oldFlashPage)
                        {
                            LagFlashPage++;
                            shift = true;
                        }
                        */
                        // -- Докачка НАЗАД --
                        bool shift = false;
                        int oldLagFlashPage = LagFlashPage;
                        LagFlashPage = oldFlashPage;
                        // поиск недокачанных страниц от самой актуальной назад по времени          // здесь ограничение на количество докачиваемых страниц назад (= четверть всей памяти контроллера)
                        while (ReceivedPages[LagFlashPage] && LagFlashPage > MinLagFlashPage && LagFlashPage > oldLagFlashPage - App.Settings.MaxLagTotalPages ) //TotalPages / 4)
                            LagFlashPage--;
                                                            // нашли не следующую назад по времени страницу
                        if (!ReceivedPages[LagFlashPage] && oldLagFlashPage != LagFlashPage + 1)
                        {
                            shift = true;   // блок докачен - переход к другому
                        }
                        bool end = ReceivedPages[LagFlashPage];
                        if (!end)
                        {
                            LagFlashPage = LagFlashPage + 1 - LagPagesPerRequest;   // страница, с кот. должна продолжаться докачка назад
                            if (LagFlashPage < 0) LagFlashPage = 0;
                        }

                        if (shift)
                            App.Logger.Log(this.Name, "Докачен блок. " + 
                                "Еще нужно докачать = " + this.GetDownloadAmount().TotalSeconds.ToString("F2") + " сек.  " +
                                "Переход от oldLagFlashPage = " + oldLagFlashPage + " к LagFlashPage = " + LagFlashPage);

                        // if (LagFlashPage >= oldFlashPage) // докачка вперед
                        if (end)
                        {
                            // докачали до конца
                            Status = InquirerStatus.Ok;
                            shift = true;   // блок данных завершен - надо обновить превышения
                            MinLagFlashPage = int.MaxValue;

                            App.Logger.Log(this.Name, "Докачка Окончена. LagFlashPage = " + LagFlashPage + " ; FlashPage = " + FlashPage);
                        }

                        if (shift)
                        {
                            // информировать подписчиков, что данные сместились - новый блок данных
                            pages = (FlashPage - LagFlashPage);
                            LagIndex = Index - pages * DeviceAccel.SamplesPerPage;
                            if (OldDataReceived != null) OldDataReceived(this, new DataRecievedEventArgs(LagIndex, 0, true));
                        }
                    }

                    Thread.Sleep(PauseBetweenPosts);
                }
            }
            catch (ThreadAbortException)
            {
            }
            catch (SystemException exc)
            {
                if (!(exc is TaskCanceledException))
                {
                    string msg = App.Logger.LogError(this.Name + ": ОШИБКА В ПОТОКЕ! Программа будет завершена.", exc);
                    /*Thread.Sleep(10000); //v1.0.0.13 //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    if (App.DemoMode)
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                    else
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                }
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError(this.Name + ": СЕРЬЕЗНАЯ ОШИБКА В ПОТОКЕ! Программа будет завершена.", exc);
                /*Thread.Sleep(10000); //v1.0.0.13 //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (App.DemoMode)
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                else
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath);*/ //v1.0.0.28

                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            finally
            {
                App.Logger.Log(this.Name, "--- ЗАВЕРШЕНИЕ ПОТОКА ОПРОСА ---");
                // TODO: close connection in case of Sync enabled
                if (Device != null)
                {
                    if (DoStopWhenExit) TryTimes(Device.StopMeasure(), 6);
                    Device.Close();
                }
            }
        }

        /// <summary>
        /// Насколько качаемые данные отстают от актуальных
        /// </summary>
        /// <returns></returns>
        public TimeSpan GetDownloadLag()
        {
            if (Status == InquirerStatus.Downloading)
                return this.Indexes2Time(GetActualIndex() - LagIndex);
            else
                return TimeSpan.Zero;
        }

        /// <summary>
        /// How much data should be downloaded
        /// </summary>
        /// <returns></returns>
        public TimeSpan GetDownloadAmount()
        {
            if (Status == InquirerStatus.Downloading && MinLagFlashPage < Int32.MaxValue)
            {
                // count pages to download
                int totalPages = 0;
                // think about performance issues (maximum cycles in TotalPages / 4 = 32768 - not so much, but it's called very often)
                for (int i = MinLagFlashPage; i <= LagFlashPage; i++)
                    if (!ReceivedPages[i]) totalPages++;
                
                return this.Indexes2Time(DeviceAccel.SamplesPerPage * totalPages);
            }
            else
                return TimeSpan.Zero;
        }

        /// <summary>
        /// Заполняет массивы ускорений X, Y, Z данными из Signals, преобразуя их в mG
        /// </summary>
        /// <param name="xyzIndex"></param>
        /// <param name="sigs"></param>
        /// <param name="count"></param>
        private void FillTransform(long xyzIndex, Signals[] sigs, long count)
        {
            for (int i = 0; i < count; i++)
            // здесь i - это просто номер обрабатываемого индекса
            // это НЕ номер в полученном sigs
            {
                long j = xyzIndex + i;
                if (j < 0) continue;

                //// фильтр FIR (Kaiser)
                //X[j] = Y[j] = Z[j] = 0;
                //double dX = 0, dY = 0, dZ = 0;
                //for (int k = 0; k < filtCoef.Length; k++)
                //{
                //    int si = k - filtLen - filtLen + i;
                //    Signals[] ss = sigs;
                //    if (si < 0)
                //    {
                //        ss = lastSigs;
                //        si = lastSigs.Length + si;
                //    }
                //    if (si >= 0)
                //    {
                //        dX += (ss[si].AllSignals[Xmap] * filtCoef[k]);
                //        dY += (ss[si].AllSignals[Ymap] * filtCoef[k]);
                //        dZ += (ss[si].AllSignals[Zmap] * filtCoef[k]);
                //    }
                //}

                //X[j] = (int)dX * 1000 / Adc1000mg + Xoffset;
                //Y[j] = (int)dY * 1000 / Adc1000mg + Yoffset;
                //Z[j] = (int)dZ * 1000 / Adc1000mg * Zsign + Zoffset;
                X[j] = sigs[i].AllSignals[Xmap] * 1000 / Math.Abs(Adc1000mg) + Xoffset; //1.0.0.21
                Y[j] = sigs[i].AllSignals[Ymap] * 1000 / Math.Abs(Adc1000mg) + Yoffset; //1.0.0.21
                Z[j] = (sigs[i].AllSignals[Zmap] * 1000 / Math.Abs(Adc1000mg) + Zoffset) * Zsign;   //1.0.0.21

                //App.Logger.Log(this.Name, "j=" + j + " i=" + i + " Xmap=" + Xmap + " xyzIndex=" + xyzIndex + " count=" + count);//test first point
                //App.Logger.Log(this.Name, " X[j]="+X[j]+" sigs[i].AllSignals[Xmap]=" + sigs[i].AllSignals[Xmap] + " Adc1000mg=" + Adc1000mg+ " Xoffset="+ Xoffset);//test first point

            }
        }

        /// <summary>
        /// Перезапускает опрос
        /// </summary>
        public void RestartInquiry()
        {
            DoRestartInquiry = true;
        }

        /// <summary>
        /// Перезагружает контроллер
        /// </summary>
        internal void Reboot()
        {
            DoReboot = true;
        }

        /// <summary>
        /// Останавлимвает замер в контроллере
        /// </summary>
        public void StopMeasure()
        {
            DoStop = true;
        }

        /// <summary>
        /// Перезагружает Wifi модуль
        /// </summary>
        public void RebootWifi()
        {
            this.Device.RebootWifi();
        }

    }

    public class DataRecievedEventArgs : EventArgs
    {
        //private long Index;
        //private long p;

        /// <summary>
        /// Номер индекса, с которого поступили данные
        /// </summary>
        public long iFrom { get; set; }
        /// <summary>
        /// Количество поступивших данных в индексах
        /// </summary>
        public long Count { get; set; }

        public bool NewBlock { get; set; }

        public DataRecievedEventArgs(long startIndex, long count, bool newBlock = false)
        {
            this.iFrom = startIndex;
            this.Count = count;
            this.NewBlock = newBlock;
        }
    }
}
