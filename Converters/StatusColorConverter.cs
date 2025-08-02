using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace TaskManager
{
    public class StatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string status)
            {
                return status switch
                {
                    "Running" => new SolidColorBrush(Color.FromRgb(76, 175, 80)), // Green
                    "Not Responding" => new SolidColorBrush(Color.FromRgb(255, 152, 0)), // Orange
                    "Terminated" => new SolidColorBrush(Color.FromRgb(244, 67, 54)), // Red
                    _ => new SolidColorBrush(Color.FromRgb(158, 158, 158)) // Gray
                };
            }
            return new SolidColorBrush(Color.FromRgb(158, 158, 158)); // Default gray
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
} 