using ShogiBoard.Models;

namespace ShogiBoard.Tests.Models;

public class MoveTextTest
{
    [Theory]
    [InlineData("P*2c", "P", "▲2三歩打")]
    [InlineData("S*5i", "s", "△5九銀打")]
    [InlineData("8h2b+", "B", "▲2二角成(8八)")]
    public void MoveText_ConstructTest(string movementText, string movingPiecce, string expect)
    {
        MoveText cm = new(movementText: movementText, movingPiece: movingPiecce);
        Assert.Equal(expect, cm.ToString());
    }
}