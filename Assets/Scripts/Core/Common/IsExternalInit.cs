#nullable enable
// Polyfill: o netstandard2.1 e o Mono do Unity não trazem este tipo, e o compilador precisa dele para records e init.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
