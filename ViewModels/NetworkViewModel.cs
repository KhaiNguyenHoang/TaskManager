using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using TaskManager.Models;

namespace TaskManager.ViewModels
{
    public class NetworkViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<NetworkInfo> _networkInterfaces;
        private NetworkInfo _selectedInterface;
        private DispatcherTimer _updateTimer;
        private string _overallStatus;
        private long _totalBytesSent;
        private long _totalBytesReceived;

        public ObservableCollection<NetworkInfo> NetworkInterfaces
        {
            get => _networkInterfaces;
            set
            {
                _networkInterfaces = value;
                OnPropertyChanged();
            }
        }

        public NetworkInfo SelectedInterface
        {
            get => _selectedInterface;
            set
            {
                _selectedInterface = value;
                OnPropertyChanged();
            }
        }

        public string OverallStatus
        {
            get => _overallStatus;
            set
            {
                _overallStatus = value;
                OnPropertyChanged();
            }
        }

        public long TotalBytesSent
        {
            get => _totalBytesSent;
            set
            {
                _totalBytesSent = value;
                OnPropertyChanged();
            }
        }

        public long TotalBytesReceived
        {
            get => _totalBytesReceived;
            set
            {
                _totalBytesReceived = value;
                OnPropertyChanged();
            }
        }

        public string FormattedTotalBytesSent => FormatBytes(TotalBytesSent);
        public string FormattedTotalBytesReceived => FormatBytes(TotalBytesReceived);

        public ICommand RefreshNetworkCommand { get; }

        public NetworkViewModel()
        {
            NetworkInterfaces = new ObservableCollection<NetworkInfo>();
            RefreshNetworkCommand = new RelayCommand(RefreshNetworkInterfaces);

            // Set up timer to update network information every 3 seconds
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(3);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();

            // Initial load
            RefreshNetworkInterfaces();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateNetworkInfo();
        }

        private void RefreshNetworkInterfaces()
        {
            try
            {
                NetworkInterfaces.Clear();
                var interfaces = NetworkInterface.GetAllNetworkInterfaces();

                foreach (var ni in interfaces)
                {
                    var networkInfo = new NetworkInfo
                    {
                        Name = ni.Name,
                        Description = ni.Description,
                        Status = ni.OperationalStatus.ToString(),
                        Type = ni.NetworkInterfaceType.ToString(),
                        MacAddress = ni.GetPhysicalAddress().ToString()
                    };

                    // Get IP address
                    var ipProps = ni.GetIPProperties();
                    var ipAddress = ipProps.UnicastAddresses
                        .FirstOrDefault(addr => addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                    networkInfo.IpAddress = ipAddress?.Address.ToString() ?? "N/A";

                    // Get statistics
                    var stats = ni.GetIPv4Statistics();
                    networkInfo.BytesSent = stats.BytesSent;
                    networkInfo.BytesReceived = stats.BytesReceived;

                    NetworkInterfaces.Add(networkInfo);
                }

                UpdateOverallStats();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refreshing network interfaces: {ex.Message}");
            }
        }

        private void UpdateNetworkInfo()
        {
            try
            {
                foreach (var networkInfo in NetworkInterfaces)
                {
                    var ni = NetworkInterface.GetAllNetworkInterfaces()
                        .FirstOrDefault(x => x.Name == networkInfo.Name);

                    if (ni != null)
                    {
                        networkInfo.Status = ni.OperationalStatus.ToString();
                        var stats = ni.GetIPv4Statistics();
                        networkInfo.BytesSent = stats.BytesSent;
                        networkInfo.BytesReceived = stats.BytesReceived;
                    }
                }

                UpdateOverallStats();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating network info: {ex.Message}");
            }
        }

        private void UpdateOverallStats()
        {
            TotalBytesSent = NetworkInterfaces.Sum(ni => ni.BytesSent);
            TotalBytesReceived = NetworkInterfaces.Sum(ni => ni.BytesReceived);

            var activeInterfaces = NetworkInterfaces.Count(ni => ni.Status == "Up");
            if (activeInterfaces > 0)
            {
                OverallStatus = $"Connected ({activeInterfaces} interfaces)";
            }
            else
            {
                OverallStatus = "Disconnected";
            }
        }

        private string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number /= 1024;
                counter++;
            }
            return $"{number:n1} {suffixes[counter]}";
        }

        public void Dispose()
        {
            _updateTimer?.Stop();
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
} 