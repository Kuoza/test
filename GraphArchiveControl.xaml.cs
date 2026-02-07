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
using System.Diagnostics;

namespace Karst
{
    /// <summary>
    /// Interaction logic for GraphArchiveControl.xaml
    /// </summary>
    public partial class GraphArchiveControl : UserControl
    {
        public event EventHandler ArchiveButtonPressed;

        public event EventHandler SaveWindowPressed;
        public event EventHandler SaveDbPressed;
        public event EventHandler SaveDayPressed;
        public event EventHandler SaveAllPressed;
        public event EventHandler SaveLogsPressed;

        public GraphArchiveControl()
        {
            InitializeComponent();

            SelectedDate = DateTime.Now;
        }

        private void ArchiveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ArchiveButtonPressed != null)
                ArchiveButtonPressed(this, e);
        }

        /// <summary>
        /// Выбранная дата
        /// </summary>
        public DateTime SelectedDate
        {
                get
                {
                    try
                    {

                    int Hour = Int32.Parse(tbHour.Text);
                    int Minute = Int32.Parse(tbMinute.Text);
                    if (!calendar.SelectedDate.HasValue) calendar.Focus();
                    DateTime dt = calendar.SelectedDate.Value;
                    dt = dt.AddHours(Hour);
                    dt = dt.AddMinutes(Minute);
                    return dt;
                    }
                    catch
                    { return calendar.SelectedDate.Value; }   //v1.0.0.13



                }
                set
                {
                    calendar.SelectedDate = value.Date;
                    tbHour.Text = value.Hour.ToString();
                    tbMinute.Text = value.Minute.ToString();
                }
        }

        /// <summary>
        /// Временной период просмотра архивных графиков
        /// </summary>
        public TimeSpan ArchivePagePeriod = new TimeSpan(0, 0, 3, 0, 0);    // 3 minutes


        private void btnArchPage_Click(object sender, RoutedEventArgs e)
        {
            DateTime dt = SelectedDate;

            // убавляем или прибавляем период времени
            if (sender == btnPagePrev) dt = dt.Add(-ArchivePagePeriod);
            else if (sender == btnPageNext) dt = dt.Add(ArchivePagePeriod);
            SelectedDate = dt;

            // возбудить событие обновления данных
            ArchiveButton_Click(this, e);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ContextMenu menu = SaveButton.ContextMenu;
            menu.PlacementTarget = SaveButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Left;
            menu.HorizontalOffset = SaveButton.Width + 40;
            menu.VerticalOffset = SaveButton.Height;
            menu.IsOpen = true;
        }

        private void SaveWindow_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (SaveWindowPressed != null) SaveWindowPressed(this, e);
        }

        private void SaveDay_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (SaveDayPressed != null) SaveDayPressed(this, e);
        }

        private void SaveAll_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (SaveAllPressed != null) SaveAllPressed(this, e);
        }

        private void SaveDb_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (SaveDbPressed != null) SaveDbPressed(this, e);
        }

        private void SaveLogs_MenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (SaveLogsPressed != null) SaveLogsPressed(this, e);
        }
        private void Statistic_MenuItem_Click(object sender, RoutedEventArgs e)     //v1.0.0.32
        {
            try
            {
                Process.Start("Karst_stat.exe");
            }
            catch { return; }
        }


        // ------------- TextBox events
        private void tb_GotFocus(object sender, RoutedEventArgs e)
        {
            //TabTip.ShowNumericKeyboard();
            TabTip.ShowKeyboard();
        }

        private void tb_LostFocus(object sender, RoutedEventArgs e)
        {
            TabTip.HideKeyboard();
        }

        private void tb_GotTouchCapture(object sender, TouchEventArgs e)
        {
            TextBox tb = (sender as TextBox);
            tb.Tag = true;
            tb.SelectAll();
        }

        private void tb_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                // обновить данные
                ArchiveButton_Click(this, e);
        }

        private void tb_SelectionChanged(object sender, RoutedEventArgs e)
        {
            TextBox tb = (sender as TextBox);
            bool allSelected = (tb.SelectionLength == tb.Text.Length);
            if (allSelected) tb.Tag = false;

            if ((tb.Tag != null) && (bool)tb.Tag && !allSelected)
            {
                tb.SelectAll();
            }
        }

        private void MenuItem_Click(object sender, RoutedEventArgs e)
        {
            ContextMenu menu = SaveButton.ContextMenu;
            menu.IsOpen = false;
        }

    }
}
