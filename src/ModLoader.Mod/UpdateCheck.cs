using MelonLoader;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>
/// Asks GitHub once per launch whether there is a newer ModLoader. It never downloads or installs anything. The player
/// can turn it off in ModLoader's settings.
/// </summary>
internal sealed class UpdateCheck
{
    private const string Address = "https://api.github.com/repos/da-the-dev/ModLoader/releases/latest";
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(15);

    private readonly string _runningVersion;
    private readonly MelonLogger.Instance _logger;
    private readonly MelonPreferences_Entry<bool> _isOn;

    // Written by the background task and read by the game, so both have to see the latest value.
    private volatile string? _newerVersion;

    public UpdateCheck(string runningVersion, MelonLogger.Instance logger)
    {
        _runningVersion = runningVersion;
        _logger = logger;
        MelonPreferences_Category settings = MelonPreferences.CreateCategory("ModLoader");
        _isOn = settings.CreateEntry(
            "CheckForUpdates",
            true,
            display_name: "Check for updates",
            description: "Asks GitHub at each start whether there is a newer ModLoader. It downloads nothing. Turning this on takes effect after a restart.");
    }

    /// <summary>The version the player could update to, or null.</summary>
    public string? NewerVersion => _isOn.Value ? _newerVersion : null;

    /// <summary>Returns at once. The answer comes later, or never if there is no internet.</summary>
    public void Start()
    {
        if (_isOn.Value)
        {
            _ = Task.Run(AskGitHub);
        }
    }

    private async Task AskGitHub()
    {
        try
        {
            using var client = new HttpClient { Timeout = LongestWait };

            // GitHub refuses requests that don't name a program.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ModLoader");
            string answer = await client.GetStringAsync(new Uri(Address)).ConfigureAwait(false);
            _newerVersion = ReleaseInfo.FindNewerVersion(answer, _runningVersion);
            _logger.Msg(_newerVersion == null ? "ModLoader is up to date." : $"ModLoader {_newerVersion} is available.");
        }
#pragma warning disable CA1031 // Whatever goes wrong here, the game must carry on without an answer.
        catch (Exception error)
#pragma warning restore CA1031
        {
            _logger.Msg($"Could not check for updates: {error.Message}");
        }
    }
}
