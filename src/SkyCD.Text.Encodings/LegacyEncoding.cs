using System;
using System.Text;

namespace SkyCD.Text.Encodings;

/// <summary>
/// Single gateway to the legacy Windows code pages shared by the plugins.
/// </summary>
/// <remarks>
/// The static constructor registers <see cref="System.Text.CodePagesEncodingProvider"/> once per process, so
/// every plugin that reads a legacy ANSI or OEM code page depends on this type instead of registering the
/// provider itself. <see cref="Windows1252"/> is the lenient ANSI encoding (replacement fallbacks) and
/// <see cref="StrictWindows1252"/> is the strict ANSI encoding that fails on characters it cannot represent.
/// Both properties are built inside the static constructor after the registration, because field and
/// property initializers run before the constructor body.
/// </remarks>
public static class LegacyEncoding
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    static LegacyEncoding()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        Windows1252 = Get(1252);
        StrictWindows1252 = GetStrict(1252);
    }

    /// <summary>Decodes valid UTF-8, or decodes the entire input as Latin-1 if UTF-8 decoding fails.</summary>
    public static string DecodeUtf8OrLatin1(ReadOnlySpan<byte> bytes)
    {
        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return System.Text.Encoding.Latin1.GetString(bytes);
        }
    }

    /// <summary>Returns the code page with the default replacement fallbacks.</summary>
    public static System.Text.Encoding Get(int codePage) => System.Text.Encoding.GetEncoding(codePage);

    /// <summary>Returns the code page named by <paramref name="name"/> with the default replacement fallbacks.</summary>
    public static System.Text.Encoding Get(string name) => System.Text.Encoding.GetEncoding(name);

    /// <summary>Returns the code page with exception fallbacks for encoding and decoding.</summary>
    public static System.Text.Encoding GetStrict(int codePage) =>
        System.Text.Encoding.GetEncoding(codePage, System.Text.EncoderFallback.ExceptionFallback,
            System.Text.DecoderFallback.ExceptionFallback);

    /// <summary>Returns the encoding named by <paramref name="name"/> with exception fallbacks for encoding and decoding.</summary>
    public static System.Text.Encoding GetStrict(string name) =>
        System.Text.Encoding.GetEncoding(name, System.Text.EncoderFallback.ExceptionFallback,
            System.Text.DecoderFallback.ExceptionFallback);

    /// <summary>Lenient Windows-1252 (ANSI) encoding that replaces unrepresentable characters.</summary>
    public static System.Text.Encoding Windows1252 { get; }

    /// <summary>Strict Windows-1252 (ANSI) encoding that throws on unrepresentable characters.</summary>
    public static System.Text.Encoding StrictWindows1252 { get; }
}
