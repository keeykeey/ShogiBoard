namespace ShogiBoard.Models;

public class SelectOption(string value, string label)
{
    public string Value { get; set; } = value;
    public string Label { get; set; } = label;
}