using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using TaskManager.Models;

namespace TaskManager.ViewModels
{
    public class SystemInfoViewModel : INotifyPropertyChanged
    {
        private SystemInformation _systemInfo;
        private DispatcherTimer _updateTimer;

        public SystemInformation SystemInfo
        {
            get => _systemInfo;
            set
            {
                _systemInfo = value;
                OnPropertyChanged();
            }
        }

        public ICommand RefreshSystemInfoCommand { get; }

        public SystemInfoViewModel()
        {
            SystemInfo = new SystemInformation();
            RefreshSystemInfoCommand = new RelayCommand(RefreshSystemInfo);

            // Set up timer to update system information every 5 seconds
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(5);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();

            // Initial load
            RefreshSystemInfo();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateSystemInfo();
        }

        private void RefreshSystemInfo()
        {
            try
            {
                SystemInfo.RefreshSystemInfo();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refreshing system info: {ex.Message}");
            }
        }

        private void UpdateSystemInfo()
        {
            try
            {
                // Update memory info
                var memoryInfo = GC.GetGCMemoryInfo();
                SystemInfo.TotalRam = GC.GetTotalMemory(false);
                SystemInfo.AvailableRam = memoryInfo.TotalAvailableMemoryBytes;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating system info: {ex.Message}");
            }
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