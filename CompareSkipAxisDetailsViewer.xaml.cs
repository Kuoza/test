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
    /// Interaction logic for ShaftAxisDetailsViewer.xaml
    /// </summary>
    public partial class CompareSkipAxisDetailsViewer : UserControl
    {
        public CompareSkipAxisDetailsViewer()
        {
            InitializeComponent();
        }

        public string Header
        {
            get { return (string)lbHeader.Content; }
            set { lbHeader.Content = value; }
        }

    }

}
