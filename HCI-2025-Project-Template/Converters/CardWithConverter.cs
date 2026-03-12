using System.Globalization;
using System.Windows.Data;

namespace HCI_2025_Project_Template.Converters;

public class CardWidthConverter : IValueConverter
{
    public object Convert(object value, Type targetType,
        object parameter, CultureInfo culture)
    {
        if (value is double totalWidth)
        {
            // broj kolona
            int columns = 4;

            if (totalWidth < 600)
                columns = 1;
            else if (totalWidth < 900)
                columns = 2;
            else if (totalWidth < 1200)
                columns = 3;

            // margin correction
            return (totalWidth / columns) - 20;
        }

        return 250;
    }

    public object ConvertBack(object value, Type targetType,
        object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}