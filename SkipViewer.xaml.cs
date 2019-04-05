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
    public partial class SkipViewer : UserControl
    {
        public SkipViewer()
        {
            InitializeComponent();

            lbSkipPosition.Content = (double)-340.8;
            lbSpeed.Content = (double)8.3;
            msgAccelNoConn.Visibility = Visibility.Hidden;
            msgHVNoConn.Visibility = Visibility.Hidden;
        }

        public string Header
        {
            get { return (string)lbHeader.Content; }
            set { lbHeader.Content = value; }
        }

        public double X
        {
            get { return acX.Value; }
            set { acX.Value = value; }
        }

        public double Y
        {
            get { return acY.Value; }
            set { acY.Value = value; }
        }

        public double Z
        {
            get { return acZ.Value; }
            set { acZ.Value = value; }
        }

        public double maxX
        {
            get { return (double)lbXmax.Content; }
            set { lbXmax.Content = value; }
        }
        public double maxY
        {
            get { return (double)lbYmax.Content; }
            set { lbYmax.Content = value; }
        }
        public double maxZ
        {
            get { return (double)lbZmax.Content; }
            set { lbZmax.Content = value; }
        }


        public Brush BrushX
        {
            get { return acX.ForeBrush; }
            set { acX.ForeBrush = value; }
        }

        public Brush BrushY
        {
            get { return acY.ForeBrush; }
            set { acY.ForeBrush = value; }
        }
        public Brush BrushZ
        {
            get { return acZ.ForeBrush; }
            set { acZ.ForeBrush = value; }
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
            get { return (acX.Background == null); }
            set
            {
                if (value)
                {
                    acX.Enabled = acY.Enabled = acZ.Enabled = true;
                    acX.Opacity = acY.Opacity = acZ.Opacity = 1.0;
                }
                else
                {
                    acX.Enabled = acY.Enabled = acZ.Enabled = false;
                    acX.Opacity = acY.Opacity = acZ.Opacity = 0.5;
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
                    lbSkipPosition.Background = lbSpeed.Background = Brushes.LightGray;
                    lbSkipPosition.Opacity = lbSpeed.Opacity = 0.5;
                    msgHVNoConn.Visibility = Visibility.Visible;
                }
                else
                {
                    lbSkipPosition.Background = lbSpeed.Background = null;
                    lbSkipPosition.Opacity = lbSpeed.Opacity = 1.0;
                    msgHVNoConn.Visibility = Visibility.Hidden;
                }
            }
        }

        public double H
        {
            get { return (double)lbSkipPosition.Content; }
            set { lbSkipPosition.Content = value; }
        }

        public double V
        {
            get { return (double)lbSpeed.Content; }
            set { lbSpeed.Content = value; }
        }
    }
}
