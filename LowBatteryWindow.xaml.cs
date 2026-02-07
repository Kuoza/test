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
using System.Windows.Shapes;

namespace Karst
{
    /// <summary>
    /// Interaction logic for LowBatteryWindow.xaml
    /// </summary>
    public partial class LowBatteryWindow : Window
    {
        public LowBatteryWindow()
        {
            InitializeComponent();

            Properties.Settings Settings = Karst.Properties.Settings.Default;
            this.MaxVolts = Settings.MaxVolts;
            this.MinVolts = Settings.MinVolts;
            this.LowThreshold = Settings.LowVoltsThreshold;
        }

        private double LeftBattery;
        private double RightBattery;

        /// <summary>
        /// Время закрытого окна по кнопке "Отложить" (раньше этого времени не откроется)
        /// </summary>
        private DateTime dtClosed;

        /// <summary>
        /// Напряжение, соответствующее 100%
        /// </summary>
        private double MaxVolts = 13.0;
        /// <summary>
        /// Напряжение ~ 0%
        /// </summary>
        private double MinVolts = 11.5;
        /// <summary>
        /// Пороговое напряжение аккумулятора, ниже которого отображается окно
        /// </summary>
        private double LowThreshold = 11.7;
        /// <summary>
        /// Переводит напряжение в проценты заряда батареи
        /// </summary>
        /// <param name="Volts"></param>
        /// <returns></returns>
        public double BatteryPercent(double Volts)
        {
            double percent = (Volts - MinVolts) / (MaxVolts - MinVolts) * 100;
            //v1.0.0.41 if (percent < 0) percent = 0;
            //v1.0.0.41 if (percent > 100) percent = 100;
            if (Volts == 0) percent = -2;       //нет данных addLength == 0
             if (percent < -2) percent = -2;  //v1.0.0.43
             if (percent > 155) percent = 155;  //v1.0.0.43
            return percent;
        }

        /// <summary>
        /// Передача окну напряжения аккумуляторов. Окно само отображается или скрывается
        /// </summary>
        /// <param name="VoltsLeft"></param>
        /// <param name="VoltsRight"></param>
        public void UpdateVolts(double VoltsLeft, double VoltsRight)
        {
            // если окно было закрыто по кнопке, временно не показываем его
            if (DateTime.Now < dtClosed) return;

            // проверяем, изменились ли значения
            if ((LeftBattery == VoltsLeft) && (RightBattery == VoltsRight)) return;
            LeftBattery = VoltsLeft;
            RightBattery = VoltsRight;

            // смотрим, нужно ли показывать окно
            bool NeedShow = ((LeftBattery > 0) && (LeftBattery < LowThreshold)) ||
                            ((RightBattery > 0) && (RightBattery < LowThreshold));
            if (NeedShow)
            {
                // Обновление показателей в процентах
                double leftPercent = BatteryPercent(LeftBattery);
                double rightPercent = BatteryPercent(RightBattery);

                // do not show 0% только когда нет связи- change it to --
                lbLeft.Content  = ( leftPercent >= 0) ?  leftPercent.ToString("F0") + "%" : "--";
                lbRight.Content = (rightPercent >= 0) ? rightPercent.ToString("F0") + "%" : "--";

                if (!this.IsVisible) this.Show();
            }
            else
            {
                // Не нужно показывать
                if (this.IsVisible) this.Hide();
            }
        }

        private void Window_Activated(object sender, EventArgs e)
        {
            this.Left = this.Owner.Left + (this.Owner.Width - this.Width) / 2;
            this.Top = this.Owner.Top + (this.Owner.Height - this.Height) / 2;
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            dtClosed = DateTime.Now.AddHours(1);
            LeftBattery = RightBattery = 0;     // обнуляем, что эти старые значения не учитывались при сравнении с новыми, когда выйдет время
            this.Hide();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            btnClose_Click(this, new RoutedEventArgs());
        }
    }
}
