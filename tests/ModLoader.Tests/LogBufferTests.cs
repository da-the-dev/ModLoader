using ModLoader.Core;

namespace ModLoader.Tests;

public class LogBufferTests
{
    [Fact]
    public void The_oldest_lines_are_dropped_past_the_capacity()
    {
        var buffer = new LogBuffer(2);

        buffer.Add(Line("Mod", "one"));
        buffer.Add(Line("Mod", "two"));
        buffer.Add(Line("Mod", "three"));

        Assert.Equal(["two", "three"], buffer.GetLines(null).Select(line => line.Text));
        Assert.Equal(3, buffer.ChangeCount);
    }

    [Fact]
    public void Lines_can_be_filtered_by_source()
    {
        var buffer = new LogBuffer(10);
        buffer.Add(Line("beta", "one"));
        buffer.Add(Line("Alpha", "two"));
        buffer.Add(Line("beta", "three"));

        Assert.Equal(["one", "three"], buffer.GetLines("beta").Select(line => line.Text));
        Assert.Empty(buffer.GetLines("gamma"));
        Assert.Equal(["Alpha", "beta"], buffer.GetSources());
    }

    [Fact]
    public void Lines_added_from_many_threads_are_all_counted()
    {
        var buffer = new LogBuffer(100);

        Parallel.For(0, 10_000, number =>
        {
            buffer.Add(Line($"Source{number % 3}", "text"));
            buffer.GetLines(null);
            buffer.GetSources();
        });

        Assert.Equal(10_000, buffer.ChangeCount);
        Assert.Equal(100, buffer.GetLines(null).Count);
    }

    [Fact]
    public void A_buffer_must_hold_at_least_one_line()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LogBuffer(0));
    }

    private static LogLine Line(string source, string text)
    {
        return new LogLine(new DateTime(2026, 1, 1), LogLevel.Info, source, text);
    }
}
