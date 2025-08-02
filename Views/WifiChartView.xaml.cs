using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TaskManager.Models;
using System.Linq; // Added for Max()

namespace TaskManager.Views
{
    public partial class WifiChartView : UserControl
    {
        private RealWifiInfo _wifiInfo;
        private System.Windows.Threading.DispatcherTimer _chartTimer;

        public WifiChartView()
        {
            InitializeComponent();
            InitializeWifiInfo();
            SetupChartTimer();
        }

        private void InitializeWifiInfo()
        {
            _wifiInfo = new RealWifiInfo();
            DataContext = _wifiInfo;

            // Subscribe to property changes for real-time updates
            _wifiInfo.PropertyChanged += WifiInfo_PropertyChanged;
        }

        private void SetupChartTimer()
        {
            _chartTimer = new System.Windows.Threading.DispatcherTimer();
            _chartTimer.Interval = TimeSpan.FromSeconds(5); // Increased from 2 to 5 seconds to reduce lag
            _chartTimer.Tick += ChartTimer_Tick;
            _chartTimer.Start();
        }

        private void WifiInfo_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            // Update charts when data changes
            if (e.PropertyName == nameof(RealWifiInfo.SignalHistory) || 
                e.PropertyName == nameof(RealWifiInfo.SpeedHistory))
            {
                UpdateCharts();
            }
        }

        private void ChartTimer_Tick(object sender, EventArgs e)
        {
            UpdateCharts();
        }

        private void UpdateCharts()
        {
            DrawSignalChart();
            DrawSpeedChart();
        }

        private void DrawSignalChart()
        {
            SignalChart.Children.Clear();

            if (_wifiInfo.SignalHistory.Count < 2) return;

            var canvas = SignalChart;
            var width = canvas.ActualWidth;
            var height = canvas.ActualHeight;

            if (width <= 0 || height <= 0) return;

            // Draw grid lines
            DrawGridLines(canvas, width, height, 100, "Signal %");

            // Create polyline for signal strength
            var polyline = new Polyline
            {
                Stroke = new SolidColorBrush(Color.FromRgb(25, 118, 210)), // Primary blue
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(30, 25, 118, 210)) // Light blue fill
            };

            var points = new PointCollection();
            var maxValue = 100.0; // Signal strength is percentage
            var minValue = 0.0;

            for (int i = 0; i < _wifiInfo.SignalHistory.Count; i++)
            {
                var dataPoint = _wifiInfo.SignalHistory[i];
                var x = (i / (double)(_wifiInfo.SignalHistory.Count - 1)) * (width - 40) + 20;
                var y = height - 20 - ((dataPoint.Value - minValue) / (maxValue - minValue)) * (height - 40);
                points.Add(new Point(x, y));
            }

            polyline.Points = points;
            canvas.Children.Add(polyline);

            // Add data points
            for (int i = 0; i < _wifiInfo.SignalHistory.Count; i++)
            {
                var dataPoint = _wifiInfo.SignalHistory[i];
                var x = (i / (double)(_wifiInfo.SignalHistory.Count - 1)) * (width - 40) + 20;
                var y = height - 20 - ((dataPoint.Value - minValue) / (maxValue - minValue)) * (height - 40);

                var ellipse = new Ellipse
                {
                    Width = 4,
                    Height = 4,
                    Fill = new SolidColorBrush(Color.FromRgb(25, 118, 210)),
                    Margin = new Thickness(x - 2, y - 2, 0, 0)
                };
                canvas.Children.Add(ellipse);
            }
        }

        private void DrawSpeedChart()
        {
            SpeedChart.Children.Clear();

            if (_wifiInfo.SpeedHistory.Count < 2) return;

            var canvas = SpeedChart;
            var width = canvas.ActualWidth;
            var height = canvas.ActualHeight;

            if (width <= 0 || height <= 0) return;

            // Find max speed value for scaling
            var maxSpeed = _wifiInfo.SpeedHistory.Max(dp => dp.Value);
            var maxValue = Math.Max(maxSpeed * 1.2, 1.0); // Add 20% padding
            var minValue = 0.0;

            // Draw grid lines
            DrawGridLines(canvas, width, height, maxValue, "MB/min");

            // Create polyline for download speed
            var downloadPolyline = new Polyline
            {
                Stroke = new SolidColorBrush(Color.FromRgb(76, 175, 80)), // Green for download
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(30, 76, 175, 80))
            };

            var downloadPoints = new PointCollection();
            for (int i = 0; i < _wifiInfo.SpeedHistory.Count; i++)
            {
                var dataPoint = _wifiInfo.SpeedHistory[i];
                var x = (i / (double)(_wifiInfo.SpeedHistory.Count - 1)) * (width - 40) + 20;
                var y = height - 20 - ((dataPoint.Value - minValue) / (maxValue - minValue)) * (height - 40);
                downloadPoints.Add(new Point(x, y));
            }

            downloadPolyline.Points = downloadPoints;
            canvas.Children.Add(downloadPolyline);

            // Add data points
            for (int i = 0; i < _wifiInfo.SpeedHistory.Count; i++)
            {
                var dataPoint = _wifiInfo.SpeedHistory[i];
                var x = (i / (double)(_wifiInfo.SpeedHistory.Count - 1)) * (width - 40) + 20;
                var y = height - 20 - ((dataPoint.Value - minValue) / (maxValue - minValue)) * (height - 40);

                var ellipse = new Ellipse
                {
                    Width = 4,
                    Height = 4,
                    Fill = new SolidColorBrush(Color.FromRgb(76, 175, 80)),
                    Margin = new Thickness(x - 2, y - 2, 0, 0)
                };
                canvas.Children.Add(ellipse);
            }
        }

        private void DrawGridLines(Canvas canvas, double width, double height, double maxValue, string unit)
        {
            // Horizontal grid lines
            for (int i = 0; i <= 5; i++)
            {
                var y = height - 20 - (i / 5.0) * (height - 40);
                var value = (i / 5.0) * maxValue;

                var line = new Line
                {
                    X1 = 20,
                    Y1 = y,
                    X2 = width - 20,
                    Y2 = y,
                    Stroke = new SolidColorBrush(Color.FromRgb(224, 224, 224)),
                    StrokeThickness = 1
                };
                canvas.Children.Add(line);

                // Value label
                var label = new TextBlock
                {
                    Text = $"{value:F1}",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(Color.FromRgb(117, 117, 117)),
                    Margin = new Thickness(5, y - 8, 0, 0)
                };
                canvas.Children.Add(label);
            }

            // Vertical grid lines (time markers)
            for (int i = 0; i <= 4; i++)
            {
                var x = 20 + (i / 4.0) * (width - 40);
                var line = new Line
                {
                    X1 = x,
                    Y1 = 20,
                    X2 = x,
                    Y2 = height - 20,
                    Stroke = new SolidColorBrush(Color.FromRgb(224, 224, 224)),
                    StrokeThickness = 1
                };
                canvas.Children.Add(line);
            }

            // Unit label
            var unitLabel = new TextBlock
            {
                Text = unit,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(117, 117, 117)),
                Margin = new Thickness(5, 5, 0, 0)
            };
            canvas.Children.Add(unitLabel);
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            UpdateCharts();
        }

        public void Dispose()
        {
            _chartTimer?.Stop();
            _wifiInfo?.Dispose();
        }

        // Boolean to Status Converter
        public class BoolToStatusConverter : System.Windows.Data.IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                if (value is bool isConnected)
                {
                    if (parameter != null && parameter.ToString() == "Color")
                    {
                        return isConnected ? 
                            new SolidColorBrush(Color.FromRgb(76, 175, 80)) : // Green for connected
                            new SolidColorBrush(Color.FromRgb(244, 67, 54));  // Red for disconnected
                    }
                    return isConnected ? "Connected" : "Disconnected";
                }
                return "Unknown";
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }
    }
} 