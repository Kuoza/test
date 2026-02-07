using AtmelDevice;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Karst.DB;
using System.Data.Entity;

namespace Karst
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        //public static Device DeviceL = new Device();
        //public static Device DeviceR = new Device();
        //public static HVDevice DeviceHV = new RpuHVDevice();

        public static DeviceAccel DeviceL;
        public static DeviceAccel DeviceR;
        public static HVDevice DeviceHV;
        public static DioDevice DioDevice;

        public static AccelInquiry AccelInquiryL;
        public static AccelInquiry AccelInquiryR;
        public static HVInquiry HVInquiry;
        public static DioInquiry DioInquiry;
        public static SSI_Processor SSI_Processor;

        public static InquirySync InquirySync;

        public static CombinedSignals CombSigs;

        public static Archive Archive;
        public static ForbidAnalyzer ForbidAnalyzer;

        public static Logger Logger;

        public static MainWindow MainWindowInstance;
        public static SaveProgressWindow SaveManager;
        public static LowBatteryWindow LowBatteryManager;

        internal static Properties.Settings Settings;

        /// <summary>
        /// Показывать статистику в главном окне (ось Y - число таймаутов, ось Z - время приема посл. посылки)
        /// </summary>
        public static bool StatMode = false;

        public static bool DemoMode = false;

        public static bool ReadOnlyMode = false;

        /// <summary>
        /// Пересчитывать положение скипа по верхней приемной площадке
        /// </summary>
        public static bool HUpDisplay = true;
        /// <summary>
        /// Высота скипа, используемая для пересчета
        /// </summary>
        public static double Hskip;

        protected override void OnStartup(StartupEventArgs e)
        {
            Properties.Settings Settings = Karst.Properties.Settings.Default;
            //App.Settings = Settings;
            DemoMode = e.Args.Any(arg => arg.ToUpper() == "-DEMO");

            // инициализация БД
            if (Settings.DataSourceProvider != "") KarstContext.DataSource = Settings.DataSourceProvider;
            if (Settings.DataDbName != "") KarstContext.DbName = Settings.DataDbName;
            System.IO.Directory.CreateDirectory(Settings.DataPath);
            KarstContext.DataPath = Settings.DataPath;
            // build connection string one-time
            if (Settings.DbConnectionString != "")
            {
                KarstContext.ConnectionString = Settings.DbConnectionString;
            } else {
                KarstContext.BuildConnectionString();
            }
            App.Settings = Settings;    //v1.0.0.13
            //KarstContext db = new KarstContext();
            //AlarmMessage msg = new AlarmMessage() { X = 50, Y = 20, Z = 30, Hsk = 0.0, Vsk = 0.0, Time = new DateTime(2000, 1, 1), Xalm = false, Yalm = false, Zalm = false, SkipName = "L" };
            //db.AlarmMessages.Add(msg);
            //db.SaveChanges();

            if (DemoMode)
            {
                DeviceL = new VirtualDevice();
                DeviceR = new VirtualDevice();
                DeviceHV = new VirtualHVDevice();
                DioDevice = new VirtualDioDevice();
                //DemoMode = true;
            }
            else if (e.Args.Any(arg => arg.ToUpper() == "-READ-ONLY") || Settings.ReadOnlyMode)
            {
                DeviceL = new VirtualDevicePlaceholder();
                DeviceR = new VirtualDevicePlaceholder();
                DeviceHV = new VirtualHVDevicePlaceholder();
                DioDevice = new VirtualDioDevice();
                ReadOnlyMode = true;
            }
            else
            {
                DeviceL = new DeviceAccel();
                DeviceR = new DeviceAccel();
                DeviceHV = new SSI_HVDevice();
            }

            // DB Migration only in Not read-only mode
            if (!ReadOnlyMode)
            {
                Database.SetInitializer(new MigrateDatabaseToLatestVersion<KarstContext, Karst.Migrations.Configuration>());
            }

            base.OnStartup(e);

            // Задание параметров опроса
            // 150, 500 - ok для докачки страниц в режиме 1/3
            Device.ReadIntervalTimeout = 150;
            Device.ReadIntervalTimeout = 250;
            Device.ReadIntervalTimeout = 350;   // 12+2 страниц за раз
            Device.ReadIntervalTimeout = 500;   // 14+2 страниц за раз
            // поставить 4000мс для работы от ноутбука
            // для чтения одной страницы оптимально 400 мс
            //Device.ReadTotalTimeoutConstant = 500;
            Device.ReadTotalTimeoutConstant = 1000;

            Device.ReadIntervalTimeout = (uint)Settings.ReadIntervalTimeout;
            Device.ReadTimeoutBeforeFirstByte = (uint)Settings.ReadTimeoutBeforeFirstByte;

            // left device initialization
            if (Settings.SkipPortL.Contains("COM"))
            {
                DeviceL.ComPortNumber = Settings.SkipPortL;
                DeviceL.BaudRate = 115200;
            }
            else
            {
                DeviceL.IpEndPoint = Settings.SkipPortL;
                DeviceL.TransportProtocol = TransportProtocol.TCP;
                DeviceL.Modbus.HasEcho = false;
            }
            DeviceL.ModbusAddr = Settings.ModbusAddrL;
            // right device initialization
            if (Settings.SkipPortR.Contains("COM"))
            {
                DeviceR.ComPortNumber = Settings.SkipPortR;
                DeviceR.BaudRate = 115200;      // 921600;
            }
            else
            {
                DeviceR.IpEndPoint = Settings.SkipPortR;
                DeviceR.TransportProtocol = TransportProtocol.TCP;
                DeviceR.Modbus.HasEcho = false;
            }
            DeviceR.ModbusAddr = Settings.ModbusAddrR;

            DeviceHV.ComPortNumber = Settings.HSkipPort;

            // creating Ipc Con device manager (if it's not already created as virtual)
            if (DioDevice == null)
            {
                if (Settings.OutputPort.Contains("COM"))
                {
                    DioDevice = new DioDevice
                    {
                        ComPortNumber = Settings.OutputPort,
                        BaudRate = 9600
                    };
                }
                else
                {
                    DioDevice = new DioDeviceTcpModbus
                    {
                        IpEndPoint = Settings.OutputPort,
                    };
                }

            }

            // processor of SSI signal, transform SSI to effective Hsk
            try
            {
                SSI_Processor = SSI_Processor.LoadFromFile("ssi.json");
                // TODO: reserve ssi.json and use ssi.json.bak in case of error?
            }
            catch (Exception exc)
            {
                //MessageBox.Show("Ошибка при открытии файла ssi.json.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                App.Logger.Log("Ошибка при открытии файла ssi.json.");
                SSI_Processor = null;
            }

            try
            {
                if (SSI_Processor == null)
                    SSI_Processor = SSI_Processor.LoadFromFile("ssi.bak.json");
                if (SSI_Processor != null)                                          //v 1.0.0.31
                    SSI_Processor.SaveToFile("ssi.json");

            }
            catch (Exception exc)
            {
                MessageBox.Show("Ошибка при открытии файла ssi.bak.json.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SSI_Processor.H0 = (int)(Settings.H0 * 1000);
            SSI_Processor.HL = (int)(Settings.HL * 1000);

            // creating device access synchronizer
            App.InquirySync = new InquirySync();
            if (Settings.SkipPortL.Trim() == Settings.SkipPortR.Trim())
            {
                // enable it in case of same port addresses
                App.InquirySync.Enabled = true;
            }
            else
            {
                App.InquirySync.Enabled = false;
            }

            // Иницализация Количества сигналов и Их номеров
            AtmelDevice.Signals.FastSignalsCount = 4;
            AtmelDevice.Signals.FastSignalsBin = 0x47;

            AtmelDevice.Signals.SlowSignalsCount = 0;
            AtmelDevice.Signals.SlowSignalsBin = 0x0;

            // Настройки визуализации
            Rpu.Program.TabletMode = true;
            System.Windows.Forms.Application.EnableVisualStyles();

            // Создание Опрашивателей
            DeviceL.TypeInputData = Settings.TypeDataL;//1.0.0.21
            DeviceL.VmaxKdivAkkum = Settings.VmaxKdivAkkumL;  //1.0.0.30
            DeviceL.VoffsAkkum = Settings.VoffsAkkumL;    //1.0.0.30
            AccelInquiryL = new AccelInquiry(DeviceL);
            AccelInquiryL.InquirySync = App.InquirySync;
            //AccelInquiry_LThread = new Thread(new ThreadStart(AccelInquiryL.Start));
            //AccelInquiry_LThread.Priority = ThreadPriority.Highest;
            AccelInquiryL.Resolution = Settings.Resolution;
            AccelInquiryL.Name = "Скип_" + Settings.SkipNameL;
            AccelInquiryL.ShortName = "L";
            AccelInquiryL.NoConnectionLegalSecs = Settings.NoConnectionLegalSecs;
            AccelInquiryL.Xoffset = Settings.XlOffset;
            AccelInquiryL.Yoffset = Settings.YlOffset;
            AccelInquiryL.Zoffset = Settings.ZlOffset;
            AccelInquiryL.Adc1000mg = Settings.Adc1000mgL; //1.0.0.30
            //AccelInquiryL.Adc1000mg = Settings.Adc1000mg;
            AccelInquiryL.Xmap = XyzToNum(Settings.Xl);
            AccelInquiryL.Ymap = XyzToNum(Settings.Yl);
            AccelInquiryL.Zmap = XyzToNum(Settings.Zl);
            if (Settings.Zl[0] == '-') AccelInquiryL.Zsign = -1;
            AccelInquiryL.LagPagesPerRequest = Settings.LagPagesPerRequest;
            AccelInquiry_LThread = new Thread(new ThreadStart(AccelInquiryL.Start));    //v1.0.0.40
            AccelInquiry_LThread.Priority = ThreadPriority.Highest;    //v1.0.0.40

            DeviceR.TypeInputData = Settings.TypeDataR;//1.0.0.21
            DeviceR.VmaxKdivAkkum = Settings.VmaxKdivAkkumR;  //1.0.0.30
            DeviceR.VoffsAkkum = Settings.VoffsAkkumR;    //1.0.0.30
            AccelInquiryR = new AccelInquiry(DeviceR);
            AccelInquiryR.InquirySync = App.InquirySync;
            //AccelInquiry_RThread = new Thread(new ThreadStart(AccelInquiryR.Start));
            //AccelInquiry_RThread.Priority = ThreadPriority.Highest;
            AccelInquiryR.Resolution = Settings.Resolution;
            AccelInquiryR.Name = "Скип_" + Settings.SkipNameR;
            AccelInquiryR.ShortName = "R";
            AccelInquiryR.NoConnectionLegalSecs = Settings.NoConnectionLegalSecs;
            AccelInquiryR.Xoffset = Settings.XrOffset;
            AccelInquiryR.Yoffset = Settings.YrOffset;
            AccelInquiryR.Zoffset = Settings.ZrOffset;
            AccelInquiryR.Adc1000mg = Settings.Adc1000mgR; //1.0.0.30
            //AccelInquiryR.Adc1000mg = Settings.Adc1000mg;
            AccelInquiryR.Xmap = XyzToNum(Settings.Xr);
            AccelInquiryR.Ymap = XyzToNum(Settings.Yr);
            AccelInquiryR.Zmap = XyzToNum(Settings.Zr);
            if (Settings.Zr[0] == '-') AccelInquiryR.Zsign = -1;
            AccelInquiryR.LagPagesPerRequest = Settings.LagPagesPerRequest;
            AccelInquiry_RThread = new Thread(new ThreadStart(AccelInquiryR.Start));    //v1.0.0.40
            AccelInquiry_RThread.Priority = ThreadPriority.Highest;    //v1.0.0.40

            HVInquiry = new HVInquiry(DeviceHV);
            //HVInquiry_Thread = new Thread(new ThreadStart(HVInquiry.Start));
            //HVInquiry_Thread.Priority = ThreadPriority.Highest;
            HVInquiry.Resolution = Settings.Resolution;
            HVInquiry.Name = "РПУ";
            HVInquiry.H0 = (int)(Settings.H0 * 1000);
            HVInquiry.HL = (int)(Settings.HL * 1000);
            HVInquiry.HSkipIndex = Settings.HSkipIndex;
            HVInquiry.Processor = SSI_Processor;
            App.Hskip = Settings.Hskip;
            HVInquiry_Thread = new Thread(new ThreadStart(HVInquiry.Start));    //v1.0.0.40
            HVInquiry_Thread.Priority = ThreadPriority.Highest;                 //v1.0.0.40

            // ICP CON inquirer
            // set inverse options from settings
            DioDevice.UpLInverse = Settings.DigUpLInverse;  //v1.0.0.40
            DioDevice.UpRInverse = Settings.DigUpRInverse;  //v1.0.0.40
            DioDevice.ModeRevisionInverse = Settings.DigModeRevisionInverse;    //v1.0.0.40
            DioDevice.RelayControlInverse = Settings.DigRelayControlInverse;    //v1.0.0.40
            DioInquiry = new DioInquiry(DioDevice);
            //DioInquiry_Thread = new Thread(new ThreadStart(DioInquiry.Start));
            //DioInquiry_Thread.Priority = ThreadPriority.Normal;
            DioInquiry.Resolution = 100;    // 100 ms
            // set inverse options from settings
            //DioDevice.UpLInverse = Settings.DigUpLInverse;
            //DioDevice.UpRInverse = Settings.DigUpRInverse;
            //DioDevice.ModeRevisionInverse = Settings.DigModeRevisionInverse;
            //DioDevice.RelayControlInverse = Settings.DigRelayControlInverse;
            DioInquiry.Name = "ICP_CON";
            DioInquiry_Thread = new Thread(new ThreadStart(DioInquiry.Start));  //v1.0.0.40
            DioInquiry_Thread.Priority = ThreadPriority.Normal;                 //v1.0.0.40

            // задание времени старта опроса
            DateTime startTime = DateTime.Now.AddSeconds(0.5);
            AccelInquiryL.StartTime = AccelInquiryR.StartTime = HVInquiry.StartTime = DioInquiry.StartTime = startTime;
            AccelInquiryL.NextMaxUpdate = AccelInquiryR.NextMaxUpdate = startTime.AddSeconds(7.0);

            // Creating Combiner
            CombSigs = new CombinedSignals(AccelInquiryL, AccelInquiryR, HVInquiry);

            // Настройка и Запуск Архивации
            Archive = new Archive();
            Archive.DataPath = Settings.DataPath;
            Archive.CopyPath = Settings.CopyPath;
            Archive.AccelHighAlarmLimit = Settings.AccelHighAlarmLimit;
            Thread Archive_Thread = new Thread(new ThreadStart(Archive.DoArchive));
            //Archive_Thread.Start();
            ForbidAnalyzer = new ForbidAnalyzer();

            // Настройка и Запуск Логгера
            Logger = new Logger();
            Logger.LogsPath = Settings.DataPath;
            Thread Logger_Thread = new Thread(new ThreadStart(Logger.DoLog));
            
            Logger_Thread.Start();
            // App.StartInquiry();      // not stability start of MainWindow, now it calls after window initialization
            DeviceL.LogMessageMethod = App.Logger.LogError;
            DeviceR.LogMessageMethod = App.Logger.LogError;

            Logger.Log("Запуск программы ");
        }

        private static Thread AccelInquiry_LThread, AccelInquiry_RThread, HVInquiry_Thread, DioInquiry_Thread;
        public static void StartInquiry()
        {
            // Starting the inquiry threads
            App.AccelInquiry_LThread.Start();
            App.AccelInquiry_RThread.Start();
            App.HVInquiry_Thread.Start();
            App.DioInquiry_Thread.Start();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Logger.Log(
                "Завершение программы\r\n" +
                "---------------------------------------------------------------------\r\n");

            SaveManager.Stop();

            AccelInquiryL.Stop();
            AccelInquiryR.Stop();
            HVInquiry.Stop();
            DioInquiry.Stop();

            Archive.Stop();
            Logger.Stop();

            base.OnExit(e);
        }

        private int XyzToNum(string Axis)
        {
            if (Axis.Length > 1) Axis = Axis.Substring(1);
            if (Axis == "X") return 0;
            else if (Axis == "Y") return 1;
            else if (Axis == "Z") return 2;
            else throw new ArgumentException("Неправильно указана ось: " + Axis, Axis);
        }
    }
}
