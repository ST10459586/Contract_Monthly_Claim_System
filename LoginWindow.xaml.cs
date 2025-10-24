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
using Contract_Monthly_Claim_System.Models;

namespace Contract_Monthly_Claim_System
{
    /// <summary>
    /// Interaction logic for LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        private DataManager _dataManager;
        public LoginWindow()
        {
            InitializeComponent();
            _dataManager = new DataManager();
        }
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Please enter both username and password.");
                return;
            }

            var user = _dataManager.AuthenticateUser(username, password);
            if (user != null)
            {
                App.CurrentUser = user;
                OpenDashboard(user.Role);
            }
            else
            {
                ShowError("Invalid username or password.");
            }
        }

        private void OpenDashboard(string role)
        {
            Window dashboard;
            if (role == UserRoles.Manager || role == UserRoles.Coordinator || role == UserRoles.Administrator)
            {
                dashboard = new ManagerDashboard();
            }
            else if (role == UserRoles.Lecturer)
            {
                dashboard = new LecturerDashboard();
            }
            else
            {
                dashboard = new LecturerDashboard();
            }

            dashboard.Show();
            this.Close();
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }
        private void BtnGoToSignUp_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }
    }
}
