using Rpu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Karst
{
    public partial class UpdatableGraphView : Rpu.AnalogViewForm
    {
        /// <summary>
        /// Массивы данных
        /// </summary>
        public InquiredSignals Data;
        
        /// <summary>
        /// Временной период просмотра графиков по умолчанию, 3 мин.
        /// </summary>
        private int Length = 100 * 60 * 3;

        /// <summary>
        /// Флаг, запрещающий перемещение графиков влево
        /// </summary>
        public bool MostRightIndex = false;

        public static Rpu.Chart[] SigsDescr;
        public static Color[] AccelColors;

        public GraphToolbarControl Toolbar { get { return ToolbarChild; } }
        public GraphArchiveControl ArchiveToolbar { get { return ArchiveControl; } }

        public UpdatableGraphView() : base(true)
        {
            this.chartSelectorBox = new WpfChartSelectorBox();
            base.InitializeForm();
            this.chartSelectorBox.ValueBoxWidth = 80;
            this.chartSelectorBox.AutoScroll = true;
            this.chartSelectorBox.Height -= 30;
            InitializeComponent();

            TopLevel = false;
            ControlBox = false;
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;

            graphExplorer.ChartSelectorContainer = chartSelectorBox;
            
            // сдвиг graphExplorer вниз, чтобы разместить archive toolbar
            int lower = archiveToolHost.Height - 1;
            graphExplorer.Top += lower;
            graphExplorer.Height -= lower;

            InitDataAddCharts();

            IndexRateTime = new TimeSpan(App.CombSigs.Resolution * 10000);   // соответствует частоте АЦПирования
            graphExplorer.DistanceToString = new Rpu.GraphExplorer.DistanceToStringDelegate(ToAbsoluteTimeLabel);
            graphExplorer.CanPaint = false;
            graphExplorer.LowerBound = 0;
            graphExplorer.UpperBound = Length - 1;
            graphExplorer.CanPaint = true;
            graphExplorer.Viewable = Length;
            graphExplorer.VizierIndex = Length - 1;
            //graphExplorer_VizierIndexChanged(this, EventArgs.Empty);
            graphExplorer.CurRightChanged += graphExplorer_CurRightChanged;
            graphExplorer.VizierIndexChanged += graphExplorer_VizierIndexChanged2;
            graphExplorer.Repaint();

            ToolbarHost.BringToFront();
            archiveToolHost.BringToFront();
            //this.splitContainer2.Panel1.Controls.Add(this.ToolbarHost);            
            
        }

        protected void InitDataAddCharts()
        {
            Data = new InquiredSignals(Length);

            Properties.Settings Settings = Properties.Settings.Default;
            string l = Settings.SkipNameL.Substring(0, 1);
            string r = Settings.SkipNameR.Substring(0, 1);

            Color[] Colors = new Color[] { 
                /*Color.Red, Color.Orange, Color.Green, Color.SlateBlue, Color.Brown, Color.Fuchsia, */
                //AccelColors[0], AccelColors[1], AccelColors[2], AccelColors[3], AccelColors[4], AccelColors[5],
                Color.FromArgb(Int32.Parse("FF5B9BD5", NumberStyles.AllowHexSpecifier)),
                Color.FromArgb(Int32.Parse("FFD26012", NumberStyles.AllowHexSpecifier)),
                Color.FromArgb(Int32.Parse("FF636363", NumberStyles.AllowHexSpecifier)),
                Color.FromArgb(Int32.Parse("FFFFC000", NumberStyles.AllowHexSpecifier)),
                Color.FromArgb(Int32.Parse("FF264478", NumberStyles.AllowHexSpecifier)),
                Color.FromArgb(Int32.Parse("FF70AD47", NumberStyles.AllowHexSpecifier)),
                Color.DarkCyan,
                Color.Salmon, 
                Color.DarkMagenta,
                Color.Goldenrod,  Color.Purple,
                Color.SeaGreen, Color.OliveDrab, Color.YellowGreen, Color.SpringGreen, Color.DarkBlue, Color.Blue,  Color.SkyBlue, Color.DarkGray,  
                Color.FromArgb(Int32.Parse("ffed047b", System.Globalization.NumberStyles.AllowHexSpecifier)), Color.Gray,
                };
            string[] Names = new string[] {
                "Лоб. " + l, "Бок. " + l, "Верт. " + l, 
                "Лоб. " + r, "Бок. " + r, "Верт. " + r, 
                "Пол. " + l, "Скор.", "Пол. " + r,
                "Лоб'. " + l, "Бок'. " + l, "Верт'. " + l,
                "Лоб'. " + r, "Бок'. " + r, "Верт'. " + r,
            };

            for (int i = 0; i < Data.SigsCount; i++)
            {
                if ((i == 6) || (i == 8))
                {                    
                    // положение                                                                                    // *1000 + 10%
                    int j = graphExplorer.AddChart(Data[i], Colors[i], Color.White, Names[i], (int)Math.Abs(Settings.HL * 1100), 0.001F);
                    graphExplorer.GetChartAt(j).FormatPattern = "00.00";
                }
                else if (i == 7)
                {
                    // скорость
                    int j = graphExplorer.AddChart(Data[i], Colors[i], Color.White, Names[i], 1500, 0.01F);
                    graphExplorer.GetChartAt(j).FormatPattern = "00.00";
                }
                else
                {
                    int k = graphExplorer.AddChart(Data[i], Colors[i], Color.White, Names[i], 2200, 1F);
                    graphExplorer.GetChartAt(k).FormatPattern = "0000";
                }
            }
            
            // создать статическую копию объектов Charts
            Chart[] charts = GetCharts();
            SigsDescr = new Chart[charts.Length];
            for (int i = 0; i < charts.Length; i++) SigsDescr[i] = charts[i].Clone() as Chart;
        }

        /// <summary>
        /// Перерисовка графиков
        /// </summary>
        public void RepaintGraphs()
        {
            // обработка случая для DEBUG
            // at System.Drawing.Bitmap..ctor(Int32 width, Int32 height)
            // at Rpu.GraphExplorer.Repaint()
            try
            {
                graphExplorer.Repaint();
            }
            catch (SystemException e)
            {
                int width = graphExplorer.Width;
                int height = graphExplorer.Height;
                string msg = App.Logger.LogError("UpdateGraphView.RepaintGraphs: ОШИБКА graphExplorer.Repaint()! " + width + " x " + height, e);
                throw e;        // передаем ошибку следующему обработчику
            }
            this.UpdateLabels();
        }

        /// <summary>
        /// Переопределяем метод для отображения крайних меток просмтрового окна в своем формате
        /// (без долей секунды для симпатичного отображения)
        /// </summary>
        public override void UpdateLabels()
        {
            base.graphExplorer_VizierIndexChanged(this, EventArgs.Empty);

            string format = "HH:mm:ss";
            LeftBorder.Text = base.ToAbsoluteTimeLabel(graphExplorer.CurLeft, format);
            RightBorder.Text = base.ToAbsoluteTimeLabel(graphExplorer.CurRight, format);
            LeftBorder.Refresh();
            RightBorder.Refresh();
        }

        /// <summary>
        /// Сбрасывает масштабирование (показывает весь массив данных)
        /// </summary>
        public void ResetZoom()
        {
            ScaleIndex = ScalesX.Length - 1;
            graphExplorer.Viewable = Length;
        }

        /// <summary>
        /// Устанавливает визир в крайнюю правую точку
        /// </summary>
        public void VizierToRight()
        {
            graphExplorer.VizierIndex = Length - 1;
        }

        void graphExplorer_CurRightChanged(object sender, EventArgs e)
        {
            // при попытке отображения не самых "правых" данных, перемещаемся максимально вправо
            if (MostRightIndex && (graphExplorer.CurRight < Length - 1))
                graphExplorer.CurRight = Length - 1;
        }


        private void graphExplorer_VizierIndexChanged2(object sender, EventArgs e)
        {
            // при попытке установки визира не самых в самый правый край, перемещаем его максимально вправо
            if (MostRightIndex && (graphExplorer.VizierIndex < Length - 1))
                graphExplorer.VizierIndex = Length - 1;
        }

    }
}
