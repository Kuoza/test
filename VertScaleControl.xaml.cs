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
    /// Interaction logic for ShaftControl.xaml
    /// </summary>
    public partial class VertScaleControl : UserControl
    {
        public VertScaleControl()
        {
            InitializeComponent();

            this.H0 = (double)App.HVInquiry.H0 / 1000;
            this.HL = (double)App.HVInquiry.HL / 1000;
        }


        public void CreateScaleLines()
        {
            canvas.Children.Clear();

            double Hfull = H0 - HL;
            double kfi = ActualHeight / Hfull;
            double m1 = ActualHeight / (this.H0 - this.HL);

            // long ticks width
            double width = (ShowLabels) ? ActualWidth / 2 : ActualWidth;
            if (width > MaxTickWidth) width = MaxTickWidth;

            if (!UseStages)
            {
                double prevH = H0;
                for (double h = 0; h > HL - 0.1; h -= LongTicksPeriod)
                {
                    CreateShortTicks(h, prevH);
                    prevH = h;

                    double y = (H0 - h) * kfi;
                    Line line = new Line
                    {
                        X1 = 0,
                        Y1 = y,
                        X2 = width,
                        Y2 = y,
                        StrokeThickness = 2,
                        Stroke = System.Windows.Media.Brushes.Blue
                    };
                    canvas.Children.Add(line);

                    // creating labels nearby long ticks
                    // TODO: make labels near short ticks too?
                    if (h - HL < LongTicksPeriod) continue;     // do not add last label on bottom
                    double maxWidth = width;
                    int maxHeight = 20;
                    TextBlock tb = new TextBlock
                    {
                        Text = (h).ToString(),
                    };
                    Canvas.SetLeft(tb, width + 3);
                    Canvas.SetTop(tb, y - maxHeight / 2);
                    if (this.LeftScale)
                    {
                        tb.RenderTransform = new ScaleTransform(-1, 1);
                        tb.HorizontalAlignment = HorizontalAlignment.Right;
                        Canvas.SetLeft(tb, 2 * width + 3);
                    }
                    canvas.Children.Add(tb);
                }
                lbZero.Visibility = Visibility.Hidden;
                CreateShortTicks(HL, prevH);
            }

            if (UseStages)
            {
                if (HVInquiry.Stages == null) return;
                int prevI = HVInquiry.Stages.Length - 1 + HVInquiry.StageOffset;
                for (int i = 0; i >= HVInquiry.StageOffset; i -= (int)LongTicksPeriod)
                {
                    CreateStagesShortTicks(i, prevI);
                    prevI = i;
                    double h = HVInquiry.Stages[i - HVInquiry.StageOffset];

                    double y = (H0 - h) * kfi;
                    Line line = new Line
                    {
                        X1 = 0,
                        Y1 = y,
                        X2 = width,
                        Y2 = y,
                        StrokeThickness = 2,
                        Stroke = System.Windows.Media.Brushes.Blue
                    };
                    canvas.Children.Add(line);

                    // creating labels nearby long ticks
                    // TODO: make labels near short ticks too?
                    double maxWidth = width;
                    int maxHeight = 20;
                    TextBlock tb = new TextBlock
                    {
                        Text = (i ).ToString(),
                    };
                    Canvas.SetLeft(tb, width + 3);
                    Canvas.SetTop(tb, y - maxHeight / 2);
                    if (this.LeftScale)
                    {
                        tb.RenderTransform = new ScaleTransform(-1, 1);
                        tb.HorizontalAlignment = HorizontalAlignment.Right;
                        Canvas.SetLeft(tb, 2 * width + 3);
                    }
                    canvas.Children.Add(tb);
                }
                lbZero.Visibility = Visibility.Hidden;

                CreateStagesShortTicks(HVInquiry.StageOffset, prevI);
            }

            double labelsMarginL = 0, labelsMarginR = 0;
            if (this.LeftScale)
            {
                ScaleTransform st = new ScaleTransform(-1, 1);
                canvas.RenderTransform = st;
                canvas.RenderTransformOrigin = new Point(0.5, 0.5);
                // change hor alignment of text labels
                lbH0.HorizontalContentAlignment = HorizontalAlignment.Right;
                lbZero.HorizontalContentAlignment = HorizontalAlignment.Right;
                lbHL.HorizontalContentAlignment = HorizontalAlignment.Right;

                labelsMarginL = 0;
                labelsMarginR = width;
            }
            else
            {
                labelsMarginL = width;
                labelsMarginR = 0;
            }

            lbH0.Margin = new Thickness(labelsMarginL, (H0 - H0) * kfi - lbH0.ActualHeight / 2, labelsMarginR, 0);
            lbZero.Margin = new Thickness(labelsMarginL, (H0 - 0) * kfi - lbH0.ActualHeight / 2, labelsMarginR, 0);
            //lbHL.Margin = new Thickness(0, (H0 - HL) * kfi - lbH0.ActualHeight / 2, 0, 0);
            lbHL.Margin = new Thickness(labelsMarginL, 0, labelsMarginR, 0);
            if (UseStages)
            {
                lbH0.Content = (HVInquiry.Stages.Length - 1 + HVInquiry.StageOffset).ToString("");
                lbHL.Content = (HVInquiry.StageOffset).ToString("");
            }
            else
            {
                lbH0.Content = H0.ToString("0");
                lbHL.Content = HL.ToString("0");
            }

        }

        private void CreateShortTicks(double h1, double h2)
        {
            double Hfull = H0 - HL;
            double kfi = ActualHeight / Hfull;
            double shortTicksPeriod = LongTicksPeriod / ShortTicksCount;
            double width = (ShowLabels) ? ActualWidth / 4 : ActualWidth / 2;
            if (width > MaxTickWidth / 2) width = MaxTickWidth / 2;

            for (double h = h1 + shortTicksPeriod; h < h2 + 0.1; h += shortTicksPeriod)
            {
                double y = (H0 - h) * kfi;
                Line line = new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = width,
                    Y2 = y,
                    StrokeThickness = 1,
                    Stroke = System.Windows.Media.Brushes.Blue
                };
                canvas.Children.Add(line);
            }
        }

        private void CreateStagesShortTicks(int s1, int s2)
        {
            double Hfull = H0 - HL;
            double kfi = ActualHeight / Hfull;
            double shortTicksPeriod = LongTicksPeriod / ShortTicksCount;
            double width = (ShowLabels) ? ActualWidth / 4 : ActualWidth / 2;
            if (width > MaxTickWidth / 2) width = MaxTickWidth / 2;

            for (double i = s1 + shortTicksPeriod; i < s2; i += shortTicksPeriod)
            //for (double h = h1 + shortTicksPeriod; h < h2 + 0.1; h += shortTicksPeriod)
            {
                double h = HVInquiry.Stages[(int)i - HVInquiry.StageOffset];
                double y = (H0 - h) * kfi;
                if (y < 0) continue;
                Line line = new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = width,
                    Y2 = y,
                    StrokeThickness = 1,
                    Stroke = System.Windows.Media.Brushes.Blue
                };
                canvas.Children.Add(line);
            }
        }

        private double _H0 = 23;
        public double H0
        {
            get { return _H0; }
            set
            {
                if (_H0 == value) return;
                _H0 = value;

                CreateScaleLines();
            }
        }

        private double _HL = -457;
        public double HL
        {
            get { return _HL; }
            set
            {
                if (_HL == value) return;
                _HL = value;

                CreateScaleLines();
            }
        }

        private double _longTicksPeriod = 50;
        public double LongTicksPeriod
        {
            get { return _longTicksPeriod; }
            set
            {
                if (_longTicksPeriod == value) return;
                _longTicksPeriod = value;

                CreateScaleLines();
            }
        }

        private double _shortTicksCount = 5;
        public double ShortTicksCount
        {
            get { return _shortTicksCount; }
            set
            {
                if (_shortTicksCount == value) return;
                _shortTicksCount = value;

                CreateScaleLines();
            }
        }

        private double _maxTickWidth = 20;
        public double MaxTickWidth
        {
            get { return _maxTickWidth; }
            set
            {
                if (_maxTickWidth == value) return;
                _maxTickWidth = value;

                CreateScaleLines();
            }
        }

        private bool _showLabels = true;
        public bool ShowLabels
        {
            get { return _showLabels; }
            set
            {
                if (_showLabels == value) return;
                _showLabels = value;

                CreateScaleLines();
            }
        }

        private bool _leftScale = false;
        public bool LeftScale
        {
            get { return _leftScale; }
            set
            {
                if (_leftScale == value) return;
                _leftScale = value;

                CreateScaleLines();
            }
        }

        private bool _useStages = false;
        public bool UseStages
        {
            get { return _useStages; }
            set
            {
                if (_useStages == value) return;
                _useStages = value;

                CreateScaleLines();
            }
        }


        private Brush _ForeBrush;
        public Brush ForeBrush
        {
            get { return _ForeBrush; }
            set
            {
                _ForeBrush = value;
                //this.Background = value;
            }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            CreateScaleLines();
        }
    }

}
