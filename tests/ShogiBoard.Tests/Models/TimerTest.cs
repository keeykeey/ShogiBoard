using ShogiBoard.Models;

namespace ShogiBoard.Tests.Models;

public class GameTimeTest
{
    [Theory]
    [InlineData(0, 0, 0, "0:00/00:00:00")]
    [InlineData(6, 7, 8, "0:06/00:07:08")]
    [InlineData(16, 121, 37, "0:16/02:01:37")]
    public void GameTime_ToUIStringTest_Positive(int byoyomi, int minutes, int seconds, string expect)
    {
        GameTime gt = new(byoyomi, minutes, seconds);
        string result = gt.ToUIString();
        Assert.Equal(expect, result);
    }
}