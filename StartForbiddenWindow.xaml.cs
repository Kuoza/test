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
    /// Interaction logic for StartForbiddenWindow.xaml
    /// </summary>
    public partial class StartForbiddenWindow : Window
    {
        public StartForbiddenWindow()
        {
            InitializeComponent();

            Properties.Settings Settings = Karst.Properties.Settings.Default;
            IsClosed = false;
        }


        public string SkipName
        {
            get { return lbSkipName.Content.ToString(); }
            set { lbSkipName.Content = value; }
        }

        public int StageNum
        {
            get { return (int)lbStageNum.Content; }
            set { lbStageNum.Content = value; }
        }

        public Karst.DB.StageLoads warningStage { get; set; }

        public bool IsClosed { get; set; }

        private void Window_Activated(object sender, EventArgs e)
        {
            // center it on screen
            // TODO: think about more complext layout in case we have more than one window
            this.Left = this.Owner.Left + (this.Owner.Width - this.Width) / 2;
            this.Top = this.Owner.Top + (this.Owner.Height - this.Height) / 2;

            // trigger Forbidden bit
            App.DioDevice.SetStartForbState(true);
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            // clear Forbidden bit
            App.DioDevice.SetStartForbState(false);
            App.ForbidAnalyzer.saveEventInDb("C", warningStage);

            this.Hide();

            // TODO: close Windows (destory) to keep memory instead of Hiding
            //this.Close();
            IsClosed = true;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            //e.Cancel = true;
            //btnClose_Click(this, new RoutedEventArgs());
        }

        private void btnCloseStage_Click(object sender, RoutedEventArgs e)
        {
            // clear Forbidden bit
            App.DioDevice.SetStartForbState(false);
            // TODO: should exclusion be bound to SkipName?
            App.ForbidAnalyzer.AddExclusion(this.StageNum);

            App.ForbidAnalyzer.saveEventInDb("A", warningStage);

            this.Hide();
        }
    }
}
