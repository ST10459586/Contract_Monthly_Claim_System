using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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
using Contract_Monthly_Claim_System.Models;

namespace Contract_Monthly_Claim_System
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DataManager _dataManager;

        public MainWindow()
        {
            InitializeComponent();
            _dataManager = App.DataManager;
        }

        private void BtnSignUp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate input
                if (!ValidateInput())
                    return;

                // Check if username already exists
                var existingUsers = _dataManager.LoadUsers();
                if (existingUsers.Any(u => u.Username == txtUsername.Text.Trim()))
                {
                    ShowError("Username already exists. Please choose a different username.");
                    return;
                }

                // Check if email already exists
                if (existingUsers.Any(u => u.Email == txtEmail.Text.Trim()))
                {
                    ShowError("Email already exists. Please use a different email address.");
                    return;
                }

                // Create new user
                var newUser = new User
                {
                    FullName = txtFullName.Text.Trim(),
                    Email = txtEmail.Text.Trim(),
                    Username = txtUsername.Text.Trim(),
                    Password = txtPassword.Password,
                    Role = GetRoleFromComboBox(),
                    CreatedAt = DateTime.Now
                };

                // Add user to database
                existingUsers.Add(newUser);
                _dataManager.SaveUsers(existingUsers);

                MessageBox.Show("Account created successfully! You can now sign in.", "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // Clear form
                ClearForm();
                AutoLoginAndRedirect(newUser);
            }
            catch (Exception ex)
            {
                ShowError($"Error creating account: {ex.Message}");
            }
        }

        private void AutoLoginAndRedirect(User user)
        {
            // Set the current user
            App.CurrentUser = user;

            // Open the appropriate dashboard based on role
            Window dashboard;
            if (user.Role == UserRoles.Manager ||
                user.Role == UserRoles.Coordinator ||
                user.Role == UserRoles.Administrator)
            {
                dashboard = new ManagerDashboard();
            }
            else // Lecturer or any other role
            {
                dashboard = new LecturerDashboard();
            }

            dashboard.Show();
            this.Close();
        }

        private bool ValidateInput()
        {
            // Check for empty fields
            if (string.IsNullOrWhiteSpace(txtFullName.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text) ||
                string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Password) ||
                string.IsNullOrWhiteSpace(txtConfirmPassword.Password))
            {
                ShowError("Please fill in all fields.");
                return false;
            }

            // Validate email format
            if (!IsValidEmail(txtEmail.Text))
            {
                ShowError("Please enter a valid email address.");
                return false;
            }

            // Check password match
            if (txtPassword.Password != txtConfirmPassword.Password)
            {
                ShowError("Passwords do not match.");
                return false;
            }

            // Check password strength
            if (txtPassword.Password.Length < 6)
            {
                ShowError("Password must be at least 6 characters long.");
                return false;
            }

            // Check username format
            if (!Regex.IsMatch(txtUsername.Text, @"^[a-zA-Z0-9_]+$"))
            {
                ShowError("Username can only contain letters, numbers, and underscores.");
                return false;
            }

            ClearError();
            return true;
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                return regex.IsMatch(email);
            }
            catch
            {
                return false;
            }
        }

        private string GetRoleFromComboBox()
        {
            if (cmbRole.SelectedItem is ComboBoxItem selectedItem)
            {
                return selectedItem.Content.ToString();
            }
            return "Lecturer"; 
        }

        private void ClearForm()
        {
            txtFullName.Clear();
            txtEmail.Clear();
            txtUsername.Clear();
            txtPassword.Clear();
            txtConfirmPassword.Clear();
            cmbRole.SelectedIndex = 0;
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }

        private void ClearError()
        {
            txtError.Visibility = Visibility.Collapsed;
        }

        private void BtnGoToLogin_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}

