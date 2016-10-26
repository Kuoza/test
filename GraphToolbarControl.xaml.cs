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
    /// Interaction logic for GraphToolbarWindow.xaml
    /// </summary>
    public partial class GraphToolbarControl : UserControl
    {
        public event EventHandler StopButtonPressed;
        public event EventHandler ArchiveButtonPressed;
        public event EventHandler ZoomResetPressed;
        public event EventHandler ZoomInPressed;
        public event EventHandler ZoomOutPressed;

        /// <summary>
        /// Нажата ли кнопка Стоп
        /// </summary>
        public bool IsStopPushed
        {
            get { return (bool)StopButton.IsChecked; }
            set { StopButton.IsChecked = value; }
        }

        public GraphToolbarControl()
        {
            InitializeComponent();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
        }

        private void ArchiveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ArchiveButtonPressed != null)
                ArchiveButtonPressed(this, e);
        }

        private void StopButton_Checked(object sender, RoutedEventArgs e)
        {
            if (StopButtonPressed != null) StopButtonPressed(this, e);
        }

        private void StopButton_Unchecked(object sender, RoutedEventArgs e)
        {
            if (StopButtonPressed != null) StopButtonPressed(this, e);
        }

        private void btnZoomReset_Click(object sender, RoutedEventArgs e)
        {
            if (ZoomResetPressed != null) ZoomResetPressed(this, e);
        }

        private void btnZoomIn_Click(object sender, RoutedEventArgs e)
        {
            if (ZoomInPressed != null) ZoomInPressed(this, e);
        }

        private void btnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            if (ZoomOutPressed != null) ZoomOutPressed(this, e);
        }
    }
}
