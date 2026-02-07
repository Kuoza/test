using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Data.Entity;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Karst
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Период обновления таблиц алармов - 5 мин.
        /// </summary>
        private TimeSpan alarmUpdatePeriod = new TimeSpan(0, 5, 0);

        AutoResetEvent invokeUpdateEvent = new AutoResetEvent(true);

        ShaftView ShaftViewPage = new ShaftView();
        ShaftSkipDetailsPage ShaftSkipDetailsL = new ShaftSkipDetailsPage();
        ShaftSkipDetailsPage ShaftSkipDetailsR = new ShaftSkipDetailsPage();
        CompareSkipByDaysPage CompareSkipByDaysPageL = new CompareSkipByDaysPage("L");
        CompareSkipByDaysPage CompareSkipByDaysPageR = new CompareSkipByDaysPage("R");
        GraphView GraphViewPage = new GraphView();
        AlarmsViewPage AlarmsViewPage = new AlarmsViewPage();
        PasswordViewPage PasswordViewPage = null;

        /// <summary>
        /// Счетчик, позволяющий контроллировать частоту обновления данных на экране (UpdateWindow)
        /// </summary>
        Stopwatch swUpdateWindow = new Stopwatch();

        /// <summary>
        /// Таймер для обновления таблицы событий
        /// </summary>
        private DispatcherTimer alarmTimer = new DispatcherTimer();

        private DispatcherTimer clockTimer = new DispatcherTimer();
        private int clockMinutes = -1;

        /// <summary>
        /// Настройки приложения
        /// </summary>
        Properties.Settings Settings;

        public MainWindow()
        {
            InitializeComponent();
            App.MainWindowInstance = this;

            Settings = Properties.Settings.Default;
            LeftSkip.Header = "Скип " + Settings.SkipNameL;
            RightSkip.Header = "Скип " + Settings.SkipNameR;

            ShaftViewPage.LeftSkip.Header = "Скип " + Settings.SkipNameL;
            ShaftViewPage.RightSkip.Header = "Скип " + Settings.SkipNameR;

            btnShaftViewLeft.Content = Settings.SkipNameL;  //1.0.0.28
            btnShaftViewRight.Content = Settings.SkipNameR;

            ShaftSkipDetailsL.SkipName = "Скип " + Settings.SkipNameL;
            ShaftSkipDetailsL.SkipIndex = "L";
            ShaftSkipDetailsR.SkipName = "Скип " + Settings.SkipNameR;
            ShaftSkipDetailsR.SkipIndex = "R";

            UpdatableGraphView.AccelColors = new System.Drawing.Color[] { 
                ToOldColor((LeftSkip.BrushX as SolidColorBrush).Color),
                ToOldColor((LeftSkip.BrushY as SolidColorBrush).Color),
                ToOldColor((LeftSkip.BrushZ as SolidColorBrush).Color),
                ToOldColor((RightSkip.BrushX as SolidColorBrush).Color),
                ToOldColor((RightSkip.BrushY as SolidColorBrush).Color),
                ToOldColor((RightSkip.BrushZ as SolidColorBrush).Color),
             };

            // скрываем некоторые кнопки в режиме ReadOnly
            if (App.ReadOnlyMode)
            {
                btnViewGraph.Visibility = Visibility.Hidden;
                btnViewActualInfo.Visibility = Visibility.Hidden;
            }

            // начальный выбор вкладки
            btnShaftView_Click(this, null);

            // TODO: Возможность установить другой стартовый экран (for Debug)
            // ShowCompareSkipsL();
        }

        // ------------ SCALE AREA
        #region ScaleValue Depdency Property
        public static readonly DependencyProperty ScaleValueProperty = DependencyProperty.Register("ScaleValue", typeof(double), typeof(MainWindow), new UIPropertyMetadata(1.0, new PropertyChangedCallback(OnScaleValueChanged), new CoerceValueCallback(OnCoerceScaleValue)));

        private static object OnCoerceScaleValue(DependencyObject o, object value)
        {
            MainWindow mainWindow = o as MainWindow;
            if (mainWindow != null)
                return mainWindow.OnCoerceScaleValue((double)value);
            else
                return value;
        }

        private static void OnScaleValueChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            MainWindow mainWindow = o as MainWindow;
            if (mainWindow != null)
                mainWindow.OnScaleValueChanged((double)e.OldValue, (double)e.NewValue);
        }

        protected virtual double OnCoerceScaleValue(double value)
        {
            if (double.IsNaN(value))
                return 1.0f;

            value = Math.Max(0.1, value);
            return value;
        }

        protected virtual void OnScaleValueChanged(double oldValue, double newValue)
        {

        }

        public double ScaleValue
        {
            get
            {
                return (double)GetValue(ScaleValueProperty);
            }
            set
            {
                SetValue(ScaleValueProperty, value);
            }
        }
        #endregion

        private void MainGrid_SizeChanged(object sender, EventArgs e)
        {
            CalculateScale();
        }

        private void CalculateScale()
        {
            double yScale = ActualHeight / 600f;
            double xScale = ActualWidth / 800f;
            // TODO: window size to Title
            //mainWindow.Title = String.Format("{0}x{1}", ActualWidth, ActualHeight);
            double value = Math.Min(xScale, yScale);
            ScaleValue = (double)OnCoerceScaleValue(mainWindow, value);
        }
        // --- END OF SCALE AREA

        private System.Drawing.Color ToOldColor(Color color)
        {
            return System.Drawing.Color.FromArgb(color.R, color.G, color.B);
        }

        private void Window_Initialized(object sender, EventArgs e)
        {
            //App.CombSigs.DataReceived += CombSigs_DataReceived;
            App.CombSigs.AnyDataReceived += CombSigs_DataReceived;

            // подписка на добавление нового аларма
            App.Archive.NewAlarmAdded += Archive_NewAlarmAdded;
            // и таймер для убирания старых событий (если новые не возникли)
            alarmTimer.Interval = new TimeSpan(0, 0, 2);    // первый раз обновляем через 2 сек
            alarmTimer.Tick += alarmTimer_Tick;
            alarmTimer.Start();
            // первый раз обновить вручную
            //UpdateAlarmGrids();

            // таймер Часы
            clockTimer.Interval = new TimeSpan(0, 0, 1);
            clockTimer.Tick += clockTimer_Tick;
            clockTimer.Start();

            UpdateActualInfo();
            App.StartInquiry();
            App.Logger.Log("Запуск окна программы ");    //v1.0.0.40
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // создать SaveProgressWindow
            App.SaveManager = new SaveProgressWindow();
            App.SaveManager.Owner = this;

            // создать LowBatteryWindow
            App.LowBatteryManager = new LowBatteryWindow();
            App.LowBatteryManager.Owner = this;
        }

        private void Window_Unloaded(object sender, RoutedEventArgs e)
        {
            
        }

        void CombSigs_DataReceived(object sender, EventArgs e)
        {
            // получены новые данные - обновить форму
            if (!this.Dispatcher.HasShutdownStarted)
            {
                // если UpdateWindow не запланировно, запланировать его выполнение (даже если он выполняется)
                // если UpdateWindow уже запланировано - уйти
                // Смысл: не планировать обновление > 1 раза, т.к. это бессмысленно
                // никаких блокировок, просто проверка
                if (invokeUpdateEvent.WaitOne(0))   // тест состояния события синхронизации
                {
                    Dispatcher.InvokeAsync(UpdateWindow);   // 0.02 мс
                    // Dispatcher.Invoke(UpdateWindow);     // 0.2 мс
                }
            }
        }

        private void UpdateAccelData(AccelInquiry inquirer, SkipViewer skip)
        {
            long i = inquirer.Index - 1;
            skip.X = inquirer.X[i];
            skip.Y = inquirer.Y[i];
            skip.Z = inquirer.Z[i];

            skip.maxX = App.Settings.AccelHighAlarmLimit;   //v1.0.0.36
            skip.maxY = App.Settings.AccelHighAlarmLimit;   //v1.0.0.36
            skip.maxZ = App.Settings.AccelHighAlarmLimit;   //v1.0.0.36

            // TODO: DEBUG: calc max periodically
            /*
            double periodSec = 5.0;
            if (inquirer.GetIndexTime(i) > inquirer.NextMaxUpdate)
            {
                long startIndex = inquirer.GetActualIndex(inquirer.NextMaxUpdate.AddSeconds(-periodSec));
                inquirer.NextMaxUpdate = inquirer.NextMaxUpdate.AddSeconds(periodSec);
                int maxX = -10000, maxY = -10000, maxZ = -10000;
                int minX = +10000, minY = +10000, minZ = +10000;
                for (long j = startIndex + 1; j <= i; j++)
                {
                    if (inquirer.X[j] > maxX) maxX = inquirer.X[j];
                    if (inquirer.X[j] < minX) minX = inquirer.X[j];
                    if (inquirer.Y[j] > maxY) maxY = inquirer.Y[j];
                    if (inquirer.Y[j] < minY) minY = inquirer.Y[j];
                    if (inquirer.Z[j] > maxZ) maxZ = inquirer.Z[j];
                    if (inquirer.Z[j] < minZ) minZ = inquirer.Z[j];
                }
                skip.maxX = maxX - minX;
                skip.maxY = maxY - minY;
                skip.maxZ = maxZ - minZ;
            }
            */

            if (App.StatMode)
            {
                skip.Y = inquirer.Device.Modbus.NoAnswerCount;
                skip.Z = (int)inquirer.LastResponseTime.TotalMilliseconds;
            }

            // вывод при потере соединения с устройством
            skip.NoConnectionAccel = (inquirer.Status == InquirerStatus.NoConnection);
            
            // при задержке данных более 2-х сек - уведомление оператору
            TimeSpan AccelLagTime = inquirer.GetDataLagTime();
            if (AccelLagTime.TotalSeconds > 2 /*&& inquirer.Status != InquirerStatus.Downloading */)
                skip.AccelLagTime = AccelLagTime;
            else skip.AccelLagTime = TimeSpan.Zero;

            skip.AccelDownloadAmount = inquirer.GetDownloadAmount();
            skip.AccelDownloadTime = inquirer.GetDownloadLag();
        }

        private void UpdateActualInfo()
        {
            // данные по ускорениям левого скипа
            UpdateAccelData(App.AccelInquiryL, LeftSkip);

            // данные по ускорениям правого скипа
            UpdateAccelData(App.AccelInquiryR, RightSkip);

            // данные по положению и скорости
            long i = App.HVInquiry.Index - 1;
            LeftSkip.V = (double)App.HVInquiry.Vl(i) / 100;
            RightSkip.V = (double)App.HVInquiry.Vr(i) / 100;
            LeftSkip.H = (double)App.HVInquiry.Hl[i] / 1000;
            RightSkip.H = (double)App.HVInquiry.Hr[i] / 1000;

            // отсутствие связи
            LeftSkip.NoConnectionHV = RightSkip.NoConnectionHV = (App.HVInquiry.Status == InquirerStatus.NoConnection);

            // debug: статистика по связи с левым скипом в показаниях правого скипа
            if (Settings != null && Settings.DebugModeEnabled)
            {
                RightSkip.X = App.AccelInquiryL.LastCyclePeriod.TotalMilliseconds;
                //RightSkip.Y = App.AccelInquiryL.LastResponseTime.TotalMilliseconds;
                RightSkip.Y = App.AccelInquiryL.LastDataPeriod.TotalMilliseconds;
                RightSkip.Z = App.AccelInquiryL.Device.Modbus.BytesPerSecond;
                //RightSkip.Z = Math.Round(tsUpdatePeriod.TotalMilliseconds, 2);
                //RightSkip.H = (double)App.AccelInquiryL.Device.Modbus.BadAnswerCount;
                RightSkip.H = (double)App.SSI_Processor.PrevSSI;

                cbDownloadDebug.Visibility = Visibility.Visible;
                App.AccelInquiryL.DownloadModeDebug = (cbDownloadDebug.IsChecked == true);
            }

            //// Отображние инфы о комбинаторе
            //RightSkip.X = App.CombSigs.iAl;
            //RightSkip.Y = App.CombSigs.iAr;
            //RightSkip.Z = App.CombSigs.iHV;

            //// Батарея
            //LeftSkip.Z = App.AccelInquiryL.BatteryVolts * 1000;
            //RightSkip.Z = App.AccelInquiryR.BatteryVolts * 1000;
        }

        private void UpdateShaftViewPage()
        {
            // данные по положению и скорости
            ShaftViewPage.LeftSkip.Hmeters = (double)App.HVInquiry.Hl_last;
            ShaftViewPage.LeftSkip.Hstage = HVInquiry.GetStageNum(App.HVInquiry.Hl_last);
            ShaftViewPage.RightSkip.Hmeters = (double)App.HVInquiry.Hr_last;
            ShaftViewPage.RightSkip.Hstage = HVInquiry.GetStageNum(App.HVInquiry.Hr_last);

            // отсутствие связи
            ShaftViewPage.LeftSkip.NoConnectionHV = ShaftViewPage.RightSkip.NoConnectionHV = (App.HVInquiry.Status == InquirerStatus.NoConnection);
            // IPC CON connection
            ShaftViewPage.LeftSkip.NoConnectionDio = ShaftViewPage.RightSkip.NoConnectionDio = (App.DioInquiry.Status == InquirerStatus.NoConnection);

            // set battery level as 0% if no connection for a long time
            double BattLvl; //v1.0.0.42
            //if (App.AccelInquiryL.GetDownloadLag().TotalSeconds > 600)
            //if (App.AccelInquiryL.GetDataLagTime().TotalSeconds > 600)  //v1.0.0.36   //v1.0.0.43
            //{
            //    ShaftViewPage.LeftSkip.BatteryLevel = -1;
            //    App.AccelInquiryL.BatteryPerc = (byte)0;    //v1.0.0.41
            //} 
            //else
            //{
                BattLvl = App.LowBatteryManager.BatteryPercent(App.AccelInquiryL.BatteryVolts);     //v1.0.0.42
                ShaftViewPage.LeftSkip.BatteryLevel = BattLvl;                                      //v1.0.0.42
                App.AccelInquiryL.BatteryPerc = (BattLvl == -2) ? (byte)0 : (byte)(BattLvl + 100);    //v1.0.0.42
            //}
             
            // the same for R skip
            //if (App.AccelInquiryR.GetDownloadLag().TotalSeconds > 600)
            //if (App.AccelInquiryR.GetDataLagTime().TotalSeconds > 600)  //v1.0.0.36   //v1.0.0.43
            //{
            //    ShaftViewPage.RightSkip.BatteryLevel = -1;
            //    App.AccelInquiryR.BatteryPerc = (byte)0;    //v1.0.0.41 
            //}
            //else
            //{
                BattLvl = App.LowBatteryManager.BatteryPercent(App.AccelInquiryR.BatteryVolts);     //v1.0.0.42
                ShaftViewPage.RightSkip.BatteryLevel = BattLvl;                                     //v1.0.0.42
                App.AccelInquiryR.BatteryPerc = (BattLvl == -2) ? (byte)0 : (byte)(BattLvl + 100);    //v1.0.0.42 
            //}
            
        }

        private void UpdateWindow()
        {
            // разрешить планировать выполнение метода по событию DataReceived
            invokeUpdateEvent.Set();

            try
            {
                // обновление не чаще раза в 100 мс
                if (!swUpdateWindow.IsRunning) swUpdateWindow.Start();
                TimeSpan tsUpdatePeriod = swUpdateWindow.Elapsed;   // сколько прошло с предыдущего обновления
                if (tsUpdatePeriod.TotalMilliseconds < 100) return;
                swUpdateWindow.Restart();

                if (PageFrame.Visibility == System.Windows.Visibility.Hidden)
                {
                    UpdateActualInfo();
                }

                // обновить графики, если они видимы
                if ((PageFrame.Content == GraphViewPage) && (PageFrame.Visibility == System.Windows.Visibility.Visible))
                    this.GraphViewPage.RealtimeUpdate();

                // TODO: здесь обновляется состояние батарей
                App.LowBatteryManager.UpdateVolts(App.AccelInquiryL.BatteryVolts, App.AccelInquiryR.BatteryVolts);

                if (PageFrame.Content == ShaftViewPage && (PageFrame.Visibility == System.Windows.Visibility.Visible))
                {
                    UpdateShaftViewPage();
                }
            }
            catch (Exception exc)
            {
                //string msg = App.Logger.LogError("MainWindow.UpdateWindow: ОШИБКА ОТОБРАЖЕНИЯ ДАННЫХ! Необходимо перезапустить программу.", exc);
                string msg = App.Logger.LogError("MainWindow.UpdateWindow: ОШИБКА ОТОБРАЖЕНИЯ ДАННЫХ! ", exc);
                //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                //throw exc;
            }
        }

        private void btnShaftView_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Основной
            PageFrame.Content = ShaftViewPage;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }

        private void btnShaftViewLeft_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Левый подробно
            PageFrame.Content = ShaftSkipDetailsL;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }
        private void btnShaftViewRight_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Правый подробно
            PageFrame.Content = ShaftSkipDetailsR;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }

        public void ShowCompareSkipsL()
        {
            // Вид - Левый подробно
            PageFrame.Content = CompareSkipByDaysPageL;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }
        public void ShowCompareSkipsR()
        {
            // Вид - Правый подробно
            PageFrame.Content = CompareSkipByDaysPageR;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }

        private void btnViewGraph_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Графики
            PageFrame.Content = GraphViewPage;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
        }

        private void btnViewAlarms_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Сообщения
            Mouse.OverrideCursor = Cursors.Wait;
            PageFrame.Content = AlarmsViewPage;
            PageFrame.Visibility = System.Windows.Visibility.Visible;
            Mouse.OverrideCursor = null;
        }

        private void btnViewActualInfo_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Реальное время
            Mouse.OverrideCursor = Cursors.Wait;
            UpdateActualInfo();
            PageFrame.Visibility = System.Windows.Visibility.Hidden;
            UpdateAlarmGrids();
            Mouse.OverrideCursor = null;
        }

        private void btnConfig_Click(object sender, RoutedEventArgs e)
        {
            // Вид - Конфиг
            if (PasswordViewPage == null)
            {
                PasswordViewPage = new PasswordViewPage();
                PasswordViewPage.PasswordEntered += PasswordViewPage_PasswordEntered;
            }
            else
                PasswordViewPage.ResetPassword();

            PageFrame.Content = PasswordViewPage;
            PageFrame.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Проверка введенного пароля. Если правильный - к странице Конфигурации
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void PasswordViewPage_PasswordEntered(object sender, EventArgs e)
        {
            if (PasswordViewPage.Password == Settings.Password)
            {
                ConfigViewPage config = new ConfigViewPage();
                PageFrame.Content = config;
            }
        }

        /// <summary>
        /// Событие: Появился новый аларм - обновить таблицы алармов
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Archive_NewAlarmAdded(object sender, EventArgs e)
        {
            if (!Dispatcher.HasShutdownStarted) Dispatcher.InvokeAsync(UpdateAlarmGrids);
        }

        void alarmTimer_Tick(object sender, EventArgs e)
        {
            // периодическое обновление алармов
            UpdateAlarmGrids();
            // если первый раз - устанавливаем правильный период обновления
            if (alarmTimer.Interval < alarmUpdatePeriod)
            {
                alarmTimer.Interval = alarmUpdatePeriod;    // раз в 5 минут
                alarmTimer.Stop();
                alarmTimer.Start();
            }
        }
        /// <summary>
        /// Обновляем аларм-данные по левому и правому скипам
        /// </summary>
        private void UpdateAlarmGrids()
        {
            if (PageFrame.IsVisible) return;
            //UpdateAlarmGrid("L", LeftSkip.AlarmsGrid);
            //UpdateAlarmGrid("R", RightSkip.AlarmsGrid);

            Task.Factory.StartNew(() => 
                {
                    UpdateAlarmGrid("L", LeftSkip.AlarmsGrid);    
                    UpdateAlarmGrid("R", RightSkip.AlarmsGrid);   
                }
            );
        }

        private void UpdateAlarmGrid(string skipName, DataGrid dataGrid)
        {
            // период, за который отображаются алармы
            TimeSpan AlarmsPeriod = new TimeSpan(0, 30, 0);     // 30 минут

            try
            {
                using (DB.KarstContext db = new DB.KarstContext())
                {
                    DateTime FromTime = DateTime.Now.Subtract(AlarmsPeriod);

                    var msgs = from m in db.AlarmMessages
                               where m.Time >= FromTime
                               where m.SkipName == skipName
                               select m;

                    // сортировка по времени
                    msgs = msgs.OrderByDescending(m => m.Time);
                    // взять TOP N шт.
                    msgs = msgs.Take(2);
                    msgs.Load();

                    Dispatcher.Invoke(() =>
                        {
                            if (Dispatcher.HasShutdownStarted) return;

                            // обновление таблиц на экране
                            if (db.AlarmMessages.Local.Count > 0)
                            {
                                dataGrid.ItemsSource = db.AlarmMessages.Local;
                                dataGrid.Visibility = Visibility.Visible;
                            }
                            else
                                dataGrid.Visibility = Visibility.Hidden;
                        }
                    );
                }
            }
            catch (System.Data.Entity.Core.ProviderIncompatibleException exc)
            {
                string msg = App.Logger.LogError("UpdateAlarmGrid ProviderIncompatibleException: Не удается найти MS SQL LocalDB.", exc);
                MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (SystemException exc)
            {
                string msg = App.Logger.LogError("MainWindow.UpdateAlarmGrid: Не удается обновить таблицу последних сообщений на главном экране. Пожалуйста, проверьте загрузку таблицы на вкладке Сообщения и затем вернитесь на вкладку Основного вида.", exc);
                MessageBox.Show(msg, "Внимание", MessageBoxButton.OK, MessageBoxImage.Exclamation);
                //throw exc;
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError("MainWindow.UpdateAlarmGrid: КРИТИЧЕСКАЯ ОШИБКА. Не удается обновить таблицу последних сообщений на главном экране. Пожалуйста, проверьте загрузку таблицы на вкладке Сообщения и затем вернитесь на вкладку Основного вида.", exc);
                MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }


        /// <summary>
        /// Таймер Часов
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void clockTimer_Tick(object sender, EventArgs e)
        {
            if (DateTime.Now.Minute != clockMinutes)
            {
                clockMinutes = DateTime.Now.Minute;
                lblTime.Content = DateTime.Now.ToString("HH:mm | dd.MM");
            }
        }

    }
}
