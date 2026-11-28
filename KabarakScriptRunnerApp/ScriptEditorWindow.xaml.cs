using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KabarakScriptRunner.Data.Repositories;
using KabarakScriptRunner.Data.Models;
using KabarakScriptRunnerApp.Services;
using Serilog;

namespace KabarakScriptRunnerApp
{
    public partial class ScriptEditorWindow : Window
    {
        private readonly ScriptRepository _scriptRepository;
        private bool _isSyntaxValidated = false;

        public ScriptEditorWindow(ScriptRepository scriptRepository)
        {
            InitializeComponent();
            _scriptRepository = scriptRepository;
            Loaded += async (_, _) => await LoadDepartmentsAsync();
        }

        private async System.Threading.Tasks.Task LoadDepartmentsAsync()
        {
            try
            {
                var departments = await _scriptRepository.GetDepartmentsAsync();
                cmbDepartment.ItemsSource = departments;
                if (cmbDepartment.Items.Count > 0) cmbDepartment.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to load departments in Script Editor");
            }
        }

        private void btnTestSyntax_Click(object sender, RoutedEventArgs e)
        {
            var sql = txtSqlText.Text.Trim();

            var (isValid, errors) = KabarakScriptRunner.Core.Services.ScriptValidator.Validate(sql);

            if (isValid)
            {
                lblValidationStatus.Text = "✅ Syntax is valid! You can now save.";
                lblValidationStatus.Foreground = System.Windows.Media.Brushes.Green;
                _isSyntaxValidated = true;
                btnSave.IsEnabled = true;
            }
            else
            {
                lblValidationStatus.Text = "❌ Error: " + string.Join("\n", errors);
                lblValidationStatus.Foreground = System.Windows.Media.Brushes.Red;
                _isSyntaxValidated = false;
                btnSave.IsEnabled = false;
            }
        }

        private void txtSqlText_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Recalculate line numbers when text changes
            UpdateLineNumbers();

            lblCharCount.Text = $"{txtSqlText.Text.Length} characters";

            _isSyntaxValidated = false;
            btnSave.IsEnabled = false;
            lblValidationStatus.Text = "";
        }

        private void UpdateLineNumbers()
        {
            // Get the current visual line count (accounts for word wrapping)
            int lineCount = txtSqlText.LineCount;

            if (string.IsNullOrEmpty(txtSqlText.Text) || lineCount < 1)
                lineCount = 1;

            // Build the line numbers string
            var numbers = string.Join("\n", System.Linq.Enumerable.Range(1, lineCount));
            txtLineNumbers.Text = numbers;
        }

        private void txtSqlText_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Optional: If you want the line numbers to scroll up/down with the text,
            // you would implement scroll syncing here.
        }

        private void txtSqlText_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            txtPlaceholder.Visibility = Visibility.Collapsed;
        }

        private void txtSqlText_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtSqlText.Text))
            {
                txtPlaceholder.Visibility = Visibility.Visible;
            }
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!_isSyntaxValidated)
            {
                MessageBox.Show("Please test the syntax first before saving.", "Validation Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var name = txtName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Script Name is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var (isDuplicate, reason) = await _scriptRepository.CheckScriptDuplicateAsync(name, txtSqlText.Text.Trim());
                if (isDuplicate)
                {
                    MessageBox.Show($"Duplicate Script Detected:\n\n{reason}", "Duplicate Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var dept = cmbDepartment.SelectedItem as Department;
                var targetDb = (cmbTargetDatabase.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "SQLServer";

                await _scriptRepository.CreateScriptAsync(
                    name,
                    txtDescription.Text.Trim(),
                    txtSqlText.Text.Trim(),
                    txtCategory.Text.Trim(),
                    targetDb,
                    chkNeedsDateFrom.IsChecked == true,
                    chkNeedsDateTo.IsChecked == true,
                    dept?.DepartmentId
                );

                MessageBox.Show("Script saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                var safe = SafeErrorMessage.For(ex, $"ScriptEditor.Save({name})");
                MessageBox.Show(
                    $"An error occurred while saving the script.\n\n{safe}",
                    "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}