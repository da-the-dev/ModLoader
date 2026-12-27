using System.Runtime.InteropServices;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace ModLoader.Mod;

/// <summary>
/// Reads the ID the game gives a leaderboard run. LeaderboardRunData.SessionId can't be used for that: it is a
/// Nullable, which Il2CppInterop reads wrongly. It throws when there is no ID, and returns a wrong one otherwise.
/// </summary>
internal static class RunId
{
    /// <summary>Returns null while the run has no ID.</summary>
    public static string? Read(LeaderboardRunData run)
    {
        // Boxing a Nullable gives the value inside it, or null when it is empty.
        IntPtr nullableGuid = Il2CppClassPointerStore<Il2CppSystem.Nullable<Il2CppSystem.Guid>>.NativeClassPtr;
        IntPtr boxed = IL2CPP.il2cpp_value_box(nullableGuid, AddressOf(run));
        if (boxed == IntPtr.Zero)
        {
            return null;
        }

        return Marshal.PtrToStructure<Guid>(IL2CPP.il2cpp_object_unbox(boxed)).ToString();
    }

    /// <summary>Where the ID is in memory.</summary>
    public static IntPtr AddressOf(LeaderboardRunData run)
    {
        IntPtr field = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<LeaderboardRunData>.NativeClassPtr, "SessionId");
        return run.Pointer + (int)IL2CPP.il2cpp_field_get_offset(field);
    }
}
