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
    public partial class ShaftControl : UserControl
    {
        public ShaftControl()
        {
            InitializeComponent();

            //canvas.Children.Add(new VisualHost { Visual = drawingVisual });
            //this.StageHigh = 6;
            //this.StageLow = -110;

            if (HVInquiry.Stages == null) return;
            this.Stages = HVInquiry.Stages;
            this.H0 = App.HVInquiry.H0 / 1000;
            this.HL= App.HVInquiry.HL / 1000;

            this.WarningLevel = App.Settings.AccelWarningLevel;
            this.AlarmLevel = App.Settings.AccelAlarmLimit;
        }

        private DrawingVisual drawingVisual = new DrawingVisual();

        public void CreateStages()
        {
            if (Stages == null) return;

            canvas.Children.Clear();

            if (image.Source == null && ActualWidth > 2 && ActualHeight > 1)
            {
                this.AssignBackgroundImage();
            }
            // bug fix for displaying in UniformGrid
            if (savedBitmapWidth > 0 && ActualWidth > savedBitmapWidth)
            {
                this.AssignBackgroundImage();
            }
            this.DrawTargetBitmap();

            // add fake Rectangle to fill up all the width
            Rectangle fakeRec = new Rectangle()
            {
                Margin = new Thickness(0, 10, 0, 0),
                VerticalAlignment = VerticalAlignment.Top,
                Width = ActualWidth,
                Height = 0,
                Fill = Brushes.AliceBlue,
            };
            canvas.Children.Add(fakeRec);

            //double stepY = ActualHeight / StagesCount;
            double m1 = ActualHeight / (this.H0 - this.HL);

            for (int i = 0; i < this.StagesLoads.Length; i++)
            {
                // i - is number of stage
                int j = i;
                if (j < 0) j = 0;
                if (j > this.Stages.Length - 1) j = this.Stages.Length - 1;

                int value = this.StagesLoads[i];
                if (value < this.WarningLevel) continue;

                double y = (this.H0 - this.Stages[j]) * m1;

                int nearStage = j + 1;
                if (nearStage == this.Stages.Length) nearStage -= 2;
                // pixels between j stage and next one (or previous if we are in the end)
                double stepY = Math.Abs(Stages[j] - Stages[nearStage]) * m1;

                SolidColorBrush fillBrush = this.getColoredBrushByValue(value);

                // Create the rectangle
                Rectangle rec = new Rectangle()
                {
                    Margin = new Thickness(0, y, 0, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = ActualWidth,
                    Height = stepY * 1,
                    Fill = fillBrush,
                    Stroke = Brushes.Plum,
                    StrokeThickness = 0,
                };
                canvas.Children.Add(rec);
                //Canvas.SetLeft(rec, 0);
                //Canvas.SetTop(rec, almN * stepY);
            }

            //if (ActualHeight > 0)
            //{
            //    double h = ActualHeight;
            //}

            /*
            for (int i = 1; i < Stages.Length; i++)
            {
                double y = (this.H0 - Stages[i]) * m1;

                Line line = new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = ActualWidth - 1,
                    Y2 = y,
                    StrokeThickness = 1,
                    Stroke = System.Windows.Media.Brushes.Gray
                };
                canvas.Children.Add(line);
            }
            */

            /*
            int[] almStages = this.AlarmStages;

            // random in demo mode
            if (!alarmStagesSet && (true || App.DemoMode))
            {
                if (App.DemoMode)
                {
                    Random r = new Random();
                    almStages = new int[3];
                    for (int i = 0; i < 3; i++)
                    {
                        almStages[i] = StageHigh - r.Next(StagesCount);
                        //stages[i] = i;
                    }
                }
            }


            for (int i = 0; i < almStages.Length; i++) {
                int j = almStages[i] - HVInquiry.StageOffset;
                if (j < 0) j = 0;
                if (j > this.Stages.Length - 1) j = this.Stages.Length - 1;
                double y = (this.H0 - this.Stages[j]) * m1;

                int nearStage = j + 1;
                if (nearStage == this.Stages.Length) nearStage -= 2;
                // pixels between j stage and next one (or previous if we are in the end)
                double stepY = Math.Abs(Stages[j] - Stages[nearStage]) * m1;

                //int almN = StageHigh - almStages[i];

                // Create a linear gradient brush with five stops 
                LinearGradientBrush threeColorLGB = new LinearGradientBrush();
                threeColorLGB.StartPoint = new Point(0.5, 0);
                threeColorLGB.EndPoint = new Point(0.5, 1);

                // Create and add Gradient stops
                GradientStop topGS = new GradientStop();
                topGS.Color = Colors.Yellow;
                topGS.Offset = 0.0;
                threeColorLGB.GradientStops.Add(topGS);

                GradientStop centerS = new GradientStop();
                centerS.Color = Colors.Red;
                centerS.Offset = 0.5;
                threeColorLGB.GradientStops.Add(centerS);

                GradientStop bottomGS = new GradientStop();
                bottomGS.Color = Colors.Yellow;
                bottomGS.Offset = 1.00;
                threeColorLGB.GradientStops.Add(bottomGS);

                // Create the rectangle
                Rectangle rec = new Rectangle()
                {
                    Margin = new Thickness(0, y, 0, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = ActualWidth,
                    Height = stepY * 2,
                    Fill = threeColorLGB,
                    Stroke = Brushes.Plum,
                    StrokeThickness = 0,                    
                };
                canvas.Children.Add(rec);
                //Canvas.SetLeft(rec, 0);
                //Canvas.SetTop(rec, almN * stepY);
            }
            */

        }

        private SolidColorBrush getColoredBrushByValue(int value)
        {
            if (value == -1)
            {
                // data is missing block
                return Brushes.Gray;
            }

            int r1 = Colors.Yellow.R;
            int g1 = Colors.Yellow.G;
            int b1 = Colors.Yellow.B;
            int r2 = Colors.Red.R;
            int g2 = Colors.Red.G;
            int b2 = Colors.Red.B;

            // define color linear from Yellow to Red
            double k = (double)(value - this.WarningLevel) / (this.AlarmLevel - this.WarningLevel);
            if (k < 0) k = 0;
            if (k > 1.0) k = 1.0;
            int r = (int)(k * (r2 - r1) + r1);
            int g = (int)(k * (g2 - g1) + g1);
            int b = (int)(k * (b2 - b1) + b1);
            return new SolidColorBrush(Color.FromRgb((byte)r, (byte)g, (byte)b));
        }


        public bool Enabled
        {
            get { return true /* (lbValue.Background == null) */; }
            set { 
                //lbValue.Background = (value)? null : Brushes.LightGray; 
            }
        }

        private List<Line> stageLines = new List<Line>();

        //private int _Stages = 50;
        public int StagesCount
        {
            get { return Stages.Length - 1;  }
            //get { return (StageHigh - StageLow + 1); }
            /*
            set
            {
                if (_Stages == value) return;
                _Stages = value;

                CreateStages();
            }
            */
        }

        public double[] Stages
        {
            get; set;
        }
        public double H0 { get; set; }
        public double HL { get; set; }

        public int StageHigh { get; set; }
        public int StageLow { get; set; }

        public int WarningLevel { get; set; }
        public int AlarmLevel { get; set; }


        private bool alarmStagesSet = false;
        private int[] _AlarmStages = new int[0];
        /// <summary>
        /// OBSOLETE
        /// </summary>
        public int[] AlarmStages
        {
            get { return _AlarmStages; }
            set
            {
                if (_AlarmStages == value) return;
                _AlarmStages = value;
                alarmStagesSet = true;

                CreateStages();
            }
        }

        private int[] _StagesLoads = new int[0];
        public int[] StagesLoads
        {
            get { return _StagesLoads; }
            set
            {
                if (_StagesLoads == value) return;
                _StagesLoads = value;
                alarmStagesSet = true;

                // DEBUG: measure speed
                CreateStages();
                // it will call OnRendered
                // this.InvalidateVisual();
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

        public void Draw()
        {
            DrawingContext drawingContext = drawingVisual.RenderOpen();

            int line_thickness = 1;
            Pen pen = new Pen(Brushes.Gray, line_thickness);
            //DashStyle dash_style1 = new DashStyle(new double[] { 5, 5 }, 0);
            pen.DashStyle = DashStyles.Dash;

            /*
            double stepY = ActualHeight / StagesCount;
            for (double y = 0; y < ActualHeight; y += stepY)
            {
                drawingContext.DrawLine(pen, new Point(0, y), new Point(ActualWidth, y));
            }
            */

            double m1 = ActualHeight / (this.H0 - this.HL);

            for (int i = 1; i < Stages.Length; i++) 
            {
                double y = (this.H0 - Stages[i]) * m1;
                drawingContext.DrawLine(pen, new Point(0, y), new Point(ActualWidth, y));
            }

            drawingContext.Close();
        }


        private void DrawStageLines(DrawingContext drawingContext)
        {
            if (Stages == null) return;

            Pen pen = new Pen(System.Windows.Media.Brushes.Gray, 1);
            Brush brush = new SolidColorBrush(Color.FromRgb(0x06, 0xB0, 0x25));
            double m1 = ActualHeight / (this.H0 - this.HL);

            int width = Math.Max((int)ActualWidth, 10);

            drawingContext.DrawRectangle(brush, null, new Rect(0, 0, width, ActualHeight));
            for (int i = 1; i < Stages.Length; i++)
            {
                double y = (this.H0 - Stages[i]) * m1;
                if (y < 0) return;
                // stage horizontal line
                drawingContext.DrawLine(pen, new Point(0, y), new Point(width - 1, y));
            }
        }

        // Gray stages if no data
        private void DrawNoDataRects(DrawingContext drawingContext)
        {
            double m1 = ActualHeight / (this.H0 - this.HL);
            int width = Math.Max((int)ActualWidth, 10);

            for (int i = 1; i < Stages.Length; i++)
            {
                double y = (this.H0 - Stages[i]) * m1;
                if (y < 0) return;
                int nearStage = i + 1;
                if (nearStage == this.Stages.Length) nearStage -= 2;
                double stepY = Math.Abs(Stages[i] - Stages[nearStage]) * m1;

                if (i < _StagesLoads.Length && _StagesLoads[i] == -1)
                {
                    drawingContext.DrawRectangle(Brushes.Gray, null, new Rect(0, y, width, stepY));

                }
            }
        }

        private RenderTargetBitmap backgroundBitmap;
        private RenderTargetBitmap targetBitmap;
        private int savedBitmapWidth = 0;

        public void AssignBackgroundImage()
        {
            int width = Math.Max((int)ActualWidth, 10);
            savedBitmapWidth = width;
            this.backgroundBitmap = new RenderTargetBitmap(width, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);

            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawRectangle(Brushes.Magenta, null, new Rect(0, 0, width, 200));

                this.DrawStageLines(dc);

            }
            backgroundBitmap.Render(dv);
            image.Source = backgroundBitmap;
        }

        public void DrawTargetBitmap()
        {
            if (this.backgroundBitmap == null) return;

            int width = Math.Max((int)ActualWidth, 10);
            this.targetBitmap = new RenderTargetBitmap(width, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);

            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawImage(backgroundBitmap, new Rect(0, 0, backgroundBitmap.Width, backgroundBitmap.Height));
                this.DrawNoDataRects(dc);
            }
            targetBitmap.Render(dv);
            image.Source = targetBitmap;
        }

        private TimeSpan LastRenderTime;

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            TimeElapsed RenderElapsed = new TimeElapsed();

            if (drawingContext != null)
            {

                // DrawStageLines(drawingContext);
            }


            CreateStages();

            LastRenderTime = RenderElapsed.ElapsedWoRestart();

        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);

            ShowZoomedTooltip(e);
        }

        private void ShowZoomedTooltip(MouseEventArgs e)
        {
            this.HideZoomedTooltip(e);

            Point p = e.GetPosition(this);

            double m1 = ActualHeight / (this.H0 - this.HL);
            double h = this.H0 - p.Y / m1;
            int stageNum = HVInquiry.GetStageNum(h);
            int stageIndex = stageNum - HVInquiry.StageOffset;
            //double y = (this.H0 - this.Stages[j]) * m1;

            for (int i = stageIndex - 2; i <= stageIndex + 2; i++)
            {
                Brush background = Brushes.AliceBlue;
                if (i >= 0 && i < this.StagesLoads.Length)
                {
                    if (this.StagesLoads[i] > WarningLevel) background = Brushes.Yellow;
                    else if (this.StagesLoads[i] > AlarmLevel) background = Brushes.Red;

                    if (this.StagesLoads[i] > WarningLevel || this.StagesLoads[i] == -1)
                    {
                        background = this.getColoredBrushByValue(this.StagesLoads[i]);
                    }
                }

                int height = 20;
                TextBlock tb = new TextBlock()
                {
                    Margin = new Thickness(p.X - 100, p.Y - (i - stageIndex) * height, 0, 0),
                    Background = background,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Width = Math.Max(ActualWidth, 26),
                    Height = height,

                    Text = (i + HVInquiry.StageOffset).ToString(),

                };

                zoom.Children.Add(tb);
            }
        }

        private void HideZoomedTooltip(MouseEventArgs e)
        {
            zoom.Children.Clear();
        }


        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                this.ShowZoomedTooltip(e);
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);

            this.HideZoomedTooltip(e);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);

            this.HideZoomedTooltip(e);

        }
    }

    public class VisualHost : UIElement
    {
        public Visual Visual { get; set; }

        protected override int VisualChildrenCount
        {
            get { return Visual != null ? 1 : 0; }
        }

        protected override Visual GetVisualChild(int index)
        {
            return Visual;
        }
    }
}
