using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Management;

namespace TaskManager.Views
{
    public partial class DashboardView : UserControl
    {
        private DispatcherTimer _updateTimer;
        private List<double> _cpuHistory = new List<double>();
        private List<double> _memoryHistory = new List<double>();
        private List<double> _networkHistory = new List<double>();
        private List<double> _diskHistory = new List<double>();
        private PerformanceCounter _cpuCounter;
        private const int MAX_DATA_POINTS = 50;

        public DashboardView()
        {
            InitializeComponent();
            InitializePerformanceCounters();
            InitializeTimer();
            UpdateDashboard();
        }

        private void InitializePerformanceCounters()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing performance counters: {ex.Message}");
            }
        }

        private void InitializeTimer()
        {
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(1);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateDashboard();
        }

        private void UpdateDashboard()
        {
            try
            {
                // Update CPU usage
                double cpuUsage = GetCpuUsage();
                _cpuHistory.Add(cpuUsage);
                if (_cpuHistory.Count > MAX_DATA_POINTS) _cpuHistory.RemoveAt(0);
                UpdateCpuChart();
                CpuUsageText.Text = $"{cpuUsage:F1}%";

                // Update Memory usage
                double memoryUsage = GetMemoryUsage();
                _memoryHistory.Add(memoryUsage);
                if (_memoryHistory.Count > MAX_DATA_POINTS) _memoryHistory.RemoveAt(0);
                UpdateMemoryChart();
                MemoryUsageText.Text = $"{memoryUsage:F1}%";

                // Update Network usage
                double networkUsage = GetNetworkUsage();
                _networkHistory.Add(networkUsage);
                if (_networkHistory.Count > MAX_DATA_POINTS) _networkHistory.RemoveAt(0);
                UpdateNetworkChart();

                // Update Disk usage
                double diskUsage = GetDiskUsage();
                _diskHistory.Add(diskUsage);
                if (_diskHistory.Count > MAX_DATA_POINTS) _diskHistory.RemoveAt(0);
                UpdateDiskChart();
                DiskUsageText.Text = $"{diskUsage:F1}%";

                // Update System Health Score
                UpdateSystemHealthScore();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dashboard update error: {ex.Message}");
            }
        }

        private double GetCpuUsage()
        {
            try
            {
                return _cpuCounter?.NextValue() ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        private double GetMemoryUsage()
        {
            try
            {
                var computerInfo = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");
                var results = computerInfo.Get();
                
                foreach (ManagementObject result in results)
                {
                    var totalMemory = Convert.ToDouble(result["TotalVisibleMemorySize"]);
                    var freeMemory = Convert.ToDouble(result["FreePhysicalMemory"]);
                    var usedMemory = totalMemory - freeMemory;
                    return (usedMemory / totalMemory) * 100;
                }
                
                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private double GetNetworkUsage()
        {
            try
            {
                // Simulate network usage for demo
                var random = new Random();
                return random.Next(10, 50);
            }
            catch
            {
                return 0;
            }
        }

        private double GetDiskUsage()
        {
            try
            {
                var drive = new System.IO.DriveInfo("C");
                var totalSize = drive.TotalSize;
                var freeSpace = drive.AvailableFreeSpace;
                return ((totalSize - freeSpace) / (double)totalSize) * 100;
            }
            catch
            {
                return 0;
            }
        }

        private void UpdateCpuChart()
        {
            CpuChart.Children.Clear();
            DrawLineChart(CpuChart, _cpuHistory, Colors.Blue, "CPU Usage");
        }

        private void UpdateMemoryChart()
        {
            MemoryChart.Children.Clear();
            DrawLineChart(MemoryChart, _memoryHistory, Colors.Orange, "Memory Usage");
        }

        private void UpdateNetworkChart()
        {
            NetworkChart.Children.Clear();
            DrawLineChart(NetworkChart, _networkHistory, Colors.Green, "Network Usage");
            
            // Update network speed text
            var downloadSpeed = _networkHistory.Count > 0 ? _networkHistory[_networkHistory.Count - 1] : 0;
            var uploadSpeed = downloadSpeed * 0.3; // Simulate upload speed
            DownloadText.Text = $"↓ {downloadSpeed:F1} MB/s";
            UploadText.Text = $"↑ {uploadSpeed:F1} MB/s";
        }

        private void UpdateDiskChart()
        {
            DiskChart.Children.Clear();
            DrawLineChart(DiskChart, _diskHistory, Colors.Purple, "Disk Usage");
        }

        private void DrawLineChart(Canvas canvas, List<double> data, Color color, string title)
        {
            if (data.Count < 2) return;

            var width = canvas.ActualWidth;
            var height = canvas.ActualHeight;
            var maxValue = data.Max();
            var minValue = data.Min();

            var polyline = new Polyline
            {
                Stroke = new SolidColorBrush(color),
                StrokeThickness = 2,
                Points = new PointCollection()
            };

            for (int i = 0; i < data.Count; i++)
            {
                var x = (i / (double)(data.Count - 1)) * width;
                var normalizedValue = maxValue > minValue ? (data[i] - minValue) / (maxValue - minValue) : 0.5;
                var y = height - (normalizedValue * height);
                polyline.Points.Add(new Point(x, y));
            }

            canvas.Children.Add(polyline);

            // Add title
            var titleText = new TextBlock
            {
                Text = title,
                FontSize = 10,
                Foreground = new SolidColorBrush(Colors.Gray),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(5, 5, 0, 0)
            };
            canvas.Children.Add(titleText);
        }

        private void UpdateSystemHealthScore()
        {
            try
            {
                var cpuScore = Math.Max(0, 100 - GetCpuUsage());
                var memoryScore = Math.Max(0, 100 - GetMemoryUsage());
                var diskScore = Math.Max(0, 100 - GetDiskUsage());
                var networkScore = 85; // Simulated good network score

                var overallScore = (cpuScore + memoryScore + diskScore + networkScore) / 4;
                var healthScore = Math.Round(overallScore);

                HealthScoreCircle.Text = healthScore.ToString();
                HealthScoreText.Text = $"Overall System Health: {healthScore}/100";

                // Update health details
                var details = $"CPU: {cpuScore:F0}/100 | Memory: {memoryScore:F0}/100 | Disk: {diskScore:F0}/100 | Network: {networkScore}/100";
                HealthDetailsText.Text = details;

                // Update health circle color
                var healthBorder = HealthScoreCircle.Parent as Border;
                if (healthBorder != null)
                {
                    if (healthScore >= 80)
                        healthBorder.Background = new SolidColorBrush(Colors.Green);
                    else if (healthScore >= 60)
                        healthBorder.Background = new SolidColorBrush(Colors.Orange);
                    else
                        healthBorder.Background = new SolidColorBrush(Colors.Red);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Health score update error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _updateTimer?.Stop();
            _cpuCounter?.Dispose();
        }
    }
} 