using System;
using System.Text;
using Xunit;

namespace SkyCD.Text.Encodings.Tests;

public sealed class LegacyEncodingTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("C3A900", "é\0")]
    [InlineData("C3A9E9", "Ã©é")]
    [InlineData("80", "\u0080")]
    [InlineData("EFBBBF41", "\uFEFFA")]
    public void DecodeUtf8OrLatin1PreservesBytesAndFallsBackForTheEntireField(string hex, string expected)
    {
        Assert.Equal(expected, LegacyEncoding.DecodeUtf8OrLatin1(Convert.FromHexString(hex)));
    }

    [Theory]
    [InlineData("EFBBBF41", "utf-8")]
    [InlineData("FFFE4100", "utf-16le")]
    [InlineData("FEFF0041", "utf-16be")]
    [InlineData("FFFE000041000000", "utf-32le")]
    [InlineData("0000FEFF00000041", "utf-32be")]
    [InlineData("8431953341", "gb18030")]
    public void DetectAndDecodeMarkedPayload(string hex, string name)
    {
        var bytes = Convert.FromHexString(hex);
        var detected = Assert.IsType<DetectedEncoding>(LegacyEncodingDetector.Detect(bytes));

        Assert.Equal(name, detected.Name);
        Assert.True(detected.HasByteOrderMark);
        Assert.Equal("A", detected.Decode(bytes));
    }

    [Theory]
    [InlineData("410042004300E900", "utf-16le")]
    [InlineData("00410042004300E9", "utf-16be")]
    public void DetectUnmarkedUtf16(string hex, string name)
    {
        var bytes = Convert.FromHexString(hex);
        var detected = Assert.IsType<DetectedEncoding>(LegacyEncodingDetector.Detect(bytes));

        Assert.Equal(name, detected.Name);
        Assert.False(detected.HasByteOrderMark);
        Assert.Equal("ABCé", detected.Decode(bytes));
    }

    [Fact]
    public void EmptyInputHasNoDetection()
    {
        Assert.Null(LegacyEncodingDetector.Detect([]));
    }

    [Fact]
    public void InvalidUtf8IsRejected()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, 0xFF];
        var detected = Assert.IsType<DetectedEncoding>(LegacyEncodingDetector.Detect(bytes));

        Assert.Throws<DecoderFallbackException>(() => detected.Decode(bytes));
    }

    [Fact]
    public void Windows1252AllowsChoosingFallbackBehavior()
    {
        Assert.Equal("€", LegacyEncoding.Windows1252.GetString([0x80]));
        Assert.Same(EncoderFallback.ExceptionFallback, LegacyEncoding.StrictWindows1252.EncoderFallback);
        Assert.Throws<EncoderFallbackException>(() => LegacyEncoding.StrictWindows1252.GetBytes("Ж"));
        Assert.NotEmpty(LegacyEncoding.Windows1252.GetBytes("Ж"));
    }
}
