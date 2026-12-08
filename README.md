# SkyCD.Text.Encodings

Shared .NET 10 text encoding support for SkyCD and its plugins.

Use `LegacyEncodingDetector.Detect(bytes)` to inspect data with an unknown encoding, then call `Decode(bytes)` on the result. Decoding skips a leading byte order mark and throws on invalid byte sequences. For a known code page, use `LegacyEncoding.GetStrict(codePage)` for exception fallbacks or `LegacyEncoding.Get(codePage)` for replacement fallbacks.

Tagged versions are published to the SkyCD GitHub Packages NuGet feed.
