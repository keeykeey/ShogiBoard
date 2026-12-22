
using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ShogiBoard.Converters;

/// <summary>
/// Converts a Board Directory string  to its image.
/// </summary>
public class BoardDirToBitmapConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string dirPath || dirPath.Length < 1) return null;

        Uri uri = new($"avares://ShogiBoard/Assets/Img/Board/{dirPath}/board.png");
        Bitmap bitmap = new(AssetLoader.Open(uri));
        return bitmap;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
