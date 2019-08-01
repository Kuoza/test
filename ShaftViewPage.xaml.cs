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
    public partial class ShaftView: Page
    {
        public ShaftView()
        {
            InitializeComponent();
            calendar.SelectedDate = DateTime.Now.AddHours(-App.Settings.DayBeginHour);

            System.Windows.Threading.DispatcherTimer dispatcherTimer = new System.Windows.Threading.DispatcherTimer();
            dispatcherTimer.Tick += checkCalendarTimer_Tick;
            dispatcherTimer.Interval = CalendarCheckInterval;   // check every 5 minutes
            dispatcherTimer.Start();

            if (App.Settings.ReadOnlyMode)
            {
                System.Windows.Threading.DispatcherTimer periodicRefresh = new System.Windows.Threading.DispatcherTimer();
                periodicRefresh.Tick += periodicRefreshTimer_Tick;
                periodicRefresh.Interval = new TimeSpan(0, 0, App.Settings.ReadOnlyUpdateDataPeriodSeconds);   // check every _X_ seconds
                periodicRefresh.Start();
            }

            App.HVInquiry.HlCycleEnded += HVInquiry_HlCycleEnded;
            App.HVInquiry.HrCycleEnded += HVInquiry_HlCycleEnded;
        }

        private DateTime PreviousCalendarChange = DateTime.Now;
        private TimeSpan CalendarCheckInterval = new TimeSpan(0, 5, 0);

        private void checkCalendarTimer_Tick(object sender, EventArgs e)
        {
            DateTime Now = DateTime.Now;
            if ((Now - PreviousCalendarChange) > CalendarCheckInterval)
            {
                calendar.SelectedDate = DateTime.Now.AddHours(-App.Settings.DayBeginHour);
            }
        }

        // Periodic update in Read Only mode (Copy of HL cycle ended)
        private void periodicRefreshTimer_Tick(object sender, EventArgs e)
        {
            if ((this.IsVisible) && (!this.Dispatcher.HasShutdownStarted))
            {
                // force to fetch latest LastNsk from DB
                App.Archive.LastNsk = -1;
                // update data on screen
                this.Dispatcher.InvokeAsync(RefreshData);
            }
        }

        private void HVInquiry_HlCycleEnded(object sender, EventArgs e)
        {
            if ((this.IsVisible) && (!this.Dispatcher.HasShutdownStarted))
            {
                this.Dispatcher.InvokeAsync(RefreshData);
            }
        }


        // TODO: put in shared place, because it's used in many places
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

        public static int[] LoadsByStage(List<StageLoads> stageLoads, string axis = "XY")
        {            
            int[] stages = new int[1000];       // TODO: get max stages
            // data is missing by default, fill with -1
            for (int i = 0; i < stages.Length; i++) stages[i] = -1;

            foreach (StageLoads stageLoad in stageLoads)
            {
                int i = (int)stageLoad.StageNum - HVInquiry.StageOffset;
                if (i < 0) continue;
                if (stageLoad.IsMissing) continue;

                if (axis == "XY")
                {
                    stages[i] = Math.Max(Math.Max(stageLoad.X, stageLoad.Y), stages[i]);
                } else if (axis == "X")
                {
                    stages[i] = Math.Max(stageLoad.X, stages[i]);
                } else if (axis == "Y")
                {
                    stages[i] = Math.Max(stageLoad.Y, stages[i]);
                }
            }
            return stages;
        }

        public static int[] FreqByStage(List<StageTriggerCount> stageCounters, int cycles, short direction = 0)
        {
            int[] stages = new int[1000];       // TODO: get max stages
            foreach (StageTriggerCount stageCount in stageCounters)
            {
                int i = (int)stageCount.StageNum - HVInquiry.StageOffset;
                if (i < 0) continue;
                if (cycles > 3)
                {
                    int field = stageCount.Count;
                    if (direction > 0)
                    {
                        field = stageCount.CountPos;
                    }
                    if (direction < 0)
                    {
                        field = stageCount.CountNeg;
                    }
                    int mult = App.Settings.MultShaftFrequency;     // percents --> to some value to show red and yellow zones
                    stages[i] = field * 100    * mult    / cycles;
                }
            }
            return stages;
        }

        private Dictionary<DateTime, int> StartCycleOfDay = new Dictionary<DateTime, int>();
        private Dictionary<DateTime, int> EndCycleOfDay = new Dictionary<DateTime, int>();
        private DateTime LastRefreshedDate = new DateTime();

        private void RefreshData()
        {
            string[] skips = new string[] { "L", "R" };

            // determine date selected in calendar (or set `today`)
            // cache startCycle for some day
            int startCycle;
            // use App.Archive.LastNsk for today
            int endCycle;

            DateTime date;
            DateTime Now = DateTime.Now;
            DateTime nowDate = Now.AddHours(-App.Settings.DayBeginHour).Date;
            if (calendar.SelectedDate.HasValue)
            {
                date = calendar.SelectedDate.Value.Date;
            } else
            {
                date = nowDate;
            }

            bool today = false;
            if (date == nowDate)
            {
                today = true;
            }

            if (LastRefreshedDate == date && !today)
            {
                // calender date selected and data is already on screen
                return;
            }
            LastRefreshedDate = date;


            // determine Begin cycle number using cache
            if (StartCycleOfDay.ContainsKey(date) && StartCycleOfDay[date] > 1)
            {
                startCycle = StartCycleOfDay[date];
            }
            else
            {
                int? c = App.Archive.GetBeginCycleForDay(date);
                if (c.HasValue)
                {
                    // got value, cache
                    startCycle = StartCycleOfDay[date] = c.Value;
                }
                else
                {
                    // data from future, no cache
                    startCycle = App.Archive.LastNsk + 1;
                }
            }

            // determine End cycle number using cache
            // End cycle of today is always known = LastNsk
            if (!today)
            {
                if (EndCycleOfDay.ContainsKey(date) && EndCycleOfDay[date] > 1)
                {
                    endCycle = EndCycleOfDay[date];
                }
                else
                {
                    int? c = App.Archive.GetEndCycleForDay(date);
                    if (c.HasValue)
                    {
                        // got value, cache
                        endCycle = EndCycleOfDay[date] = c.Value;
                    }
                    else
                    {
                        // data from very start, no cache
                        endCycle = 1;
                    }
                }
            } else
            {
                endCycle = App.Archive.LastNsk;
            }

            foreach (string skipName in skips)
            {
                List<AlarmMessage> VskPosAlarms = new List<AlarmMessage>();
                List<AlarmMessage> VskNegAlarms = new List<AlarmMessage>();
                int historyDepth = App.Settings.AvgForCyclesCount;

                SkipShaftViewer skipControl = (skipName == "L") ? LeftSkip : RightSkip;

                // Count number of cycles since day begin
                int cycles = endCycle - startCycle;
                skipControl.lbCycles.Content = cycles;

                // TODO: show (fetch cycles number) for cycles of selected date
                // TODO: cache them
                //var msgs = App.Archive.GroupByStage(App.Archive.LastNsk - historyDepth, App.Archive.LastNsk, skipName, App.Settings.AccelAlarmLimit);       // red zone
                try
                {
                    var msgs = App.Archive.GroupByStage(startCycle, endCycle, skipName, App.Settings.AccelAlarmLimit);       // red zone
                    skipControl.SkipUp.StagesLoads = ShaftView.FreqByStage(msgs, cycles, +1);
                    skipControl.SkipDown.StagesLoads = ShaftView.FreqByStage(msgs, cycles, -1);
                    skipControl.AlarmsGrid.ItemsSource = msgs;
                }
                catch (SystemException e)
                {
                    MessageBox.Show("Ошибка обновления данных на экране: " + e.ToString());
                    return;
                }
            }
        }

        private void RefreshData_V2_Multicolor_LastTable()
        {
            string[] skips = new string[] { "L", "R" };

            foreach (string skipName in skips)
            {
                List<AlarmMessage> VskPosAlarms = new List<AlarmMessage>();
                List<AlarmMessage> VskNegAlarms = new List<AlarmMessage>();
                int historyDepth = App.Settings.AvgForCyclesCount;
                var msgsPos = App.Archive.DataByStages(App.Archive.LoadStagesData(App.Archive.LastNsk - historyDepth, historyDepth, skipName, 1));
                var msgsNeg = App.Archive.DataByStages(App.Archive.LoadStagesData(App.Archive.LastNsk - historyDepth, historyDepth, skipName, -1));

                SkipShaftViewer skipControl = (skipName == "L") ? LeftSkip : RightSkip;
                skipControl.SkipUp.StagesLoads = ShaftView.LoadsByStage(msgsPos);
                skipControl.SkipDown.StagesLoads = ShaftView.LoadsByStage(msgsNeg);

                // MAYBE: rewrite it for speed
                var msgs = App.Archive.DataForCycle(App.Archive.LastNsk - historyDepth, skipName, "timeDesc", historyDepth);            
                skipControl.AlarmsGrid.ItemsSource = msgs;
            }
        }


        private void RefreshData_Obsolete()
        {
            string[] skips = new string[] { "L", "R" };

            foreach (string skipName in skips)
            {
                List<AlarmMessage> VskPosAlarms = new List<AlarmMessage>();
                List<AlarmMessage> VskNegAlarms = new List<AlarmMessage>();
                int historyDepth = 5;
                var msgs = App.Archive.DataForCycle(App.Archive.LastNsk - historyDepth, skipName, "timeDesc", historyDepth);
                foreach (AlarmMessage msg in msgs)
                {
                    if (msg.Vsk > 0)
                    {
                        VskPosAlarms.Add(msg);
                    }
                    else if (msg.Vsk < 0)
                    {
                        VskNegAlarms.Add(msg);
                    }
                }
                SkipShaftViewer skipControl = (skipName == "L") ? LeftSkip : RightSkip;
                skipControl.SkipUp.AlarmStages = ShaftView.MessagesToStages(VskPosAlarms);
                skipControl.SkipDown.AlarmStages = ShaftView.MessagesToStages(VskNegAlarms);
                skipControl.AlarmsGrid.ItemsSource = msgs;
            }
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
                this.RefreshData();
            }
        }

        private void selectedDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.IsVisible)
            {
                this.PreviousCalendarChange = DateTime.Now;
                this.RefreshData();
            }
        }
    }
}
