using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace HCI_2025_Project_Template.Converters;

public class PageNumberToBackgroundConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 2 && values[0] is int pageNumber && values[1] is int currentPage)
        {
            if (pageNumber == currentPage)
            {
                return Application.Current.TryFindResource("PrimaryHueMidBrush") as Brush
                    ?? new SolidColorBrush(Color.FromRgb(33, 150, 243));
            }
        }
        return Brushes.Transparent;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class PageNumberToForegroundConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 2 && values[0] is int pageNumber && values[1] is int currentPage)
        {
            if (pageNumber == currentPage)
            {
                return Brushes.White;
            }
        }
        return Application.Current.TryFindResource("MaterialDesignBody") as Brush
            ?? new SolidColorBrush(Colors.Black);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
