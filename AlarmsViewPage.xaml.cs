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
using System.Data.Entity;
using System.Collections.ObjectModel;

namespace Karst
{
    /// <summary>
    /// Interaction logic for Page1.xaml
    /// </summary>
    public partial class AlarmsViewPage : Page
    {
        private bool AutoUpdate = true;

        private Properties.Settings Settings;

        public TimeSpan RefreshingTime { get; set; }

        public AlarmsViewPage()
        {
            InitializeComponent();

            // из настроек подгружаем названия скипов
            Settings = Properties.Settings.Default;
            cbLeft.Content = Settings.SkipNameL;
            cbRight.Content = Settings.SkipNameR;

            // Update on adding new Alarm by Archive
            App.Archive.NewAlarmAdded += Db_NewDataAdded;

            // auto update by timer in Read Only mode
            if (App.ReadOnlyMode)
            {
                System.Windows.Threading.DispatcherTimer periodicRefresh = new System.Windows.Threading.DispatcherTimer();
                periodicRefresh.Tick += Db_NewDataAdded;
                periodicRefresh.Interval = new TimeSpan(0, 0, App.Settings.ReadOnlyUpdateDataPeriodSeconds);   // check every _X_ seconds
                periodicRefresh.Start();
            }
        }

        void Db_NewDataAdded(object sender, EventArgs e)
        {
            if ((this.IsVisible) && AutoUpdate && (!this.Dispatcher.HasShutdownStarted))
            {
                this.Dispatcher.InvokeAsync(RefreshData);
            }
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (this.IsVisible)
            {
                // по умолчанию сегодняшняя дата
                datePicker.SelectedDate = DateTime.Now.Date;

                RefreshData();
            }
        }

        /// <summary>
        /// Обновление данных в таблице
        /// </summary>
        private void RefreshData()
        {
            if (!this.IsVisible) return;
            //return;

            TimeElapsed te = new TimeElapsed();

            using (DB.KarstContext db = new DB.KarstContext())
            {
                DateTime ToDate = datePicker.SelectedDate.Value.AddDays(1);

                var msgs = from m in db.AlarmMessages
                           where m.Time <= ToDate
                           select m;
                           /*
                           new DB.AlarmMessage()
                           {
                               Hsk = m.Hsk,
                               Vsk = m.Vsk,
                               X = m.X,
                               Y = m.Y,
                               Z = m.Z,
                               Xalm = m.Xalm,
                               Yalm = m.Yalm,
                               Zalm = m.Zalm,
                               Time = m.Time,
                               //SkipName = (m.SkipName == "L") ? Settings.SkipNameL : Settings.SkipNameR,
                               SkipName = m.SkipName,
                           };
                            * */

                // фильтр по скипу Л / П
                bool left = (cbLeft.IsChecked == true);
                bool right = (cbRight.IsChecked == true);
                if (left && !right)
                    msgs = msgs.Where(m => m.SkipName == "L");
                if (!left && right)
                    msgs = msgs.Where(m => m.SkipName == "R");

                // сортировка по времени
                msgs = msgs.OrderByDescending(m => m.Time);

                // взять TOP N шт.
                msgs = msgs.Take(300);
                msgs.Load();

                // поиск ближних алармов (биений в одной точке за короткий промежуток времени)
                double H_range = 7.0;                           // +- 7 м
                TimeSpan Time_range = new TimeSpan(3, 0, 0);    // +- 3 час
                ObservableCollection<DB.AlarmMessage> rows = db.AlarmMessages.Local;
                for (int i = 0; i < rows.Count; i++)
                {
                    double h0 = rows[i].Hsk;
                    //if ((h0 < -335) || (h0 > -325)) continue;
                    DateTime dt0 = rows[i].Time;
 
                    // поиск по ниже идущим строкам в пределах Time_range
                    for (int j = i + 1; 
                        (j < rows.Count) && ((dt0 - rows[j].Time) < Time_range); 
                        j++)
                    {
                        // при совпадении положения с точностью H_range - отмечаем обе строки
                        if (Math.Abs(rows[j].Hsk - h0) < H_range &&
                            (rows[j].MsgType == "" || rows[j].MsgType == "E"))
                        {
                            rows[i].NearAlarms++;
                            rows[j].NearAlarms++;
                        }
                    }
                }

                dataGrid.ItemsSource = rows;
            }
            RefreshingTime = te.Elapsed();
            
            //btnUpdate.Content = (int)RefreshingTime.TotalMilliseconds;
            //btnUpdate.Content = (int)App.Archive.AddToDbTime.TotalMilliseconds;
        }

        private void SkipFilterChanged(object sender, RoutedEventArgs e)
        {
            CheckBox clicked = (sender as CheckBox);
            CheckBox other = (clicked == cbLeft) ? cbRight : cbLeft;

            // если сняли последнюю галочку, помечаем противоположную
            if ((clicked.IsChecked == false) && (other.IsChecked == false))
                other.IsChecked = true;

            RefreshData();
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            Mouse.OverrideCursor = Cursors.Wait;
            RefreshData();
            Mouse.OverrideCursor = null;
        }

        private void AutoUpdateChanged(object sender, RoutedEventArgs e)
        {
            AutoUpdate = (cbAutoUpdate.IsChecked == true);
        }

        private void HskUpperChanged(object sender, RoutedEventArgs e)
        {
            App.HUpDisplay = (cbHskUpper.IsChecked == true);
            RefreshData();
        }
    }
}
