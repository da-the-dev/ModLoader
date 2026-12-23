namespace System.Runtime.CompilerServices;

// The compiler marks nullable types with these two attributes. UnityEngine.CoreModule and Assembly-CSharp contain
// broken copies without constructors, which fail the build with CS0656. Our own copies take priority over theirs.

[AttributeUsage(AttributeTargets.All)]
internal sealed class NullableAttribute : Attribute
{
    public NullableAttribute(byte flag)
    {
        Flags = [flag];
    }

    public NullableAttribute(byte[] flags)
    {
        Flags = flags;
    }

    public byte[] Flags { get; }
}

[AttributeUsage(AttributeTargets.All)]
internal sealed class NullableContextAttribute(byte flag) : Attribute
{
    public byte Flag { get; } = flag;
}
