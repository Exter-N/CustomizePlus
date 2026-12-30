namespace CustomizePlus.Core.Extensions;

public static class ResourcePathExtensions
{
    public static ReadOnlySpan<byte> StripPenumbraAdditionalData(this ReadOnlySpan<byte> str)
    {
        if (str.IsEmpty || str[0] != (byte)'|')
            return str;

        // Must call MemoryExtensions.IndexOf explicitly atm because of a Luna conflict.
        // MemoryExtensions' is more optimized, but apparently didn't exist back when Luna's was written.
        var second = MemoryExtensions.IndexOf(str[1..], (byte)'|');
        return second < 0
            ? str
            : str[(2 + second)..];
    }

    public static bool IsVanillaResourcePath(this ReadOnlySpan<byte> str)
    {
        var firstDirectorySeparator = str.IndexOfAny((byte)'\\', (byte)'/');
        if (firstDirectorySeparator < 0)
            return false;

        var root = str[..firstDirectorySeparator];
        return MemoryExtensions.IndexOf(root, (byte)':') < 0;
    }

    public static bool ContainsPathSegmentCaseInsensitive(this ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle)
    {
        for (;;)
        {
            var separator = haystack.IndexOfAny((byte)'\\', (byte)'/');
            if (separator < 0)
                return haystack.EqualsCaseInsensitive(needle);

            if (haystack[..separator].EqualsCaseInsensitive(needle))
                return true;

            haystack = haystack[(separator + 1)..];
        }
    }
}
