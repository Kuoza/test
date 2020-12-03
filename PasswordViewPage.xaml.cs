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
    /// Interaction logic for PasswordViewPage.xaml
    /// </summary>
    public partial class PasswordViewPage : Page
    {
        public event EventHandler PasswordEntered;

        /// <summary>
        /// Введенный пользователем пароль
        /// </summary>
        public string Password
        { get { return pbPassword.Password; } }

        public PasswordViewPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Сбрасывает пароль в пустую строку
        /// </summary>
        public void ResetPassword()
        {
            pbPassword.Password = "";
        }

        private void btnCheck_Click(object sender, RoutedEventArgs e)
        {
            if (PasswordEntered != null) PasswordEntered(this, EventArgs.Empty);
        }

        private void pbPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                btnCheck_Click(this, e);
        }

        private void pbPassword_GotFocus(object sender, RoutedEventArgs e)
        {
            TabTip.HideKeyboard();  //1.0.0.10
            TabTip.ShowKeyboard();
        }

        private void pbPassword_LostFocus(object sender, RoutedEventArgs e)
        {
            //TabTip.HideKeyboard();    1.0.0.10
        }

        private void Grid_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // при активации страницы - фокус на ввод пароля
            if (this.IsVisible) pbPassword.Focus();
        }

        private void PbPassword_TouchDown(object sender, TouchEventArgs e)
        {
            
        }
    }
}
