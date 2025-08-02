using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace TaskManager.Models
{
    public class ProcessInfo : INotifyPropertyChanged
    {
        private Process _process;
        private string _name;
        private int _id;
        private double _cpuUsage;
        private long _memoryUsage;
        private string _status;
        private DateTime _startTime;
        private string _commandLine;

        public ProcessInfo(Process process)
        {
            _process = process;
            _name = "";
            _id = 0;
            _cpuUsage = 0.0;
            _memoryUsage = 0;
            _status = "";
            _startTime = DateTime.Now;
            _commandLine = "";
            UpdateInfo();
        }

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }

        public int Id
        {
            get => _id;
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        public double CpuUsage
        {
            get => _cpuUsage;
            set
            {
                _cpuUsage = value;
                OnPropertyChanged();
            }
        }

        public long MemoryUsage
        {
            get => _memoryUsage;
            set
            {
                _memoryUsage = value;
                OnPropertyChanged();
            }
        }

        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        public DateTime StartTime
        {
            get => _startTime;
            set
            {
                _startTime = value;
                OnPropertyChanged();
            }
        }

        public string CommandLine
        {
            get => _commandLine;
            set
            {
                _commandLine = value;
                OnPropertyChanged();
            }
        }

        public Process Process => _process;

        public void UpdateInfo()
        {
            try
            {
                Name = _process.ProcessName;
                Id = _process.Id;
                MemoryUsage = _process.WorkingSet64 / 1024 / 1024; // MB
                Status = _process.Responding ? "Running" : "Not Responding";
                StartTime = _process.StartTime;
                CpuUsage = 0.0; // Simplified for now
                
                // Get command line (requires elevated privileges on some systems)
                try
                {
                    CommandLine = _process.MainModule?.FileName ?? "N/A";
                }
                catch
                {
                    CommandLine = "Access Denied";
                }
            }
            catch (Exception)
            {
                // Process might have ended
                Status = "Terminated";
            }
        }

        public void Kill()
        {
            try
            {
                _process.Kill();
            }
            catch (Exception)
            {
                // Process might already be terminated
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
} 