using System.Globalization;

namespace MoneyTrackApp.Converters;

public class BoolToColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isTrue = value is true;
        var parts = parameter?.ToString()?.Split('|') ?? new[] { "#10B981", "#EF4444" };
        var trueColor = Color.FromArgb(parts.ElementAtOrDefault(0) ?? "#10B981");
        var falseColor = Color.FromArgb(parts.ElementAtOrDefault(1) ?? "#EF4444");
        return isTrue ? trueColor : falseColor;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class InverseBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}

public class ProgressToWidthConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ratio = value switch
        {
            double d => d,
            float f => f,
            decimal m => (double)m,
            _ => 0d
        };
        var max = 200d;
        if (parameter is not null && double.TryParse(parameter.ToString(), out var parsed))
            max = parsed;
        return Math.Clamp(ratio, 0, 1) * max;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
