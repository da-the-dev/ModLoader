using System.Reflection.PortableExecutable;
using Mono.Cecil;

namespace ModLoader.Mod;

/// <summary>The name, version and author that a mod declares in its MelonInfo attribute.</summary>
internal sealed record MelonMetadata(string Name, string Version, string Author)
{
    /// <summary>
    /// Reads the attribute from a file without loading it, which also works for disabled mods.
    /// Returns null if the file isn't a MelonLoader mod.
    /// </summary>
    /// <param name="problem">Why the file can't be read, or null. Then it may or may not be a mod.</param>
    public static MelonMetadata? Read(string filePath, out string? problem)
    {
        problem = null;
        try
        {
            if (!IsDotNetFile(filePath))
            {
                return null;
            }

            using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(filePath);
            foreach (CustomAttribute attribute in assembly.CustomAttributes)
            {
                if (attribute.AttributeType.FullName == "MelonLoader.MelonInfoAttribute")
                {
                    return FromAttribute(attribute);
                }
            }

            return null;
        }
#pragma warning disable CA1031 // Cecil throws almost any exception on a damaged file, and one must not hide the others.
        catch (Exception error)
#pragma warning restore CA1031
        {
            problem = error.Message;
            return null;
        }
    }

    // Some mods bring ordinary Windows libraries. Those are fine, but Cecil can't read them.
    private static bool IsDotNetFile(string filePath)
    {
        using FileStream stream = File.OpenRead(filePath);
        using var reader = new PEReader(stream);
        return reader.HasMetadata;
    }

    // MelonInfo has three constructors. The version is one string, or three numbers with or without a suffix:
    //   (type, name, version, author, link)
    //   (type, name, major, minor, revision, author, link)
    //   (type, name, major, minor, revision, suffix, author, link)
    private static MelonMetadata FromAttribute(CustomAttribute attribute)
    {
        var values = new List<string>();
        foreach (CustomAttributeArgument argument in attribute.ConstructorArguments)
        {
            values.Add(argument.Value?.ToString() ?? "");
        }

        string name = values[1];
        if (values.Count == 5)
        {
            return new MelonMetadata(name, Version: values[2], Author: values[3]);
        }

        string version = $"{values[2]}.{values[3]}.{values[4]}";
        if (values.Count == 7)
        {
            return new MelonMetadata(name, version, Author: values[5]);
        }

        return new MelonMetadata(name, version + values[5], Author: values[6]);
    }
}
