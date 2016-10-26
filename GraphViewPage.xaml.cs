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
    public partial class GraphView : Page
    {
        /// <summary>
        /// Wpf toolbar-окно, выводимое поверх окна с графиками для управления их просмотром
        /// </summary>
        //private GraphToolbarWindow Toolbar2;

        /// <summary>
        /// wpf toolbar-элемент на форме, отображающей графики
        /// </summary>
        private GraphToolbarControl Toolbar;

        /// <summary>
        /// Выполнять периодическое обновление данных
        /// </summary>
        public bool PeriodicUpdate = true;

        /// <summary>
        /// Сколько времени ждать данные, чтобы пока не перерисовывать графики. Свыше этого времени (2 сек) графики будут перерисованы нулями
        /// </summary>
        private TimeSpan GraphDataWaitTime = new TimeSpan(0, 0, 2);

        /// <summary>
        /// Последний индекс, на который пришлась перерисовка графиков реального времени
        /// </summary>
        private long LastGraphIndex = 0;

        /// <summary>
        /// Флаг, показывающий, что после работы с архивами при переходе в риалтайм нужен сброс масштаба
        /// </summary>
        private bool ShouldResetZoom = false;


        public GraphView()
        {
            InitializeComponent();

        }

        private void Page_Initialized(object sender, EventArgs e)
        {
            Toolbar = GraphForm.Toolbar;
            Toolbar.StopButtonPressed += Toolbar_StopButtonPressed;
            //Toolbar.ArchiveButtonPressed += Toolbar_ArchiveButtonPressed;
            Toolbar.ZoomResetPressed += Toolbar_ZoomResetPressed;
            Toolbar.ZoomInPressed += Toolbar_ZoomInPressed;
            Toolbar.ZoomOutPressed += Toolbar_ZoomOutPressed;

            GraphForm.ArchiveToolbar.ArchiveButtonPressed += Toolbar_ArchiveButtonPressed;
            GraphForm.ArchiveToolbar.SaveWindowPressed += ArchiveToolbar_SaveWindowPressed;
            GraphForm.ArchiveToolbar.SaveDbPressed += ArchiveToolbar_SaveDbPressed;
            GraphForm.ArchiveToolbar.SaveDayPressed += ArchiveToolbar_SaveDayPressed;
            GraphForm.ArchiveToolbar.SaveAllPressed += ArchiveToolbar_SaveAllPressed;
            GraphForm.ArchiveToolbar.SaveLogsPressed += ArchiveToolbar_SaveLogsPressed;

            GraphForm.MostRightIndex = true;
        }

        /// <summary>
        /// Обновляет графическое окно текущими данными
        /// </summary>
        public void RealtimeUpdate()
        {
            // для графиков определяем другой эффективный индекс, не учитывающий данные с задержкой
            long iGraph = App.HVInquiry.Index;
            if (App.AccelInquiryL.GetDataLagTime() < GraphDataWaitTime) iGraph = Math.Min(iGraph, App.AccelInquiryL.Index);
            if (App.AccelInquiryR.GetDataLagTime() < GraphDataWaitTime) iGraph = Math.Min(iGraph, App.AccelInquiryR.Index);

            // перерисовка при смене графического эффективного индекса (исключает данные с задержкой)
            if ((this.PeriodicUpdate) && (iGraph > LastGraphIndex))
            {
                // заполнить графические массивы
                InquiredSignals Data = GraphForm.Data;
                App.CombSigs.FillArrays(iGraph - Data.Length, Data.Length, Data);

                TimeElapsed te = new TimeElapsed();

                // и перерисовать графики
                GraphForm.StartTime = App.CombSigs.GetIndexTime(iGraph - Data.Length);
                GraphForm.RepaintGraphs();
                //RightSkip.Z = te.Elapsed().TotalMilliseconds;

                LastGraphIndex = iGraph;
            }

        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            //if ((bool)e.NewValue == true)
            //{
            //    if (Toolbar2 == null)
            //    {
            //        // инициализация окна Toolbar
            //        Toolbar2 = new GraphToolbarWindow();
            //        Toolbar2.Owner = Window.GetWindow(this);
            //        Toolbar2.StopButtonPressed += Toolbar_StopButtonPressed;
            //        Toolbar2.ArchiveButtonPressed += Toolbar_ArchiveButtonPressed;
            //    }
            //    Toolbar2.Show();
            //}
            //else if (Toolbar2 != null)
            //    Toolbar2.Hide();
        }

        void Toolbar_StopButtonPressed(object sender, EventArgs e)
        {
            // задание флага периодического обновления
            this.PeriodicUpdate = !Toolbar.IsStopPushed;

            // в реальном времени запрет сдвига графиков
            GraphForm.MostRightIndex = this.PeriodicUpdate;

            if (PeriodicUpdate)
            {
                // в режиме реального времени 
                if (ShouldResetZoom) GraphForm.ResetZoom();
                // - визир вправо
                GraphForm.VizierToRight();
            }
            else
                // при остановке - обновлять текущее время в тулбаре архивов
                GraphForm.ArchiveToolbar.SelectedDate = DateTime.Now;

            ShouldResetZoom = false;
        }

        void Toolbar_ZoomResetPressed(object sender, EventArgs e)
        {
            GraphForm.ResetZoom();
        }

        void Toolbar_ZoomInPressed(object sender, EventArgs e)
        {
            GraphForm.ZoomInX();
        }
        void Toolbar_ZoomOutPressed(object sender, EventArgs e)
        {
            GraphForm.ZoomOutX();
        }


        void Toolbar_ArchiveButtonPressed(object sender, EventArgs e)
        {
            // остановить обновление
            DateTime dt = GraphForm.ArchiveToolbar.SelectedDate;
            Toolbar.IsStopPushed = true;
            GraphForm.ArchiveToolbar.SelectedDate = dt;

            ShouldResetZoom = true;

            // чтение из Архива
            App.Archive.Read(dt, GraphForm.Data);
            GraphForm.StartTime = dt;

            // сброс масштаба, перерисовка один раз
            GraphForm.graphExplorer.CanPaint = false;
            GraphForm.ResetZoom();
            GraphForm.graphExplorer.CanPaint = true;
            // полная перерисовка
            GraphForm.RepaintGraphs();
        }


        void ArchiveToolbar_SaveWindowPressed(object sender, EventArgs e)
        {            
            // сохраяем vtn-файл в папке с данными
            string FileName = DateTime.Now.ToString().Replace(':', '_').Replace('\\', '_').Replace('/', '_');
            FileName = App.Archive.DataPath + @"\" + FileName + ".vtn";
            bool saved = GraphForm.SaveInFile(FileName);
            if (saved)
            {
                // копируем на флэш
                App.SaveManager.CopyWindow(FileName);
                // удаление произведет менеждер, т.к. файл еще не скопирован
            }
        }

        void ArchiveToolbar_SaveDayPressed(object sender, EventArgs e)
        {
            App.SaveManager.CopyDayFile(GraphForm.ArchiveToolbar.SelectedDate);
        }

        void ArchiveToolbar_SaveAllPressed(object sender, EventArgs e)
        {
            App.SaveManager.CopyAllDays();
        }

        void ArchiveToolbar_SaveDbPressed(object sender, EventArgs e)
        {
            App.SaveManager.CopyDatabase();
        }

        private void ArchiveToolbar_SaveLogsPressed(object sender, EventArgs e)
        {
            App.SaveManager.CopyLogFile(GraphForm.ArchiveToolbar.SelectedDate);
        }

    }
}
