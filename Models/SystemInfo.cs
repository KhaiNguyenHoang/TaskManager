using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace TaskManager.Models
{
    public class SystemInfo
    {
        private static PerformanceCounter _cpuCounter;
        private static long _lastCpuTime;
        private static long _lastSystemTime;

        static SystemInfo()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _cpuCounter.NextValue(); // First call to initialize
            }
            catch (Exception)
            {
                // Performance counter might not be available
                _cpuCounter = null;
            }
        }

        public static double GetCpuUsage()
        {
            try
            {
                if (_cpuCounter != null)
                {
                    return Math.Round(_cpuCounter.NextValue(), 1);
                }
                else
                {
                    // Fallback method using Process.TotalProcessorTime
                    var process = Process.GetCurrentProcess();
                    var currentCpuTime = process.TotalProcessorTime.Ticks;
                    var currentSystemTime = DateTime.UtcNow.Ticks;

                    if (_lastCpuTime != 0 && _lastSystemTime != 0)
                    {
                        var cpuUsage = (double)(currentCpuTime - _lastCpuTime) / (currentSystemTime - _lastSystemTime) * 100;
                        cpuUsage = Math.Round(cpuUsage, 1);
                        return cpuUsage;
                    }

                    _lastCpuTime = currentCpuTime;
                    _lastSystemTime = currentSystemTime;
                    return 0.0;
                }
            }
            catch (Exception)
            {
                return 0.0;
            }
        }

        public static long GetTotalMemory()
        {
            try
            {
                return GC.GetTotalMemory(false) / 1024 / 1024; // MB
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static bool IsNetworkAvailable()
        {
            try
            {
                return NetworkInterface.GetIsNetworkAvailable();
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string GetNetworkStatus()
        {
            try
            {
                if (IsNetworkAvailable())
                {
                    var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                    foreach (var ni in interfaces)
                    {
                        if (ni.OperationalStatus == OperationalStatus.Up && 
                            (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet || 
                             ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
                        {
                            return "Connected";
                        }
                    }
                    return "No Internet";
                }
                return "Disconnected";
            }
            catch (Exception)
            {
                return "Unknown";
            }
        }

        public static string GetWifiSSID()
        {
            try
            {
                var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (var ni in interfaces)
                {
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && 
                        ni.OperationalStatus == OperationalStatus.Up)
                    {
                        // This is a simplified approach - in a real app you'd use WMI or native APIs
                        return ni.Name;
                    }
                }
                return "Not Connected";
            }
            catch (Exception)
            {
                return "Unknown";
            }
        }

        public static void Dispose()
        {
            _cpuCounter?.Dispose();
        }
    }
} 