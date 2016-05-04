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
    /// Interaction logic for AccelControl.xaml
    /// </summary>
    public partial class AccelControl : UserControl
    {
        public AccelControl()
        {
            InitializeComponent();
        }

        public double Value
        {
            get { return Bar.Value;  }
            set
            {
                Bar.Value = Math.Abs(value);
                lbValue.Content = value;
            }
        }

        public bool Enabled
        {
            get { return (lbValue.Background == null); }
            set { 
                lbValue.Background = (value)? null : Brushes.LightGray; 
            }
        }

        //public new Brush Foreground
        //{
        //    get
        //    {
        //        return base.Foreground;
        //    }
        //    set
        //    {
        //        base.Foreground = value;
        //        Bar.Foreground = value;
        //    }
        //}

        private Brush _ForeBrush;
        public Brush ForeBrush
        {
            get { return _ForeBrush; }
            set
            {
                _ForeBrush = value;
                Bar.Foreground = value;
                lbValue.Foreground = value;
            }
        }
    }
}
