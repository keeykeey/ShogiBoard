using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ShogiBoard.Converters;

public class PieceToBitmapConverter : IMultiValueConverter
{
    private static readonly Dictionary<(string, string), Bitmap> Cache = [];

    private static readonly Dictionary<char, string> Names = new()
    {
        ['P'] = "pawn",
        ['L'] = "lance",
        ['N'] = "knight",
        ['S'] = "silver",
        ['G'] = "gold",
        ['B'] = "bishop",
        ['R'] = "rook",
        ['K'] = "king",
    };

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2 || values[0] is not string piece || values[1] is not string dir) return null;
        if (piece.Length is < 1 or > 2) return null;
        if (piece.Length == 2 && !piece[0].Equals('+')) return null;

        if (Cache.TryGetValue((dir, piece), out Bitmap? cached)) return cached;

        int charIndex = piece.Length - 1;
        char c = piece[charIndex];
        if (!Names.TryGetValue(char.ToUpperInvariant(c), out string? name)) return null;
        string side = char.IsUpper(c) ? "black" : "white";
        string promote = charIndex == 0 ? "" : "_prom";

        Uri uri = new($"avares://ShogiBoard/Assets/Img/Piece/{dir}/{side}{promote}_{name}.png");
        Bitmap bitmap = new(AssetLoader.Open(uri));
        Cache[(dir, piece)] = bitmap;
        return bitmap;
    }
}