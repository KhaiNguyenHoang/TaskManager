using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TaskManager.Models
{
    public class SystemInformation : INotifyPropertyChanged
    {
        private string _osName;
        private string _osVersion;
        private string _computerName;
        private string _processor;
        private int _processorCores;
        private long _totalRam;
        private long _availableRam;
        private string _gpu;
        private string _diskSpace;
        private DateTime _bootTime;

        public string OsName
        {
            get => _osName;
            set
            {
                _osName = value;
                OnPropertyChanged();
            }
        }

        public string OsVersion
        {
            get => _osVersion;
            set
            {
                _osVersion = value;
                OnPropertyChanged();
            }
        }

        public string ComputerName
        {
            get => _computerName;
            set
            {
                _computerName = value;
                OnPropertyChanged();
            }
        }

        public string Processor
        {
            get => _processor;
            set
            {
                _processor = value;
                OnPropertyChanged();
            }
        }

        public int ProcessorCores
        {
            get => _processorCores;
            set
            {
                _processorCores = value;
                OnPropertyChanged();
            }
        }

        public long TotalRam
        {
            get => _totalRam;
            set
            {
                _totalRam = value;
                OnPropertyChanged();
            }
        }

        public long AvailableRam
        {
            get => _availableRam;
            set
            {
                _availableRam = value;
                OnPropertyChanged();
            }
        }

        public string Gpu
        {
            get => _gpu;
            set
            {
                _gpu = value;
                OnPropertyChanged();
            }
        }

        public string DiskSpace
        {
            get => _diskSpace;
            set
            {
                _diskSpace = value;
                OnPropertyChanged();
            }
        }

        public DateTime BootTime
        {
            get => _bootTime;
            set
            {
                _bootTime = value;
                OnPropertyChanged();
            }
        }

        public string FormattedTotalRam => $"{TotalRam / 1024 / 1024 / 1024:F1} GB";
        public string FormattedAvailableRam => $"{AvailableRam / 1024 / 1024 / 1024:F1} GB";
        public string FormattedRamUsage => $"{((double)(TotalRam - AvailableRam) / TotalRam * 100):F1}%";
        public string Uptime => (DateTime.Now - BootTime).ToString(@"dd\.hh\:mm\:ss");

        public void RefreshSystemInfo()
        {
            try
            {
                // Get OS information
                OsName = Environment.OSVersion.Platform.ToString();
                OsVersion = Environment.OSVersion.Version.ToString();
                ComputerName = Environment.MachineName;

                // Get processor information
                Processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "Unknown";
                ProcessorCores = Environment.ProcessorCount;

                // Get memory information
                var memoryInfo = GC.GetGCMemoryInfo();
                TotalRam = GC.GetTotalMemory(false);
                AvailableRam = memoryInfo.TotalAvailableMemoryBytes;

                // Get boot time
                BootTime = DateTime.Now.AddMilliseconds(-Environment.TickCount64);

                // Get GPU and disk info (simplified)
                Gpu = "Integrated Graphics";
                DiskSpace = "1TB Available";
            }
            catch (Exception)
            {
                // Handle errors gracefully
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
} 