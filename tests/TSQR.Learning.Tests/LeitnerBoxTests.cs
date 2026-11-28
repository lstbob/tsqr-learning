using TSQR.Common.Errors;
using TSQR.Learning.Domain.Aggregates.CardAggregate;

namespace TSQR.Learning.Tests;

public class LeitnerBoxTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Create_OutOfRange_ReturnsValidationError(int number)
    {
        var result = LeitnerBox.Create(number);

        Assert.True(result.IsFailure);
        Assert.IsType<ValidationError>(result.Error);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Create_InRange_Succeeds(int number)
    {
        var result = LeitnerBox.Create(number);

        Assert.True(result.IsSuccess);
        Assert.Equal(number, result.Value.Number);
    }

    [Fact]
    public void Promote_MovesUpOneBox()
    {
        Assert.Equal(2, LeitnerBox.First.Promote().Number);
    }

    [Fact]
    public void Promote_CapsAtBoxFive()
    {
        var top = LeitnerBox.Create(5).Value;

        Assert.Equal(5, top.Promote().Number);
    }

    [Fact]
    public void Reset_ReturnsFirstBox()
    {
        var box = LeitnerBox.Create(4).Value;

        Assert.Equal(LeitnerBox.First, box.Reset());
        Assert.Equal(1, box.Reset().Number);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(5, 16)]
    public void Interval_DoublesPerBox(int number, int days)
    {
        var box = LeitnerBox.Create(number).Value;

        Assert.Equal(TimeSpan.FromDays(days), box.Interval);
    }

    [Fact]
    public void Equality_UsesNumber()
    {
        Assert.Equal(LeitnerBox.Create(3).Value, LeitnerBox.Create(3).Value);
        Assert.NotEqual(LeitnerBox.Create(3).Value, LeitnerBox.Create(4).Value);
    }
}
