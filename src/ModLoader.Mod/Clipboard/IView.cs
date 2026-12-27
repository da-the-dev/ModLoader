namespace ModLoader.Mod.Clipboard;

/// <summary>One of the three views on the Mods page.</summary>
internal interface IView
{
    string Name { get; }

    /// <summary>Reads the data again and fills the page, which is empty at this point.</summary>
    void Build(ModPage page);

    /// <summary>Asked twice a second. True builds the view again.</summary>
    bool IsOutOfDate();
}
