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
    /// Interaction logic for ShaftAxisOneDirectionControl.xaml
    /// </summary>
    public partial class CompareSkipOneDirectionControl : UserControl
    {
        public CompareSkipOneDirectionControl()
        {
            InitializeComponent();

            this.History = new ShaftControl[]
            {
                null, History1, History2, History3, 
            };
            this.Labels = new Label[]
            {
                null, Label1, Label2, Label3
            };
        }

        private bool _DirectionDown = false;
        public bool DirectionDown
        {
            get
            {
                return _DirectionDown;
            }
            set
            {
                if (_DirectionDown == value) return;
                _DirectionDown = value;
                //triangle1.Sc
                ScaleTransform st = new ScaleTransform(1, (value)? -1 : +1);
                triangle3.RenderTransform = st;

            }
        }

        public ShaftControl[] History { get; }
        public Label[] Labels { get; }

        public int lastElement
        {
            get { return 3;  }
        }
    }
}
