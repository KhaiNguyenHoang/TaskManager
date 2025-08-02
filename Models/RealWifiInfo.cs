using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TaskManager.Models
{
    public class RealWifiInfo : INotifyPropertyChanged, IDisposable
    {
        private string _currentSSID = "";
        private string _signalStrength = "";
        private string _connectionType = "";
        private string _ipAddress = "";
        private string _macAddress = "";
        private double _downloadSpeed = 0.0;
        private double _uploadSpeed = 0.0;
        private int _signalQuality = 0;
        private bool _isConnected = false;
        private ObservableCollection<WifiDataPoint> _signalHistory;
        private ObservableCollection<WifiDataPoint> _speedHistory;
        private CancellationTokenSource _cancellationTokenSource;
        private bool _isDisposed = false;

        public RealWifiInfo()
        {
            _signalHistory = new ObservableCollection<WifiDataPoint>();
            _speedHistory = new ObservableCollection<WifiDataPoint>();
            _cancellationTokenSource = new CancellationTokenSource();
            StartMonitoring();
        }

        public string CurrentSSID
        {
            get => _currentSSID;
            set
            {
                _currentSSID = value;
                OnPropertyChanged();
            }
        }

        public string SignalStrength
        {
            get => _signalStrength;
            set
            {
                _signalStrength = value;
                OnPropertyChanged();
            }
        }

        public string ConnectionType
        {
            get => _connectionType;
            set
            {
                _connectionType = value;
                OnPropertyChanged();
            }
        }

        public string IpAddress
        {
            get => _ipAddress;
            set
            {
                _ipAddress = value;
                OnPropertyChanged();
            }
        }

        public string MacAddress
        {
            get => _macAddress;
            set
            {
                _macAddress = value;
                OnPropertyChanged();
            }
        }

        public double DownloadSpeed
        {
            get => _downloadSpeed;
            set
            {
                _downloadSpeed = value;
                OnPropertyChanged();
            }
        }

        public double UploadSpeed
        {
            get => _uploadSpeed;
            set
            {
                _uploadSpeed = value;
                OnPropertyChanged();
            }
        }

        public int SignalQuality
        {
            get => _signalQuality;
            set
            {
                _signalQuality = value;
                OnPropertyChanged();
            }
        }

        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                _isConnected = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<WifiDataPoint> SignalHistory
        {
            get => _signalHistory;
            set
            {
                _signalHistory = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<WifiDataPoint> SpeedHistory
        {
            get => _speedHistory;
            set
            {
                _speedHistory = value;
                OnPropertyChanged();
            }
        }

        private async void StartMonitoring()
        {
            try
            {
                while (!_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    UpdateWifiInfo();
                    // Increase delay to reduce lag - update every 5 seconds instead of 2
                    await Task.Delay(5000, _cancellationTokenSource.Token);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation, do nothing
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in WiFi monitoring: {ex.Message}");
            }
        }

        private void UpdateWifiInfo()
        {
            try
            {
                // Get real WiFi information using Windows Management Instrumentation
                var wifiInfo = GetRealWifiInformation();
                
                CurrentSSID = wifiInfo.SSID;
                SignalQuality = wifiInfo.SignalQuality;
                SignalStrength = $"{wifiInfo.SignalQuality}%";
                ConnectionType = wifiInfo.ConnectionType;
                IpAddress = wifiInfo.IpAddress;
                MacAddress = wifiInfo.MacAddress;
                IsConnected = wifiInfo.IsConnected;

                // Update speed information less frequently to reduce lag
                var speedInfo = GetNetworkSpeed();
                DownloadSpeed = speedInfo.DownloadSpeed;
                UploadSpeed = speedInfo.UploadSpeed;

                // Add data points for charts
                var now = DateTime.Now;
                SignalHistory.Add(new WifiDataPoint { Time = now, Value = SignalQuality });
                SpeedHistory.Add(new WifiDataPoint { Time = now, Value = DownloadSpeed });

                // Keep only last 30 data points for chart (reduced from 50 to improve performance)
                if (SignalHistory.Count > 30)
                {
                    SignalHistory.RemoveAt(0);
                }
                if (SpeedHistory.Count > 30)
                {
                    SpeedHistory.RemoveAt(0);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error updating WiFi info: {ex.Message}");
            }
        }

        private WifiNetworkInfo GetRealWifiInformation()
        {
            try
            {
                // Use netsh command to get real WiFi information
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "netsh",
                        Arguments = "wlan show interfaces",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                var wifiInfo = new WifiNetworkInfo();
                
                // Parse the output
                var lines = output.Split('\n');
                foreach (var line in lines)
                {
                    var trimmedLine = line.Trim();
                    if (trimmedLine.StartsWith("SSID"))
                    {
                        var ssid = trimmedLine.Split(':')[1].Trim();
                        wifiInfo.SSID = ssid;
                    }
                    else if (trimmedLine.StartsWith("Signal"))
                    {
                        var signal = trimmedLine.Split(':')[1].Trim();
                        if (signal.Contains("%"))
                        {
                            var percentage = signal.Replace("%", "").Trim();
                            if (int.TryParse(percentage, out int quality))
                            {
                                wifiInfo.SignalQuality = quality;
                            }
                        }
                    }
                    else if (trimmedLine.StartsWith("Radio type"))
                    {
                        var radioType = trimmedLine.Split(':')[1].Trim();
                        wifiInfo.ConnectionType = radioType;
                    }
                }

                // Get IP address
                wifiInfo.IpAddress = GetLocalIpAddress();
                wifiInfo.MacAddress = GetMacAddress();
                wifiInfo.IsConnected = !string.IsNullOrEmpty(wifiInfo.SSID);

                return wifiInfo;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting real WiFi info: {ex.Message}");
                return new WifiNetworkInfo
                {
                    SSID = "Unknown",
                    SignalQuality = 0,
                    ConnectionType = "Unknown",
                    IpAddress = "Unknown",
                    MacAddress = "Unknown",
                    IsConnected = false
                };
            }
        }

        private string GetLocalIpAddress()
        {
            try
            {
                var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        return ip.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting IP address: {ex.Message}");
            }
            return "Unknown";
        }

        private string GetMacAddress()
        {
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                var wifiNic = nics.FirstOrDefault(nic => 
                    nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && 
                    nic.OperationalStatus == OperationalStatus.Up);
                
                if (wifiNic != null)
                {
                    return wifiNic.GetPhysicalAddress().ToString();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting MAC address: {ex.Message}");
            }
            return "Unknown";
        }

        private NetworkSpeedInfo GetNetworkSpeed()
        {
            try
            {
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                var wifiNic = nics.FirstOrDefault(nic => 
                    nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && 
                    nic.OperationalStatus == OperationalStatus.Up);

                if (wifiNic != null)
                {
                    var stats = wifiNic.GetIPv4Statistics();
                    
                    // Calculate speed in MB/s (simplified calculation)
                    // In a real implementation, you'd track bytes over time
                    var downloadSpeed = (stats.BytesReceived / 1024.0 / 1024.0) / 60.0; // MB per minute
                    var uploadSpeed = (stats.BytesSent / 1024.0 / 1024.0) / 60.0; // MB per minute
                    
                    return new NetworkSpeedInfo
                    {
                        DownloadSpeed = Math.Max(0, downloadSpeed),
                        UploadSpeed = Math.Max(0, uploadSpeed)
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting network speed: {ex.Message}");
            }

            return new NetworkSpeedInfo { DownloadSpeed = 0, UploadSpeed = 0 };
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource?.Dispose();
                _isDisposed = true;
            }
        }
    }

    public class WifiDataPoint
    {
        public DateTime Time { get; set; }
        public double Value { get; set; }
    }

    public class WifiNetworkInfo
    {
        public string SSID { get; set; } = "";
        public int SignalQuality { get; set; }
        public string ConnectionType { get; set; } = "";
        public string IpAddress { get; set; } = "";
        public string MacAddress { get; set; } = "";
        public bool IsConnected { get; set; }
    }

    public class NetworkSpeedInfo
    {
        public double DownloadSpeed { get; set; }
        public double UploadSpeed { get; set; }
    }
} 