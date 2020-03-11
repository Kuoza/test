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
    public partial class ShaftSkipDetailsPage: Page
    {
        public ShaftSkipDetailsPage()
        {
            InitializeComponent();

            // TODO: review update, consider L/R cycles when StageLoadsUpdated
            App.HVInquiry.HlCycleEnded += DataUpdatedHandler;
            App.HVInquiry.HrCycleEnded += DataUpdatedHandler;

            App.Archive.StageLoadsUpdated += DataUpdatedHandler;

            if (App.ReadOnlyMode)
            {
                // auto update by timer
                System.Windows.Threading.DispatcherTimer periodicRefresh = new System.Windows.Threading.DispatcherTimer();
                periodicRefresh.Tick += DataUpdatedHandler;
                periodicRefresh.Interval = new TimeSpan(0, 0, App.Settings.ReadOnlyUpdateDataPeriodSeconds);   // check every _X_ seconds
                periodicRefresh.Start();
            }

        }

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
            string[] axises = new string[] { "X", "Y" };

            int historyDepth = App.Settings.AvgForCyclesCount;
            // TODO: DEBUG
                        // including LastNsk, that's why + 1
            int from = App.Archive.LastNsk - historyDepth + 1;
            var superData = App.Archive.LoadStagesData(from, historyDepth, this.SkipIndex, 0);
            var msgsPos = App.Archive.DataByStages(
                            App.Archive.FilterStagesData(from, historyDepth, this.SkipIndex, 1, superData)
                            );
            var msgsNeg = App.Archive.DataByStages(
                            App.Archive.FilterStagesData(from, historyDepth, this.SkipIndex, -1, superData)
                            );

            foreach (string axisName in axises)
            {
                ShaftAxisDetailsViewer skipControl = (axisName == "X") ? AxisX : AxisY;

                for (int i = 1; i <= 10; i++)
                {
                    List<StageLoads> VskPosAlarmsForCycle = new List<StageLoads>();
                    List<StageLoads> VskNegAlarmsForCycle = new List<StageLoads>();

                    /*
                                        VskPosAlarmsForCycle = App.Archive.DataByStages(App.Archive.LastNsk - i, 1, this.SkipIndex, 1);
                                        VskNegAlarmsForCycle = App.Archive.DataByStages(App.Archive.LastNsk - i, 1, this.SkipIndex, -1);
                                        */
                    VskPosAlarmsForCycle = App.Archive.DataByStages(
                                       App.Archive.FilterStagesData(App.Archive.LastNsk - i + 1, 1, this.SkipIndex, 1, superData)
                        );
                    VskNegAlarmsForCycle = App.Archive.DataByStages(
                                       App.Archive.FilterStagesData(App.Archive.LastNsk - i + 1, 1, this.SkipIndex, -1, superData)
                        );


                    skipControl.SkipUp.History[i].StagesLoads = ShaftView.LoadsByStage(VskPosAlarmsForCycle, axisName);
                    skipControl.SkipDown.History[i].StagesLoads = ShaftView.LoadsByStage(VskNegAlarmsForCycle, axisName);
                }

                skipControl.SkipUp.Average.StagesLoads = ShaftView.LoadsByStage(msgsPos, axisName);
                //skipControl.SkipUp.Deviation.StagesLoads = ShaftView.LoadsByStage(msgsPos, axisName);

                skipControl.SkipDown.Average.StagesLoads = ShaftView.LoadsByStage(msgsNeg, axisName);
                //skipControl.SkipDown.Deviation.StagesLoads = ShaftView.LoadsByStage(msgsNeg, axisName);
            }
        }

        private void RefreshData_Obsolete()
        {
            string[] skips = new string[] { "X", "Y" };

            foreach (string skipName in skips)
            {
                ShaftAxisDetailsViewer skipControl = (skipName == "X") ? AxisX : AxisY;

                List<AlarmMessage> PosAxisAvgAlarms = new List<AlarmMessage>();
                List<AlarmMessage> NegAxisAvgAlarms = new List<AlarmMessage>();
                for (int i = 1; i <= 10; i++)
                {
                    List<AlarmMessage> VskPosAlarms = new List<AlarmMessage>();
                    List<AlarmMessage> VskNegAlarms = new List<AlarmMessage>();
                    foreach (AlarmMessage msg in App.Archive.DataForCycle(App.Archive.LastNsk - i, SkipIndex))
                    {
                        // is msg related to axis
                        if ((msg.Xalm && skipName == "X") || (msg.Yalm && skipName == "Y"))
                        {
                            // clean msg from other axises alarms
                            if (skipName == "X")
                            {
                                msg.Yalm = msg.Zalm = false;
                                msg.Y = msg.Z = 0;
                            }
                            else if (skipName == "Y")
                            {
                                msg.Xalm = msg.Zalm = false;
                                msg.X = msg.Z = 0;
                            }

                            // categorize msg by speed
                            if (msg.Vsk > 0)
                            {
                                VskPosAlarms.Add(msg);
                                PosAxisAvgAlarms.Add(msg);
                            }
                            else if (msg.Vsk < 0)
                            {
                                VskNegAlarms.Add(msg);
                                NegAxisAvgAlarms.Add(msg);
                            }
                        }
                    }
                    skipControl.SkipUp.History[i].AlarmStages = ShaftSkipDetailsPage.MessagesToStages(VskPosAlarms);
                    skipControl.SkipUp.Average.AlarmStages = ShaftSkipDetailsPage.MessagesToStages(PosAxisAvgAlarms);
                    //skipControl.SkipUp.Deviation.AlarmStages = ShaftSkipDetailsPage.MessagesToStages(PosAxisAvgAlarms);

                    skipControl.SkipDown.History[i].AlarmStages = ShaftSkipDetailsPage.MessagesToStages(VskNegAlarms);
                    skipControl.SkipDown.Average.AlarmStages = ShaftSkipDetailsPage.MessagesToStages(NegAxisAvgAlarms);
                    //skipControl.SkipDown.Deviation.AlarmStages = ShaftSkipDetailsPage.MessagesToStages(NegAxisAvgAlarms);
                }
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

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (SkipIndex == "L")
            {
                App.MainWindowInstance.ShowCompareSkipsL();
            } else
            {
                App.MainWindowInstance.ShowCompareSkipsR();
            }
        }
    }
}
