using Karst.Properties;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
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
using System.Windows.Threading;

namespace Karst
{
    /// <summary>
    /// Interaction logic for ConfigViewPage.xaml
    /// </summary>
    public partial class ConfigViewPage : Page
    {
        public string ShellPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon";

        public bool rbInit = false;

        private DispatcherTimer timer = new DispatcherTimer();

        /// <summary>
        /// Возаращает содержимое reg-файла, изменяющего shell на указанный параметр
        /// </summary>
        /// <param name="Parameter"></param>
        /// <returns></returns>
        public string GetRegFile(string Parameter)
        {
            return
            "Windows Registry Editor Version 5.00\r\n" +
            "\r\n" +
            "[" + ShellPath + "]\r\n" +
            "\"Shell\"=\"" + Parameter + "\"";
        }

        public ConfigViewPage()
        {
            InitializeComponent();
            timer.Interval = new TimeSpan(0, 0, 1);
            timer.Tick += timer_Tick;

            Properties.Settings Settings = Karst.Properties.Settings.Default;
            tbLeftSkipName.Text = Settings.SkipNameL;
            tbRightSkipName.Text = Settings.SkipNameR;

            tbFilter1.Text = App.AccelInquiryR.FilterParam1;
            tbFilter2.Text = App.AccelInquiryR.FilterParam2;
        }

        void timer_Tick(object sender, EventArgs e)
        {
            // обновить, что там в автозапуске
            SetShellRb();
            // напряжение аккуумулятора
            UpdateBatteryVolts();
            // update start forbid status
            UpdateForbidState();

            tbSWLeft.Text = App.AccelInquiryL.SWVersion;    //1.0.0.22
            tbHWLeft.Text = App.AccelInquiryL.HWVersion;
            tbSWRight.Text = App.AccelInquiryR.SWVersion;
            tbHWRight.Text = App.AccelInquiryR.HWVersion;
        }
        private void btnRunStatistic_Click(object sender, RoutedEventArgs e)    //1.0.0.35
        {
            Process.Start("karst_counter.exe");
        }

        private void btnRunExplorer_Click(object sender, RoutedEventArgs e)
        {
         Process.Start("explorer.exe");
        }

        private void btnExploreDataPath_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("explorer.exe", App.Archive.DataPath);
        }

        private void btnExploreAppPath_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("explorer.exe", Environment.CurrentDirectory);
        }

        private void btnRunTaskMgr_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("taskmgr.exe");
        }

        private void btnRunControlPanel_Click(object sender, RoutedEventArgs e)
        {
            Process.Start("control.exe");
        }
        private void btnRestartComp_Click(object sender, RoutedEventArgs e)
        {
            btnCloseApp_Click(this, e);
            Thread.Sleep(2000);
            Process.Start("shutdown.exe", "/r /t 0");
        }

        private void btnShutdownComp_Click(object sender, RoutedEventArgs e)
        {
            btnCloseApp_Click(this, e);
            Thread.Sleep(2000);
            Process.Start("shutdown.exe", "/s /t 0");
        }

        private void btnCloseApp_Click(object sender, RoutedEventArgs e)
        {
            Window main = Window.GetWindow(this);
            main.Close();
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!this.IsVisible)
            {
                timer.Stop();
                return;
            }

            // страница показана
            timer_Tick(this, EventArgs.Empty);
            timer.Start();
        }

        /// <summary>
        /// Напряжение аккумулятора
        /// </summary>
        private void UpdateBatteryVolts()
        {            
            tbLeftBattery.Text = App.AccelInquiryL.BatteryVolts.ToString("F2") + " V";
            tbRightBattery.Text = App.AccelInquiryR.BatteryVolts.ToString("F2") + " V";
        }

        private void SetShellRb()
        {
            // определение shell-а в реестре
            string shell = Registry.GetValue(ShellPath, "Shell", "explorer.exe").ToString();
            rbInit = true;
            if (shell == "explorer.exe")
                rbShellExplorer.IsChecked = true;
            else
                rbShellKarst.IsChecked = true;
            rbInit = false;
        }

        private void rbShell_Checked(object sender, RoutedEventArgs e)
        {
            if (rbInit) return;

            // убираем кавычки в имени исполняемого файла       
            string exe = Environment.CommandLine.Replace("\"", "");
            string param = (sender == rbShellExplorer) ? "explorer.exe" :
                ("wscript.exe "  + 
                new FileInfo(exe).DirectoryName + @"\run.vbs " + 
                exe)        // делаем двойной слэш
                .Replace(@"\", @"\\");
            string regFileName = Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + @"\autorun.reg";
            
            using (StreamWriter sw = new StreamWriter(regFileName, false, Encoding.Unicode))
            {
                sw.WriteLine(GetRegFile(param));
                sw.Close();
            }

            try
            {
                timer.Stop();

                Process.Start(regFileName);
            }
            catch { }
            finally 
            {
                // обновить, что получилось в автозапуске
                timer.Start();
            }
        }

        private void btnSetFilter_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Convert.ToInt32(tbFilter1.Text, 2);
                Convert.ToInt32(tbFilter2.Text, 2);

                App.AccelInquiryL.FilterParam1 = tbFilter1.Text;
                App.AccelInquiryL.FilterParam2 = tbFilter2.Text;
                App.AccelInquiryL.RestartInquiry();

                App.AccelInquiryR.FilterParam1 = tbFilter1.Text;
                App.AccelInquiryR.FilterParam2 = tbFilter2.Text;
                App.AccelInquiryR.RestartInquiry();

            }
            catch (SystemException) {
                tbFilter1.Text = "error";
            }
        }

        private void btnReboot_Click(object sender, RoutedEventArgs e)
        {
            App.AccelInquiryL.Reboot();
            App.AccelInquiryR.Reboot();
        }

        private void btnStopMeasure_Click(object sender, RoutedEventArgs e)
        {
            App.AccelInquiryL.StopMeasure();
            App.AccelInquiryR.StopMeasure();
        }

        private void btnRebootWifi_Click(object sender, RoutedEventArgs e)
        {
            App.AccelInquiryL.RebootWifi();
            App.AccelInquiryR.RebootWifi();
        }

        private void btnRestartMeasure_Click(object sender, RoutedEventArgs e)
        {
            App.AccelInquiryL.RestartInquiry();
            App.AccelInquiryR.RestartInquiry();
        }


        private void UpdateForbidState()
        {
            cbForbidStart.IsChecked = App.DioDevice.ForbiddenState;
            // update state of other digital signals
            cbUpL.IsChecked = App.DioDevice.UpL;
            cbUpR.IsChecked = App.DioDevice.UpR;
            cbRevisionMode.IsChecked = App.DioDevice.ModeRevision;
            cbRelayControl.IsChecked = App.DioDevice.RelayControl;
        }

        private void cbForbidStart_CheckedChanged(object sender, RoutedEventArgs e)
        {
            App.DioDevice.SetStartForbState(cbForbidStart.IsChecked.Value);
        }
    }
}
