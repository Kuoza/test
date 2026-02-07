using System;
using System.Collections.Generic;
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
    /// Interaction logic for SkipViewer.xaml
    /// </summary>
    public partial class SkipShaftViewer : UserControl
    {
        public SkipShaftViewer()
        {
            InitializeComponent();

            lbSkipPosition.Content = (double)-340.8;
            lbPosStage.Content = (double)8;
            msgAccelNoConn.Visibility = Visibility.Hidden;
            msgHVNoConn.Visibility = Visibility.Hidden;
        }

        public string Header
        {
            get { return (string)lbHeader.Content; }
            set { lbHeader.Content = value; }
        }

        private TimeSpan _AccelLagTime;
        /// <summary>
        /// Отставание передачи данных по акселлерометрам. При задании в не ноль показывает предупредительное сообщение
        /// </summary>
        public TimeSpan AccelLagTime
        {
            get { return _AccelLagTime; }
            set
            {
                if (_AccelLagTime == value) return;
                _AccelLagTime = value;

                if (!NoConnectionAccel && (value > TimeSpan.Zero))
                {
                    txtAccelDataLag.Text = "Отставание передачи данных на " + (int)value.TotalSeconds + " сек.";
                    msgAccelDataLag.Visibility = Visibility.Visible;
                    AccelEnabled = false;
                }
                else
                {
                    msgAccelDataLag.Visibility = Visibility.Hidden;
                    if (!NoConnectionAccel) AccelEnabled = true;
                }
            }
        }

        private TimeSpan _AccelDownloadTime;
        /// <summary>
        /// Время, насколько отстает докачка данных от актуальных. При задании в не ноль показывает предупредительное сообщение
        /// </summary>
        public TimeSpan AccelDownloadTime
        {
            get { return _AccelDownloadTime; }
            set
            {
                if (_AccelDownloadTime == value) return;
                _AccelDownloadTime = value;

                if (!NoConnectionAccel && (value > TimeSpan.Zero) && _AccelLagTime == TimeSpan.Zero)
                {
                    txtAccelDataDownload.Text = "Докачка данных: " + (int)value.TotalSeconds + " сек.  (осталось " + (int)AccelDownloadAmount.TotalSeconds + " сек)";
                    msgAccelDataDownload.Visibility = Visibility.Visible;
                    msgAccelDataLag.Visibility = Visibility.Hidden;
                }
                else
                {
                    msgAccelDataDownload.Visibility = Visibility.Hidden;
                }
            }
        }

        /// <summary>
        /// How much data should be downloaded (in time units)
        /// </summary>
        public TimeSpan AccelDownloadAmount { get; internal set; }

        private bool _NoConnectionAccel = false;
        /// <summary>
        /// Управляет выводом сообщения о потере соединения с устройством
        /// </summary>
        public bool NoConnectionAccel
        {
            get { return _NoConnectionAccel; }
            set
            {
                if (_NoConnectionAccel == value) return;
                _NoConnectionAccel = value;

                if (value)
                {
                    msgAccelDataLag.Visibility = Visibility.Hidden;
                    msgAccelNoConn.Visibility = Visibility.Visible;
                    AccelEnabled = false;
                }
                else
                {
                    msgAccelNoConn.Visibility = Visibility.Hidden;
                    AccelEnabled = true;
                }
            }
        }

        /// <summary>
        /// Затемняет элементы отображения ускорений, если false
        /// </summary>
        public bool AccelEnabled
        {
            get { return true; }
            set
            {
                if (value)
                {
                    //acX.Enabled = acY.Enabled = acZ.Enabled = true;
                    //acX.Opacity = acY.Opacity = acZ.Opacity = 1.0;
                }
                else
                {
                    //acX.Enabled = acY.Enabled = acZ.Enabled = false;
                    //acX.Opacity = acY.Opacity = acZ.Opacity = 0.5;
                }
            }
        }

        private bool _NoConnectionHV = false;
        /// <summary>
        /// Отображает отсутствие соединения с контроллером, передающим скорость и положение
        /// </summary>
        public bool NoConnectionHV
        {
            get { return _NoConnectionHV; }
            set
            {
                if (_NoConnectionHV == value) return;
                _NoConnectionHV = value;

                if (value)
                {
                    lbSkipPosition.Background = lbPosStage.Background = Brushes.LightGray;
                    lbSkipPosition.Opacity = lbPosStage.Opacity = 0.5;
                    msgHVNoConn.Visibility = Visibility.Visible;
                }
                else
                {
                    lbSkipPosition.Background = lbPosStage.Background = null;
                    lbSkipPosition.Opacity = lbPosStage.Opacity = 1.0;
                    msgHVNoConn.Visibility = Visibility.Hidden;
                }
            }
        }

        public double Hmeters
        {
            get { return (double)lbSkipPosition.Content; }
            set { lbSkipPosition.Content = value; }
        }

        public int Hstage
        {
            get { return (int)lbPosStage.Content; }
            set { lbPosStage.Content = value; }
        }

        private double _batteryLevel;
        public double BatteryLevel
        {
            get { return _batteryLevel; }
            set
            {
                if (value < 0)   //v1.0.0.41
                {
                    if (value != -1 && value != -2) _batteryLevel = 0;   //v1.0.0.41
                    _batteryLevel = (value == -1) ? value : _batteryLevel;  //v1.0.0.41
                }
                if (value >= 0) _batteryLevel = value;   //v1.0.0.41
                if (value > 100) _batteryLevel = 100;   //v1.0.0.41
                //v1.0.0.41 _batteryLevel = (value >= -1) ? value : _batteryLevel;   //при отсутствии связи по таймауту(-1) уровень батареи < 0, при отсутствии данных(-2) уровень батареи прежний
                lbBattery.Content = (_batteryLevel >= 0) ? _batteryLevel.ToString("F0") + "%" : "--";
            }
        }

        private bool _NoConnectionDio = true;
        /// <summary>
        /// Manages with label about no connection to DIO device
        /// </summary>
        public bool NoConnectionDio
        {
            get { return _NoConnectionDio; }
            set
            {
                if (_NoConnectionDio == value) return;
                _NoConnectionDio = value;

                if (value)
                {
                    msgModesNoConn.Visibility = Visibility.Visible;
                }
                else
                {
                    msgModesNoConn.Visibility = Visibility.Hidden;
                }
            }
        }
    }
}
