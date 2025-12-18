using System;
using System.Globalization;
using System.Windows.Data;

namespace PdfReaderApp.Views;

public class HeightToFontSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double height)
        {
            // Font size is approximately 60-70% of field height for good fit
            return Math.Max(8, height * 0.65);
        }
        return 12.0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
