using System;
using System.Globalization;
using Avalonia.Data.Converters;
using ShogiBoard.Models;
using System.Collections.Generic;

namespace ShogiBoard.Converters;

public class UsiInfoToCandidateMoveConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is CandidateMove cm)
        {
            return cm.MoveText.ToString();
        }
        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class UsiInfoToScoreConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is CandidateMove cm && cm.Score is int s)
        {
            return $"{s}";
        }
        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class UsiInfoToSubsequentMoveConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is CandidateMove cm)
        {
            List<string> moves = [];
            foreach (MoveText mt in cm.MoveTexts)
            {
                moves.Add(mt.ToString());
            }
            return string.Join(" ", moves);
        }
        return string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
