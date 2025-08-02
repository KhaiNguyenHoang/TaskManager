using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.VisualBasic;
using TaskManager.Models;
using TaskManager.Views;

namespace TaskManager
{
    public class ProcessItem
    {
        public Process Process { get; set; } = null!;
        public string ProcessName => Process?.ProcessName ?? "Unknown";
        public string Info
        {
            get
            {
                if (Process == null) return "";
                try
                {
                    return $"PID: {Process.Id} | Memory: {Process.WorkingSet64 / 1024 / 1024} MB";
                }
                catch
                {
                    return $"PID: {Process.Id} | Memory: Access Denied";
                }
            }
        }
    }

    public partial class MainWindow : Window
    {
        private List<Process> _processes = new List<Process>();
        private List<ProcessItem> _processItems = new List<ProcessItem>();
        private DispatcherTimer? _updateTimer;
        private List<WifiNetwork> _wifiNetworks = new List<WifiNetwork>();

        public MainWindow()
        {
            try
            {
                InitializeComponent();
                System.Diagnostics.Debug.WriteLine("MainWindow initialized successfully");
                
                LoadProcesses();
                InitializeTimer();
                UpdatePageInfo("System Overview", "Monitor and manage your system processes");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in MainWindow constructor: {ex}");
                MessageBox.Show($"Error initializing MainWindow: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitializeTimer()
        {
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(1);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();
        }

        private void UpdateTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                // Update system info every second
                UpdateSystemInfo();
                
                // Update WiFi networks every 10 seconds (reduced frequency to improve performance)
                if (DateTime.Now.Second % 10 == 0)
                {
                    LoadWifiNetworks();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Timer update error: {ex.Message}");
            }
        }

        private void UpdateSystemInfo()
        {
            try
            {
                var cpuUsage = GetCpuUsage();
                var totalMemory = GC.GetTotalMemory(false) / 1024 / 1024; // MB
                var availableMemory = GetAvailableMemory();
                var processCount = Process.GetProcesses().Length;
                
                var systemInfo = $"💻 System Information (Updated every 1s)\n\n" +
                                $"📊 CPU Usage: {cpuUsage:F1}%\n" +
                                $"💾 Total Memory: {totalMemory} MB\n" +
                                $"🔄 Available Memory: {availableMemory} MB\n" +
                                $"📋 Active Processes: {processCount}\n" +
                                $"⏰ Last Update: {DateTime.Now:HH:mm:ss}";
                
                ProcessDetailsText.Text = systemInfo;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating system info: {ex.Message}");
            }
        }

        private long GetAvailableMemory()
        {
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    var freePhysicalMemory = Convert.ToInt64(obj["FreePhysicalMemory"]) * 1024; // Convert KB to bytes
                    return freePhysicalMemory / 1024 / 1024; // Convert to MB
                }
                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private void LoadProcesses()
        {
            try
            {
                _processes = Process.GetProcesses().ToList();
                _processItems = _processes.Select(p => new ProcessItem { Process = p }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading processes: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdatePageInfo(string title, string description)
        {
            PageTitle.Text = title;
            PageDescription.Text = description;
        }

        private void HideAllPanels()
        {
            DashboardPanel.Visibility = Visibility.Collapsed;
            ProcessListPanel.Visibility = Visibility.Collapsed;
            RealWifiPanel.Visibility = Visibility.Collapsed;
            WifiSettingsPanel.Visibility = Visibility.Collapsed;
        }

        // Title Bar Methods
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                if (WindowState == WindowState.Maximized)
                    WindowState = WindowState.Normal;
                else
                    WindowState = WindowState.Maximized;
            }
            else
            {
                DragMove();
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
                WindowState = WindowState.Normal;
            else
                WindowState = WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                DashboardPanel.Visibility = Visibility.Visible;
                UpdatePageInfo("System Dashboard", "Real-time system monitoring and performance metrics");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error switching to Dashboard: {ex.Message}");
            }
        }

        private void ProcessManager_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                ProcessListPanel.Visibility = Visibility.Visible;
                
                LoadProcesses();
                ProcessListBox.ItemsSource = _processItems;
                ProcessDetailsText.Text = $"Total: {_processes.Count} processes";
                UpdatePageInfo("Process Manager", "Monitor and manage running processes");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error switching to Process Manager: {ex.Message}");
            }
        }

        private void Network_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                ProcessListPanel.Visibility = Visibility.Visible;
                
                var networkInfo = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                var networkList = string.Join("\n", networkInfo.Select(ni =>
                    $"🌐 {ni.Name} - {ni.NetworkInterfaceType} - {ni.OperationalStatus}"));

                ProcessListBox.ItemsSource = null;
                ProcessDetailsText.Text = $"🌐 Network Interfaces\n\n{networkList}";
                UpdatePageInfo("Network Monitor", "View network interface information");
            }
            catch (Exception ex)
            {
                ProcessDetailsText.Text = $"🌐 Network Error: {ex.Message}";
            }
        }

        private void SystemInfo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                ProcessListPanel.Visibility = Visibility.Visible;
                
                var osInfo = Environment.OSVersion;
                var machineName = Environment.MachineName;
                var processorCount = Environment.ProcessorCount;
                var memory = GC.GetTotalMemory(false) / 1024 / 1024;

                ProcessListBox.ItemsSource = null;
                ProcessDetailsText.Text = $"💻 System Information\n\n" +
                                        $"OS: {osInfo.Platform} {osInfo.Version}\n" +
                                        $"Computer: {machineName}\n" +
                                        $"Processors: {processorCount}\n" +
                                        $"Memory: {memory} MB";
                UpdatePageInfo("System Information", "View detailed system information");
            }
            catch (Exception ex)
            {
                ProcessDetailsText.Text = $"💻 System Info Error: {ex.Message}";
            }
        }

        private void ProcessListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (ProcessListBox.SelectedItem is ProcessItem selectedItem)
                {
                    var process = selectedItem.Process;
                    var details = $"📄 {process.ProcessName}\n\n" +
                                $"PID: {process.Id}\n" +
                                $"Memory: {process.WorkingSet64 / 1024 / 1024} MB\n";

                    try
                    {
                        details += $"CPU Time: {process.TotalProcessorTime.TotalMilliseconds:F0}ms\n";
                    }
                    catch
                    {
                        details += "CPU Time: Access Denied\n";
                    }

                    try
                    {
                        details += $"Start Time: {process.StartTime}\n";
                    }
                    catch
                    {
                        details += "Start Time: Access Denied\n";
                    }

                    try
                    {
                        details += $"Responding: {process.Responding}";
                    }
                    catch
                    {
                        details += "Responding: Access Denied";
                    }

                    ProcessDetailsText.Text = details;
                }
            }
            catch (Exception ex)
            {
                ProcessDetailsText.Text = $"Error loading process details: {ex.Message}";
            }
        }

        private void EndSelectedProcess_Click(object sender, RoutedEventArgs e)
        {
            if (ProcessListBox.SelectedItem is ProcessItem selectedItem)
            {
                try
                {
                    selectedItem.Process.Kill();
                    MessageBox.Show($"Process '{selectedItem.ProcessName}' (PID: {selectedItem.Process.Id}) ended successfully.",
                        "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    Refresh_Click(sender, e);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error ending process '{selectedItem.ProcessName}': {ex.Message}",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Please select a process to end.", "No Process Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadProcesses();
            ProcessListBox.ItemsSource = _processItems;
            ProcessDetailsText.Text = $"Total: {_processes.Count} processes";
        }

        private void EndProcess_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var processName = Microsoft.VisualBasic.Interaction.InputBox("Enter process name to end:", "End Process", "");
                if (!string.IsNullOrEmpty(processName))
                {
                    var processes = Process.GetProcessesByName(processName);
                    if (processes.Length > 0)
                    {
                        foreach (var process in processes)
                        {
                            process.Kill();
                        }
                        MessageBox.Show($"Ended {processes.Length} process(es) named '{processName}'",
                            "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        Refresh_Click(sender, e);
                    }
                    else
                    {
                        MessageBox.Show($"No process found with name '{processName}'.", "Not Found", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error ending process: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CpuUsage_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var cpuUsage = GetCpuUsage();
                LoadProcesses();
                var topProcesses = _processItems.OrderByDescending(p =>
                {
                    try { return p.Process.TotalProcessorTime.Ticks; }
                    catch { return 0; }
                }).Take(20).ToList();

                ProcessListBox.ItemsSource = topProcesses;
                ProcessDetailsText.Text = $"📊 CPU Usage: {cpuUsage:F1}%\n\nTop CPU Processes:\nTotal: {topProcesses.Count} processes shown";
                UpdatePageInfo("CPU Monitor", "Monitor CPU usage and top processes");
            }
            catch (Exception ex)
            {
                ProcessDetailsText.Text = $"📊 CPU Error: {ex.Message}";
            }
        }

        private double GetCpuUsage()
        {
            try
            {
                var startTime = DateTime.UtcNow;
                var startCpuUsage = Process.GetCurrentProcess().TotalProcessorTime;
                
                System.Threading.Thread.Sleep(1000);
                
                var endTime = DateTime.UtcNow;
                var endCpuUsage = Process.GetCurrentProcess().TotalProcessorTime;
                
                var cpuUsedMs = (endCpuUsage - startCpuUsage).TotalMilliseconds;
                var totalMsPassed = (endTime - startTime).TotalMilliseconds;
                
                return (cpuUsedMs / totalMsPassed) * 100;
            }
            catch
            {
                return 0.0;
            }
        }

        private void RealWifi_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                RealWifiPanel.Visibility = Visibility.Visible;
                UpdatePageInfo("WiFi Management", "Real-time WiFi monitoring and charts");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error switching to WiFi Management: {ex.Message}");
            }
        }

        private void WifiSettings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HideAllPanels();
                WifiSettingsPanel.Visibility = Visibility.Visible;
                LoadWifiNetworks();
                UpdatePageInfo("WiFi Settings", "Connect to available WiFi networks");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error switching to WiFi Settings: {ex.Message}");
            }
        }

        private void LoadWifiNetworks()
        {
            try
            {
                _wifiNetworks = WifiHelper.GetAvailableNetworks();
                WifiNetworksList.ItemsSource = _wifiNetworks;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading WiFi networks: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void WifiNetworksList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WifiNetworksList.SelectedItem is WifiNetwork selectedNetwork)
            {
                WifiSSIDBox.Text = selectedNetwork.SSID;
                WifiSecurityCombo.SelectedItem = WifiSecurityCombo.Items.Cast<ComboBoxItem>()
                    .FirstOrDefault(item => item.Content.ToString() == selectedNetwork.SecurityType);
            }
        }

        private async void ConnectWifi_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var ssid = WifiSSIDBox.Text;
                var password = WifiPasswordBox.Password;
                var security = WifiSecurityCombo.SelectedItem as ComboBoxItem;
                
                if (string.IsNullOrEmpty(ssid))
                {
                    MessageBox.Show("Please enter SSID", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Show connecting message
                var connectButton = sender as Button;
                var originalContent = connectButton?.Content;
                if (connectButton != null)
                {
                    connectButton.Content = "🔄 Connecting...";
                    connectButton.IsEnabled = false;
                }
                
                try
                {
                    var success = await WifiHelper.ConnectToNetwork(ssid, password, security?.Content?.ToString() ?? "");
                    
                    if (success)
                    {
                        MessageBox.Show($"Successfully connected to {ssid}!", "WiFi Connection", MessageBoxButton.OK, MessageBoxImage.Information);
                        WifiPasswordBox.Password = "";
                        LoadWifiNetworks(); // Refresh the list
                    }
                    else
                    {
                        MessageBox.Show($"Failed to connect to {ssid}. Please check your credentials.", "WiFi Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                finally
                {
                    // Restore button state
                    if (connectButton != null)
                    {
                        connectButton.Content = originalContent;
                        connectButton.IsEnabled = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error connecting to WiFi: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void DisconnectWifi_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var disconnectButton = sender as Button;
                var originalContent = disconnectButton?.Content;
                if (disconnectButton != null)
                {
                    disconnectButton.Content = "🔄 Disconnecting...";
                    disconnectButton.IsEnabled = false;
                }

                try
                {
                    var success = await WifiHelper.DisconnectFromNetwork();
                    
                    if (success)
                    {
                        MessageBox.Show("Successfully disconnected from WiFi!", "WiFi Disconnection", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadWifiNetworks(); // Refresh the list
                    }
                    else
                    {
                        MessageBox.Show("Failed to disconnect from WiFi.", "WiFi Disconnection", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                finally
                {
                    // Restore button state
                    if (disconnectButton != null)
                    {
                        disconnectButton.Content = originalContent;
                        disconnectButton.IsEnabled = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error disconnecting from WiFi: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
} 