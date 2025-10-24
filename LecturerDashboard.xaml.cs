using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.IO;
using Contract_Monthly_Claim_System.Models;

namespace Contract_Monthly_Claim_System
{
    public partial class LecturerDashboard : Window
    {
        private DataManager _dataManager;
        private Claim _selectedClaim;
        private List<FileAttachment> _currentUploadedFiles = new List<FileAttachment>();
        private string _currentClaimIdForFiles = string.Empty;

        public LecturerDashboard()
        {
            InitializeComponent();
            _dataManager = App.DataManager;
            LoadDashboardData();
            SetupEventHandlers();
        }

        private void LoadDashboardData()
        {
            txtUserName.Text = App.CurrentUser.FullName;
            RefreshClaims();
            CalculateStatistics();
        }

        private void SetupEventHandlers()
        {
            // Auto-calculate total when hours or rate changes
            txtHoursWorked.TextChanged += CalculateTotalAmount;
            txtHourlyRate.TextChanged += CalculateTotalAmount;
        }

        private void CalculateTotalAmount(object sender, TextChangedEventArgs e)
        {
            try
            {
                if (decimal.TryParse(txtHoursWorked.Text, out decimal hours) &&
                    decimal.TryParse(txtHourlyRate.Text, out decimal rate))
                {
                    decimal total = hours * rate;
                    txtTotalAmountPreview.Text = total.ToString("C");
                }
                else
                {
                    txtTotalAmountPreview.Text = "R0.00";
                }
            }
            catch
            {
                txtTotalAmountPreview.Text = "R0.00";
            }
        }

        private void RefreshClaims()
        {
            var userClaims = _dataManager.GetUserClaims(App.CurrentUser.Id);
            dgClaims.ItemsSource = userClaims;
        }

        private void CalculateStatistics()
        {
            var userClaims = _dataManager.GetUserClaims(App.CurrentUser.Id);

            txtTotalClaims.Text = userClaims.Count.ToString();
            txtPendingClaims.Text = userClaims.Count(c => c.Status == ClaimStatus.Pending).ToString();

            decimal totalAmount = userClaims.Where(c => c.Status == ClaimStatus.Approved).Sum(c => c.Amount);
            txtTotalAmount.Text = totalAmount.ToString("C");
        }

        private void NumberValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            // Allow only numbers and decimal point
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.')
                {
                    e.Handled = true;
                    return;
                }
            }

            // Prevent multiple decimal points
            TextBox textBox = sender as TextBox;
            if (textBox != null && e.Text == "." && textBox.Text.Contains("."))
            {
                e.Handled = true;
            }
        }

        private void DecimalValidationTextBox(object sender, TextCompositionEventArgs e)
        {
            // Allow only numbers and decimal point
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c) && c != '.')
                {
                    e.Handled = true;
                    return;
                }
            }

            // Prevent multiple decimal points
            TextBox textBox = sender as TextBox;
            if (textBox != null && e.Text == "." && textBox.Text.Contains("."))
            {
                e.Handled = true;
            }

            // Limit to 2 decimal places
            if (textBox != null && textBox.Text.Contains("."))
            {
                int decimalPlaces = textBox.Text.Split('.')[1].Length;
                if (decimalPlaces >= 2)
                {
                    e.Handled = true;
                }
            }
        }

        private void BtnSubmitClaim_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateClaimForm())
                    return;

                // Create new claim with lecturer-specific fields
                var claim = new Claim
                {
                    UserId = App.CurrentUser.Id,
                    Title = $"Lecturer Claim - {DateTime.Now:MMM yyyy}",
                    Description = txtAdditionalNotes.Text.Trim(),
                    HoursWorked = decimal.Parse(txtHoursWorked.Text),
                    HourlyRate = decimal.Parse(txtHourlyRate.Text),
                    Amount = decimal.Parse(txtHoursWorked.Text) * decimal.Parse(txtHourlyRate.Text),
                    Status = ClaimStatus.Pending,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                // Add initial status history
                claim.StatusHistory.Add(new ClaimStatusHistory
                {
                    ClaimId = claim.Id,
                    Status = ClaimStatus.Pending,
                    ChangedBy = App.CurrentUser.Id,
                    Notes = $"Lecturer claim submitted: {claim.HoursWorked} hours at {claim.HourlyRate:C}/hour",
                    CreatedAt = DateTime.Now
                });

                _dataManager.CreateClaim(claim);

                // Clear form
                ClearForm();

                // Refresh data
                RefreshClaims();
                CalculateStatistics();

                // Show status tracking
                ShowStatusTracking(claim);

                MessageBox.Show("Claim submitted successfully! It will be reviewed by management.",
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error submitting claim: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateClaimForm()
        {
            // Validate Hours Worked
            if (string.IsNullOrWhiteSpace(txtHoursWorked.Text))
            {
                ShowError("Please enter hours worked.");
                txtHoursWorked.Focus();
                return false;
            }

            if (!decimal.TryParse(txtHoursWorked.Text, out decimal hours) || hours <= 0)
            {
                ShowError("Please enter a valid number of hours greater than 0.");
                txtHoursWorked.Focus();
                return false;
            }

            if (hours > 200) // Reasonable limit for monthly hours
            {
                ShowError("Hours worked cannot exceed 200 hours per claim.");
                txtHoursWorked.Focus();
                return false;
            }

            // Validate Hourly Rate
            if (string.IsNullOrWhiteSpace(txtHourlyRate.Text))
            {
                ShowError("Please enter hourly rate.");
                txtHourlyRate.Focus();
                return false;
            }

            if (!decimal.TryParse(txtHourlyRate.Text, out decimal rate) || rate <= 0)
            {
                ShowError("Please enter a valid hourly rate greater than 0.");
                txtHourlyRate.Focus();
                return false;
            }

            // Validate total amount
            decimal totalAmount = hours * rate;
            if (totalAmount > 100000) // Reasonable limit for claim amount
            {
                ShowError("Claim amount cannot exceed R100,000.");
                return false;
            }

            ClearError();
            return true;
        }

        private void ClearForm()
        {
            txtHoursWorked.Clear();
            txtHourlyRate.Text = "350.00"; // Reset to default rate
            txtAdditionalNotes.Clear();
            txtTotalAmountPreview.Text = "R0.00";

            _currentUploadedFiles.Clear();
            //UpdateUploadedFilesList();
            _currentClaimIdForFiles = string.Empty;
        }

        private void ShowStatusTracking(Claim claim)
        {
            statusSection.Visibility = Visibility.Visible;

            int progress;
            switch (claim.Status)
            {
                case ClaimStatus.Pending:
                    progress = 33;
                    break;
                case ClaimStatus.Approved:
                    progress = 66;
                    break;
                case ClaimStatus.Rejected:
                    progress = 100;
                    break;
                default:
                    progress = 0;
                    break;
            }

            progressStatus.Value = progress;
            txtStatusMessage.Text = $"Claim for {claim.HoursWorked} hours at {claim.HourlyRate:C}/hour is currently {claim.Status}. Total: {claim.Amount:C}";
        }

        private void DgClaims_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedClaim = dgClaims.SelectedItem as Claim;
            btnViewDetails.IsEnabled = _selectedClaim != null;
        }

        private void BtnViewDetails_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedClaim != null)
            {
                ShowClaimDetails(_selectedClaim);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshClaims();
            CalculateStatistics();
        }

        private void ShowClaimDetails(Claim claim)
        {
            var detailsWindow = new Window
            {
                Title = $"Claim Details - {claim.CreatedAt:MMMM yyyy}",
                Width = 500,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };

            var stackPanel = new StackPanel { Margin = new Thickness(20) };

            // Claim details
            stackPanel.Children.Add(CreateDetailRow("Date Submitted:", claim.CreatedAt.ToString("f")));
            stackPanel.Children.Add(CreateDetailRow("Hours Worked:", claim.HoursWorked.ToString()));
            stackPanel.Children.Add(CreateDetailRow("Hourly Rate:", claim.HourlyRate.ToString("C")));
            stackPanel.Children.Add(CreateDetailRow("Total Amount:", claim.Amount.ToString("C")));

            // Status with color
            var statusRow = CreateDetailRow("Status:", claim.Status);
            var statusText = statusRow.Children[1] as TextBlock;
            if (statusText != null)
            {
                statusText.Foreground = claim.Status == ClaimStatus.Approved ? Brushes.Green :
                                      claim.Status == ClaimStatus.Rejected ? Brushes.Red : Brushes.Orange;
            }
            stackPanel.Children.Add(statusRow);

            stackPanel.Children.Add(CreateDetailRow("Additional Notes:", claim.Description));

            if (claim.FileAttachments != null && claim.FileAttachments.Count > 0)
            {
                foreach (var attachment in claim.FileAttachments)
                {
                    var attachmentPanel = CreateAttachmentItem(attachment, claim.Id);
                    stackPanel.Children.Add(attachmentPanel);
                }
            }

            // Status history
            stackPanel.Children.Add(new TextBlock
            {
                Text = "Status History:",
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 20, 0, 10)
            });

            if (claim.StatusHistory.Any())
            {
                foreach (var history in claim.StatusHistory.OrderBy(h => h.CreatedAt))
                {
                    stackPanel.Children.Add(CreateDetailRow(
                        $"{history.CreatedAt:g}:",
                        $"{history.Status} - {history.Notes}"));
                }
            }
            else
            {
                stackPanel.Children.Add(new TextBlock
                {
                    Text = "No status history available.",
                    FontStyle = FontStyles.Italic,
                    Foreground = Brushes.Gray,
                    Margin = new Thickness(0, 5, 0, 0)
                });
            }

            detailsWindow.Content = stackPanel;
            detailsWindow.ShowDialog();
        }

        private StackPanel CreateDetailRow(string label, string value)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.SemiBold, Width = 140 });
            row.Children.Add(new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap });
            return row;
        }

        private void ShowError(string message)
        {
            MessageBox.Show(message, "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ClearError()
        {
            // Error handling is done via MessageBox in this implementation
        }

        private StackPanel CreateAttachmentItem(FileAttachment attachment, string claimId)
        {
            var stackPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 5) };

            stackPanel.Children.Add(new TextBlock
            {
                Text = "{Binding OriginalFileName}",
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            });

            stackPanel.Children.Add(new TextBlock
            {
                Text = attachment.OriginalFileName,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 12
            });

            var downloadButton = new Button
            {
                Content = "Download",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.Blue,
                FontSize = 10,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                Tag = new Tuple<string, string>(claimId, attachment.StoredFileName)
            };
            downloadButton.Click += DownloadAttachment_Click;

            stackPanel.Children.Add(downloadButton);

            // Remove button
            var removeButton = new Button
            {
                Content = "Remove",
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.Red,
                FontSize = 10,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                Tag = attachment.StoredFileName // Store file identifier
            };
            removeButton.Click += RemoveUploadedFile_Click;

            stackPanel.Children.Add(removeButton);

            return stackPanel;
        }

        private void DownloadAttachment_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is Tuple<string, string> fileInfo)
            {
                string claimId = fileInfo.Item1;
                string storedFileName = fileInfo.Item2;

                try
                {
                    var fileData = App.FileStorageManager.RetrieveFile(claimId, storedFileName);
                    if (fileData != null)
                    {
                        var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                        {
                            Filter = "All Files (*.*)|*.*",
                            FileName = storedFileName.Split(new[] { '_' }, 2)[1] // Get original filename
                        };

                        if (saveFileDialog.ShowDialog() == true)
                        {
                            File.WriteAllBytes(saveFileDialog.FileName, fileData);
                            MessageBox.Show("File downloaded successfully!", "Success",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        MessageBox.Show("File not found.", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error downloading file: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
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

        private void BtnUploadFile_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement file upload logic here
            MessageBox.Show("Upload File button clicked.");
        }
    }
}
