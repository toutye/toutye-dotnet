#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    /// <summary>Lets init-only setters compile on netstandard2.0.</summary>
    internal static class IsExternalInit
    {
    }
}
#endif
