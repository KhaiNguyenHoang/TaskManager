using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace TaskManager.Views
{
    public partial class ProcessManagerView : UserControl
    {
        private List<ProcessItem> _allProcesses = new List<ProcessItem>();
        private List<ProcessItem> _filteredProcesses = new List<ProcessItem>();
        private DispatcherTimer _updateTimer;
        private string _currentSearch = "";
        private string _currentStatusFilter = "All";
        private string _currentSortBy = "Name";
        private string _currentViewMode = "List View";

        public ProcessManagerView()
        {
            InitializeComponent();
            InitializeTimer();
            LoadProcesses();
        }

        private void InitializeTimer()
        {
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(2);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            RefreshProcesses();
        }

        private void LoadProcesses()
        {
            try
            {
                _allProcesses.Clear();
                var processes = Process.GetProcesses();

                foreach (var process in processes)
                {
                    try
                    {
                        var processItem = new ProcessItem
                        {
                            Process = process,
                            ProcessName = process.ProcessName,
                            Info = $"PID: {process.Id} | Memory: {process.WorkingSet64 / 1024 / 1024} MB",
                            Description = GetProcessDescription(process),
                            CpuUsage = GetCpuUsage(process),
                            MemoryUsage = process.WorkingSet64 / 1024 / 1024,
                            Status = GetProcessStatus(process)
                        };
                        _allProcesses.Add(processItem);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error loading process {process.ProcessName}: {ex.Message}");
                    }
                }

                ApplyFilters();
                UpdateProcessCount();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading processes: {ex.Message}");
            }
        }

        private string GetProcessDescription(Process process)
        {
            try
            {
                if (!string.IsNullOrEmpty(process.MainWindowTitle))
                    return process.MainWindowTitle;
                
                return process.MainModule?.FileName ?? "System Process";
            }
            catch
            {
                return "System Process";
            }
        }

        private double GetCpuUsage(Process process)
        {
            try
            {
                // Simulate CPU usage for demo
                var random = new Random(process.Id);
                return random.Next(0, 100);
            }
            catch
            {
                return 0;
            }
        }

        private string GetProcessStatus(Process process)
        {
            try
            {
                if (process.Responding)
                    return "Running";
                else
                    return "Not Responding";
            }
            catch
            {
                return "Unknown";
            }
        }

        private void ApplyFilters()
        {
            _filteredProcesses = _allProcesses.Where(p => 
                (_currentSearch == "" || 
                 p.ProcessName.ToLower().Contains(_currentSearch.ToLower()) ||
                 p.Info.ToLower().Contains(_currentSearch.ToLower()) ||
                 p.Description.ToLower().Contains(_currentSearch.ToLower())) &&
                (_currentStatusFilter == "All" || p.Status == _currentStatusFilter)
            ).ToList();

            // Apply sorting
            switch (_currentSortBy)
            {
                case "Name":
                    _filteredProcesses = _filteredProcesses.OrderBy(p => p.ProcessName).ToList();
                    break;
                case "CPU Usage":
                    _filteredProcesses = _filteredProcesses.OrderByDescending(p => p.CpuUsage).ToList();
                    break;
                case "Memory Usage":
                    _filteredProcesses = _filteredProcesses.OrderByDescending(p => p.MemoryUsage).ToList();
                    break;
                case "PID":
                    _filteredProcesses = _filteredProcesses.OrderBy(p => p.Process.Id).ToList();
                    break;
            }

            ProcessListBox.ItemsSource = _filteredProcesses;
        }

        private void UpdateProcessCount()
        {
            ProcessCountText.Text = _filteredProcesses.Count.ToString();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _currentSearch = SearchBox.Text;
            ApplyFilters();
            UpdateProcessCount();
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (StatusFilter.SelectedItem is ComboBoxItem item)
            {
                _currentStatusFilter = item.Content.ToString();
                ApplyFilters();
                UpdateProcessCount();
            }
        }

        private void SortByCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SortByCombo.SelectedItem is ComboBoxItem item)
            {
                _currentSortBy = item.Content.ToString();
                ApplyFilters();
            }
        }

        private void ViewModeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ViewModeCombo.SelectedItem is ComboBoxItem item)
            {
                _currentViewMode = item.Content.ToString();
                // TODO: Implement different view modes
            }
        }

        private void ProcessListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProcessListBox.SelectedItem is ProcessItem selectedProcess)
            {
                UpdateProcessDetails(selectedProcess);
            }
        }

        private void UpdateProcessDetails(ProcessItem process)
        {
            try
            {
                var details = $"📄 Process: {process.ProcessName}\n" +
                             $"🆔 PID: {process.Process.Id}\n" +
                             $"💾 Memory: {process.MemoryUsage} MB\n" +
                             $"🖥️ CPU: {process.CpuUsage:F1}%\n" +
                             $"📁 Path: {process.Description}\n" +
                             $"⏰ Start Time: {process.Process.StartTime:yyyy-MM-dd HH:mm:ss}\n" +
                             $"🔄 Status: {process.Status}\n" +
                             $"👥 Threads: {process.Process.Threads.Count}\n" +
                             $"🔗 Handles: {process.Process.HandleCount}";

                ProcessDetailsText.Text = details;
            }
            catch (Exception ex)
            {
                ProcessDetailsText.Text = $"Error loading process details: {ex.Message}";
            }
        }

        private void EndSelectedProcess_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is ProcessItem processItem)
            {
                try
                {
                    var result = MessageBox.Show(
                        $"Are you sure you want to end the process '{processItem.ProcessName}' (PID: {processItem.Process.Id})?",
                        "Confirm Process Termination",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        processItem.Process.Kill();
                        LoadProcesses();
                        MessageBox.Show("Process terminated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error terminating process: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RefreshProcesses_Click(object sender, RoutedEventArgs e)
        {
            LoadProcesses();
        }

        private void ShowPerformance_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Performance monitoring feature will be implemented in the next version.", 
                           "Feature Coming Soon", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RefreshProcesses()
        {
            LoadProcesses();
        }

        public void Dispose()
        {
            _updateTimer?.Stop();
        }
    }

    public class ProcessItem
    {
        public Process Process { get; set; }
        public string ProcessName { get; set; } = "";
        public string Info { get; set; } = "";
        public string Description { get; set; } = "";
        public double CpuUsage { get; set; }
        public long MemoryUsage { get; set; }
        public string Status { get; set; } = "";
    }
} 