using Karst.DB;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Karst
{
    /// <summary>
    /// Interaction logic for GraphView.xaml
    /// </summary>
    public partial class CompareSkipByDaysPage: Page
    {
        public CompareSkipByDaysPage(string skip)
        {
            InitializeComponent();

            this.Skip = skip;

            this.cyclesLabels = new Label[]
            {
                null, cycles1, cycles2, cycles3
            };

            //App.HVInquiry.HlCycleEnded += DataUpdatedHandler;
            //App.HVInquiry.HrCycleEnded += DataUpdatedHandler;
            // App.Archive.StageLoadsUpdated += DataUpdatedHandler;

            if (App.ReadOnlyMode)
            {
                // auto update by timer
                // TODO: only if current date selected
                System.Windows.Threading.DispatcherTimer periodicRefresh = new System.Windows.Threading.DispatcherTimer();
                periodicRefresh.Tick += DataUpdatedHandler;
                periodicRefresh.Interval = new TimeSpan(0, 0, App.Settings.ReadOnlyUpdateDataPeriodSeconds);   // check every _X_ seconds
                periodicRefresh.Start();
            }

        }

        public Label[] cyclesLabels { get; }

        public string Skip { get; set; }

        public bool LoadedOnce = false;

        private void DataUpdatedHandler(object sender, EventArgs e)
        {
            if ((this.IsVisible) && (!this.Dispatcher.HasShutdownStarted))
            {
                this.Dispatcher.InvokeAsync(RefreshData);
            }
        }


        public static int[] MessagesToStages(IEnumerable<AlarmMessage> messages)
        {
            int[] stages = new int[messages.Count()];
            int i = 0;
            foreach (AlarmMessage msg in messages)
            {
                stages[i] = HVInquiry.GetStageNum(msg.Hsk);
                i++;
            }
            return stages;
        }

        private void RefreshData()
        {

        }

        private void RefreshDataForDay(int elemNum, DateTime date)
        {
            string[] axises = new string[] { "X", "Y" };
            foreach (string axis in axises )
            {
                List<AlarmMessage> VskPosAlarms = new List<AlarmMessage>();
                List<AlarmMessage> VskNegAlarms = new List<AlarmMessage>();
                int historyDepth = App.Settings.AvgForCyclesCount;

                CompareSkipAxisDetailsViewer skipControl = (axis == "X") ? this.AxisX : this.AxisY;

                // Count number of cycles since day begin
                Archive.CyclesRange r = App.Archive.GetDateCycles(date);
                int cycles = r.EndCycle - r.StartCycle;
                // skipControl.lbCycles.Content = cycles;
                cyclesLabels[elemNum].Content = cycles + " цикл.";

                // Get combined loads for cycles range
                try
                {
                    //var msgs = App.Archive.GroupByStage(r.StartCycle, r.EndCycle, this.Skip, App.Settings.AccelAlarmLimit, axis);       // red zone
                    var msgs = App.Archive.GroupByStage(r.StartCycle, r.EndCycle, this.Skip, App.Settings.AccelWarningLevel, axis);       // yellow zone
                    skipControl.SkipUp.History[elemNum].StagesLoads = ShaftView.FreqByStage(msgs, cycles, +1);
                    skipControl.SkipDown.History[elemNum].StagesLoads = ShaftView.FreqByStage(msgs, cycles, -1);
                    //skipControl.AlarmsGrid.ItemsSource = msgs;

                    string dateStr = date.ToString("dd.MM");
                    skipControl.SkipUp.Labels[elemNum].Content = dateStr;
                    skipControl.SkipDown.Labels[elemNum].Content = dateStr;

                }
                catch (SystemException e)
                {
                    //MessageBox.Show("Ошибка обновления данных на экране: " + e.ToString());
                    App.Logger.LogError("Ошибка обновления данных на экране: " + e.ToString(), e);
                    return;
                }
            }
        }

        private void selectedDate_SelectedDateChanged(object sender, EventArgs e)
        {
            DatePicker dp = (sender as DatePicker);
            int num = Int32.Parse(dp.Tag as string);
            this.RefreshDataForDay(num, dp.SelectedDate.Value.Date);
        }

        private void Page_Initialized(object sender, EventArgs e)
        {

        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsVisible)
            {
                // update only today data?
                //this.RefreshData();

                if (!this.LoadedOnce)
                {
                    // init calendars and screen for the first time
                    DateTime now = App.Archive.GetNowCalendarDate();
                    calendar1.SelectedDate = now;
                    calendar2.SelectedDate = now.AddDays(-1);
                    calendar3.SelectedDate = now.AddDays(-2);
                    this.LoadedOnce = true;
                }
            }
        }


        private string _skipName;
        public string SkipName
        {
            get { return _skipName; }
            set
            {
                _skipName = value;
                AxisX.Header = value + ", Ось Бок.";
                AxisY.Header = value + ", Ось Лоб.";
            }
        }

        public string SkipIndex { get; set; }
    }
}
