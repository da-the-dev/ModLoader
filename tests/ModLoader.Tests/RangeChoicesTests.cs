using ModLoader.Core;

namespace ModLoader.Tests;

public class RangeChoicesTests
{
    [Fact]
    public void A_short_range_of_whole_numbers_lists_each_one_in_its_own_type()
    {
        Assert.Equal([1, 2, 3], RangeChoices.List(1, 3));
        Assert.Equal([(byte)254, (byte)255], RangeChoices.List((byte)254, (byte)255));
    }

    [Fact]
    public void Twenty_choices_are_listed_but_not_more()
    {
        Assert.Equal(20, RangeChoices.List(1, 20).Count);
        Assert.Empty(RangeChoices.List(1, 21));
        Assert.Empty(RangeChoices.List(long.MinValue, long.MaxValue));
    }

    [Fact]
    public void Numbers_with_decimals_have_no_choices()
    {
        Assert.Empty(RangeChoices.List(0.0, 1.0));
        Assert.Empty(RangeChoices.List(0f, 1f));
    }
}
