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
    public partial class ShaftAxisOneDirectionControl : UserControl
    {
        public ShaftAxisOneDirectionControl()
        {
            InitializeComponent();

            this.History = new ShaftControl[]
            {
                null, History1, History2, History3, History4, History5, History6, History7, History8, History9, History10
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
                triangle1.RenderTransform = st;
                triangle2.RenderTransform = st;
                triangle3.RenderTransform = st;

            }
        }

        public ShaftControl[] History { get; }
    }
}
