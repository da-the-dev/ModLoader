namespace ModLoader.Core;

public enum LogLevel
{
    Info,
    Warning,
    Error,
}

public sealed record LogLine(DateTime Time, LogLevel Level, string Source, string Text);

/// <summary>Keeps the newest log lines. Safe to use from any thread.</summary>
public sealed class LogBuffer
{
    private readonly object _lock = new();
    private readonly Queue<LogLine> _lines = new();
    private readonly int _capacity;
    private long _changeCount;

    public LogBuffer(int capacity)
    {
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "The buffer must hold at least one line.");
        }

        _capacity = capacity;
    }

    /// <summary>Goes up on every <see cref="Add"/>, so the log view only re-reads the lines when it changed.</summary>
    public long ChangeCount
    {
        get
        {
            lock (_lock)
            {
                return _changeCount;
            }
        }
    }

    public void Add(LogLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        lock (_lock)
        {
            _lines.Enqueue(line);
            if (_lines.Count > _capacity)
            {
                _lines.Dequeue();
            }

            _changeCount++;
        }
    }

    /// <summary>Returns the lines from one source, oldest first. Null means every source.</summary>
    public IReadOnlyList<LogLine> GetLines(string? source)
    {
        var matching = new List<LogLine>();
        lock (_lock)
        {
            foreach (LogLine line in _lines)
            {
                if (source == null || line.Source == source)
                {
                    matching.Add(line);
                }
            }
        }

        return matching;
    }

    public IReadOnlyList<string> GetSources()
    {
        var sources = new HashSet<string>();
        lock (_lock)
        {
            foreach (LogLine line in _lines)
            {
                sources.Add(line.Source);
            }
        }

        var sorted = new List<string>(sources);
        sorted.Sort(StringComparer.OrdinalIgnoreCase);
        return sorted;
    }
}
