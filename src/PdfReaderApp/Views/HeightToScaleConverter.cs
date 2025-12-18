using System;
using System.Globalization;
using System.Windows.Data;

namespace PdfReaderApp.Views;

public class HeightToScaleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double height)
        {
            // Default checkbox is ~13px, scale to fit field height
            return Math.Max(0.5, height / 13.0);
        }
        return 1.0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
