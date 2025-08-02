using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using TaskManager.Models;

namespace TaskManager.ViewModels
{
    public class ProcessManagerViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<ProcessInfo> _processes;
        private ProcessInfo _selectedProcess;
        private string _searchText;
        private DispatcherTimer _updateTimer;
        private double _totalCpuUsage;
        private long _totalMemoryUsage;
        private int _totalProcesses;
        private string _networkStatus;
        private string _wifiSSID;

        public ObservableCollection<ProcessInfo> Processes
        {
            get => _processes;
            set
            {
                _processes = value;
                OnPropertyChanged();
            }
        }

        public ProcessInfo SelectedProcess
        {
            get => _selectedProcess;
            set
            {
                _selectedProcess = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanKillProcess));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                FilterProcesses();
            }
        }

        public double TotalCpuUsage
        {
            get => _totalCpuUsage;
            set
            {
                _totalCpuUsage = value;
                OnPropertyChanged();
            }
        }

        public long TotalMemoryUsage
        {
            get => _totalMemoryUsage;
            set
            {
                _totalMemoryUsage = value;
                OnPropertyChanged();
            }
        }

        public int TotalProcesses
        {
            get => _totalProcesses;
            set
            {
                _totalProcesses = value;
                OnPropertyChanged();
            }
        }

        public string NetworkStatus
        {
            get => _networkStatus;
            set
            {
                _networkStatus = value;
                OnPropertyChanged();
            }
        }

        public string WifiSSID
        {
            get => _wifiSSID;
            set
            {
                _wifiSSID = value;
                OnPropertyChanged();
            }
        }

        public bool CanKillProcess => SelectedProcess != null;

        public ICommand RefreshProcessesCommand { get; }
        public ICommand KillProcessCommand { get; }
        public ICommand EndTaskCommand { get; }

        public ProcessManagerViewModel()
        {
            Processes = new ObservableCollection<ProcessInfo>();
            RefreshProcessesCommand = new RelayCommand(RefreshProcesses);
            KillProcessCommand = new RelayCommand(KillSelectedProcess, () => CanKillProcess);
            EndTaskCommand = new RelayCommand(EndSelectedTask, () => CanKillProcess);

            // Set up timer to update process information every 2 seconds
            _updateTimer = new DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromSeconds(2);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();

            // Initial load
            RefreshProcesses();
        }

        private void UpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateProcessInfo();
        }

        private void RefreshProcesses()
        {
            try
            {
                Processes.Clear();
                var processes = Process.GetProcesses();
                
                foreach (var process in processes.OrderBy(p => p.ProcessName))
                {
                    try
                    {
                        var processInfo = new ProcessInfo(process);
                        Processes.Add(processInfo);
                    }
                    catch (Exception)
                    {
                        // Skip processes that can't be accessed
                    }
                }

                UpdateSystemInfo();
            }
            catch (Exception ex)
            {
                // Handle any errors
                System.Diagnostics.Debug.WriteLine($"Error refreshing processes: {ex.Message}");
            }
        }

        private void UpdateProcessInfo()
        {
            try
            {
                foreach (var processInfo in Processes.ToList())
                {
                    try
                    {
                        processInfo.UpdateInfo();
                    }
                    catch (Exception)
                    {
                        // Process might have ended, remove it
                        Processes.Remove(processInfo);
                    }
                }

                UpdateSystemInfo();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating process info: {ex.Message}");
            }
        }

        private void UpdateSystemInfo()
        {
            TotalProcesses = Processes.Count;
            TotalMemoryUsage = Processes.Sum(p => p.MemoryUsage);
            TotalCpuUsage = SystemInfo.GetCpuUsage();
        }

        private void FilterProcesses()
        {
            // This would implement filtering based on search text
            // For now, we'll just refresh the list
            RefreshProcesses();
        }

        private void KillSelectedProcess()
        {
            if (SelectedProcess != null)
            {
                try
                {
                    SelectedProcess.Kill();
                    Processes.Remove(SelectedProcess);
                    SelectedProcess = null;
                }
                catch (Exception ex)
                {
                    // Handle error (could show message box)
                    System.Diagnostics.Debug.WriteLine($"Error killing process: {ex.Message}");
                }
            }
        }

        private void EndSelectedTask()
        {
            KillSelectedProcess(); // Same as kill for now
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

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Action<object> _executeWithParameter;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public RelayCommand(Action<object> execute, Func<bool> canExecute = null)
        {
            _executeWithParameter = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute?.Invoke() ?? true;
        }

        public void Execute(object parameter)
        {
            if (_execute != null)
            {
                _execute();
            }
            else if (_executeWithParameter != null)
            {
                _executeWithParameter(parameter);
            }
        }
    }
} 