using ModLoader.Core;

namespace ModLoader.Tests;

public sealed class LaunchMarkerTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void The_marker_lasts_until_it_is_deleted()
    {
        string path = Path.Combine(_folder.Path, "new", "launching");
        var marker = new LaunchMarker(path);
        Assert.False(marker.Exists);
        marker.Delete();

        marker.Write();
        marker.Write();
        // The next launch makes its own object and must still see the file.
        Assert.True(new LaunchMarker(path).Exists);

        marker.Delete();
        marker.Delete();
        Assert.False(marker.Exists);
    }
}
