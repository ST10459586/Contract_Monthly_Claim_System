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
    /// Interaction logic for ManagerDashboard.xaml
    /// </summary>
    public partial class ManagerDashboard : Window
    {
        private DataManager _dataManager;

        public ManagerDashboard()
        {
            InitializeComponent();
            _dataManager = App.DataManager;
            LoadDashboardData();
        }

        private void LoadDashboardData()
        {
            txtUserName.Text = App.CurrentUser.FullName;
            txtUserRole.Text = App.CurrentUser.Role;
            RefreshPendingClaims();
            UpdateStatistics();
        }

        private void RefreshPendingClaims()
        {
            var allClaims = _dataManager.GetAllClaims();
            var pendingClaims = allClaims.Where(c => c.Status == ClaimStatus.Pending)
                                       .OrderBy(c => c.CreatedAt)
                                       .ToList();

            pendingClaimsListView.ItemsSource = pendingClaims;

            // Show/hide no claims message
            if (pendingClaims.Count == 0)
            {
                noClaimsMessage.Visibility = Visibility.Visible;
                pendingClaimsListView.Visibility = Visibility.Collapsed;
            }
            else
            {
                noClaimsMessage.Visibility = Visibility.Collapsed;
                pendingClaimsListView.Visibility = Visibility.Visible;
            }
        }

        private void UpdateStatistics()
        {
            var allClaims = _dataManager.GetAllClaims();
            var today = DateTime.Today;

            txtTotalClaims.Text = allClaims.Count.ToString();
            txtPendingClaims.Text = allClaims.Count(c => c.Status == ClaimStatus.Pending).ToString();
            txtApprovedToday.Text = allClaims.Count(c => c.Status == ClaimStatus.Approved && c.UpdatedAt.Date == today).ToString();
            txtRejectedToday.Text = allClaims.Count(c => c.Status == ClaimStatus.Rejected && c.UpdatedAt.Date == today).ToString();
        }

        private void ApproveClaim_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is string claimId)
            {
                var claim = _dataManager.GetAllClaims().FirstOrDefault(c => c.Id == claimId);
                if (claim != null)
                {
                    // Confirm approval
                    var result = MessageBox.Show(
                        $"APPROVE this claim?\n\n" +
                        $"Lecturer: {claim.UserId}\n" +
                        $"Hours: {claim.HoursWorked} at {claim.HourlyRate:C}/hour\n" +
                        $"Total: {claim.Amount:C}\n" +
                        $"Description: {claim.Description}",
                        "Confirm Approval",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            bool success = _dataManager.UpdateClaimStatus(
                                claimId,
                                ClaimStatus.Approved,
                                App.CurrentUser.Id,
                                $"Claim approved by {App.CurrentUser.Role}"
                            );

                            if (success)
                            {
                                RefreshPendingClaims();
                                UpdateStatistics();
                                MessageBox.Show("Claim approved successfully!", "Success",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error approving claim: {ex.Message}", "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void RejectClaim_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is string claimId)
            {
                var claim = _dataManager.GetAllClaims().FirstOrDefault(c => c.Id == claimId);
                if (claim != null)
                {
                    // Create rejection reason input dialog
                    var rejectWindow = new Window
                    {
                        Title = "Reject Claim",
                        Width = 500,
                        Height = 300,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = this,
                        ResizeMode = ResizeMode.NoResize
                    };

                    var mainStackPanel = new StackPanel { Margin = new Thickness(20) };

                    // Claim summary
                    var claimSummary = new TextBlock
                    {
                        Text = $"Claim to Reject:\n" +
                              $"• Lecturer: {claim.UserId}\n" +
                              $"• Hours: {claim.HoursWorked} at {claim.HourlyRate:C}/hour\n" +
                              $"• Total: {claim.Amount:C}\n" +
                              $"• Description: {claim.Description}",
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 0, 15),
                        Background = Brushes.LightYellow,
                        Padding = new Thickness(10)
                    };
                    mainStackPanel.Children.Add(claimSummary);

                    // Reason input
                    var reasonLabel = new TextBlock
                    {
                        Text = "Reason for rejection: *",
                        FontWeight = FontWeights.SemiBold,
                        Margin = new Thickness(0, 0, 0, 5)
                    };
                    mainStackPanel.Children.Add(reasonLabel);

                    var reasonTextBox = new TextBox
                    {
                        Height = 80,
                        TextWrapping = TextWrapping.Wrap,
                        AcceptsReturn = true,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                    };
                    mainStackPanel.Children.Add(reasonTextBox);

                    // Validation message
                    var validationText = new TextBlock
                    {
                        Text = "Please provide a detailed reason (minimum 10 characters)",
                        FontSize = 11,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0, 5, 0, 0)
                    };
                    mainStackPanel.Children.Add(validationText);

                    // Button panel
                    var buttonPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Margin = new Thickness(0, 15, 0, 0)
                    };

                    var submitButton = new Button
                    {
                        Content = "CONFIRM REJECTION",
                        Background = Brushes.DarkRed,
                        Foreground = Brushes.White,
                        Padding = new Thickness(15, 8, 15, 8),
                        Margin = new Thickness(0, 0, 10, 0),
                        FontWeight = FontWeights.Bold
                    };

                    submitButton.Click += (s, args) =>
                    {
                        if (string.IsNullOrWhiteSpace(reasonTextBox.Text))
                        {
                            MessageBox.Show("Please provide a reason for rejection.",
                                "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (reasonTextBox.Text.Trim().Length < 10)
                        {
                            MessageBox.Show("Please provide a more detailed reason (at least 10 characters).",
                                "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        try
                        {
                            bool success = _dataManager.UpdateClaimStatus(
                                claimId,
                                ClaimStatus.Rejected,
                                App.CurrentUser.Id,
                                $"Rejected by {App.CurrentUser.Role}: {reasonTextBox.Text.Trim()}"
                            );

                            if (success)
                            {
                                RefreshPendingClaims();
                                UpdateStatistics();
                                rejectWindow.Close();
                                MessageBox.Show("Claim rejected successfully!", "Success",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Error rejecting claim: {ex.Message}", "Error",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    };

                    var cancelButton = new Button
                    {
                        Content = "CANCEL",
                        Background = Brushes.Gray,
                        Foreground = Brushes.White,
                        Padding = new Thickness(15, 8, 15, 8),
                        FontWeight = FontWeights.SemiBold
                    };
                    cancelButton.Click += (s, args) => rejectWindow.Close();

                    buttonPanel.Children.Add(submitButton);
                    buttonPanel.Children.Add(cancelButton);
                    mainStackPanel.Children.Add(buttonPanel);

                    rejectWindow.Content = mainStackPanel;
                    rejectWindow.ShowDialog();
                }
            }
        }

        private void BtnViewAllClaims_Click(object sender, RoutedEventArgs e)
        {
            // Open a window showing all claims
            var allClaimsWindow = new Window
            {
                Title = "All Claims",
                Width = 1000,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };

            var dataGrid = new DataGrid
            {
                AutoGenerateColumns = false,
                ItemsSource = _dataManager.GetAllClaims(),
                Margin = new Thickness(20)
            };

            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Lecturer", Binding = new System.Windows.Data.Binding("UserId"), Width = 120 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Title", Binding = new System.Windows.Data.Binding("Title"), Width = 200 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Hours", Binding = new System.Windows.Data.Binding("HoursWorked"), Width = 80 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Rate", Binding = new System.Windows.Data.Binding("HourlyRate"), Width = 80 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Amount", Binding = new System.Windows.Data.Binding("Amount"), Width = 100 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new System.Windows.Data.Binding("Status"), Width = 100 });
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Submitted", Binding = new System.Windows.Data.Binding("CreatedAt"), Width = 120 });

            allClaimsWindow.Content = dataGrid;
            allClaimsWindow.ShowDialog();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to logout?", "Confirm Logout",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                App.CurrentUser = null;
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
    }
}
