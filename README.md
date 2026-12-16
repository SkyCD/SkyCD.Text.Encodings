[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Text.Encodings?style=flat-square&label=license&color=blue&logo=opensourceinitiative&logoColor=white)](https://github.com/SkyCD/SkyCD.Text.Encodings/blob/main/LICENSE)
[![Release](https://img.shields.io/github/v/tag/SkyCD/SkyCD.Text.Encodings?style=flat-square&sort=semver&logo=github&logoColor=white&label=release&color=brightgreen)](https://github.com/SkyCD/SkyCD.Text.Encodings/releases)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Text.Encodings/ci.yml?style=flat-square&branch=main&logo=github&logoColor=white&label=build)](https://github.com/SkyCD/SkyCD.Text.Encodings/actions/workflows/ci.yml?branch=main)
[![NuGet downloads](https://img.shields.io/nuget/dt/SkyCD.Text.Encodings?style=flat-square&logo=nuget&logoColor=white&label=NuGet%20downloads)](https://www.nuget.org/packages/SkyCD.Text.Encodings)
[![.NET](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FSkyCD%2FSkyCD.Text.Encodings%2Fmain%2FDirectory.Build.props&query=%2F%2FTargetFramework%5B1%5D&label=.NET&color=512BD4&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.Text.Encodings

Catalog files written in the 1990s and 2000s were saved in whatever regional code page the author's machine used, so an entry typed on a Polish or Russian computer arrives today as bytes that no longer map back to letters on their own. This library works out which code page a file was written in and turns those bytes into readable names instead of mojibake. It handles the plain-text and binary exports of those old catalog programs, including the byte order marks that some of them start with.

## Why this library?

- Nothing in the base class library looks at a byte stream and names the code page that produced it, so a caller either writes a detector or trusts the locale of the machine reading the file. This package carries [`UTF.Unknown`](https://github.com/CharsetDetector/UTF-unknown), a port of the [Mozilla universal charset detector](https://www-archive.mozilla.org/projects/intl/chardet.html), which recognises Windows-1251, Shift-JIS and GB18030 payloads that a locale guess gets wrong.
- A statistical detector is a language model rather than a format check, and it answers wrongly for the two shapes these files take. A byte order mark is treated as authoritative, and UTF-16 without one is recognised from the alternating NUL pattern, because the detector otherwise names an 8-bit code page and the text arrives as mojibake.
- A wrong guess cannot reach the catalog quietly. The decoder the result carries uses exception fallbacks, so bytes that do not match the reported code page raise `DecoderFallbackException` instead of leaving U+FFFD in the names, and `LegacyEncoding.Get` and `LegacyEncoding.Windows1252` are there when replacement fallbacks are wanted.

## Installation

### From the SkyCD NuGet feed

Tagged versions are published to the SkyCD GitHub Packages feed under the source name `skycd`. GitHub Packages asks for a token with the `read:packages` scope even for public packages, so supply one when adding the source.

```powershell
dotnet nuget add source https://nuget.pkg.github.com/SkyCD/index.json --name skycd
dotnet add package SkyCD.Text.Encodings --version 1.1.0
```

When the consuming repository uses `<packageSourceMapping>`, add a `SkyCD.Text.Encodings` pattern to the `skycd` source, otherwise restore looks the identifier up on nuget.org first and fails.

### From source

The only prerequisite is the current .NET SDK; there are no submodules, native tools, or workloads, and the library project references nothing beyond the base class library and [`UTF.Unknown`](https://github.com/CharsetDetector/UTF-unknown) (`src/SkyCD.Text.Encodings/SkyCD.Text.Encodings.csproj`).

```powershell
git clone https://github.com/SkyCD/SkyCD.Text.Encodings
cd SkyCD.Text.Encodings
dotnet restore SkyCD.Text.Encodings.slnx --locked-mode
dotnet pack src/SkyCD.Text.Encodings -c Release -o artifacts
dotnet nuget add source "$PWD/artifacts" --name skycd-text-encodings-local
```

## Usage

Three static entry points cover the common cases: detect an unknown payload, read a known code page, and read a field that may be UTF-8 or Latin-1.

```csharp
using System.IO;
using SkyCD.Text.Encodings;

byte[] data = File.ReadAllBytes(catalogPath);
DetectedEncoding? detected = LegacyEncodingDetector.Detect(data);
if (detected is not null)
{
    string text = detected.Decode(data);
    Console.WriteLine($"{detected.DisplayName}, {detected.Confidence:P0}, BOM {detected.HasByteOrderMark}");
}
```

```csharp
using System.Text;
using SkyCD.Text.Encodings;

Encoding ansi = LegacyEncoding.Windows1252;      // replacement fallbacks
string euro = ansi.GetString([0x80]);            // "€"

Encoding strict = LegacyEncoding.GetStrict(1252); // exception fallbacks
strict.GetBytes("Ж");                             // throws EncoderFallbackException

Encoding dos = LegacyEncoding.Get(852);           // any code page the platform provides
```

```csharp
using SkyCD.Text.Encodings;

string field = LegacyEncoding.DecodeUtf8OrLatin1([0xC3, 0xA9, 0xE9]); // valid UTF-8 wins: "Ã©é"
string lone = LegacyEncoding.DecodeUtf8OrLatin1([0xE9]);              // not UTF-8, so Latin-1: "é"
```

`Detect` returns null for empty input and whenever the platform cannot provide the code page it named, because `System.Text.Encoding.GetEncoding` raises `ArgumentException` there and the detector swallows it. A byte order mark is authoritative and reported with confidence `1`; a content guess carries the detector's confidence and is normalised, since ASCII is reported as UTF-8 and ISO-8859-1 and ISO-8859-9 as Windows-1252. `DetectedEncoding.Decode` skips a leading byte order mark and throws `DecoderFallbackException` on bytes that do not match the detected encoding, while `DecodeUtf8OrLatin1` keeps a leading mark as U+FEFF and applies its Latin-1 fallback to the whole field rather than to the offending characters. Detection is a language model, not a format check: it does not guarantee the code page a file was really saved in, only that the payload decodes under the reported one without replacement characters. Three types are public, `LegacyEncodingDetector`, `DetectedEncoding` and `LegacyEncoding`, and the byte order mark table `ByteOrderMark` stays `internal` behind the first of them. Any call through `LegacyEncoding` registers `CodePagesEncodingProvider` for the process, so a caller does not register it before asking for a legacy code page.

## Testing & Quality

The `Encoding package` workflow (`.github/workflows/ci.yml`) runs these steps in order:

```sh
dotnet restore SkyCD.Text.Encodings.slnx --locked-mode
dotnet format --verify-no-changes --no-restore --verbosity minimal
dotnet test SkyCD.Text.Encodings.slnx -c Release --no-restore
dotnet pack src/SkyCD.Text.Encodings -c Release --no-restore -o artifacts

# tag pushes only, then the package is published
test "$GITHUB_REF_NAME" = "v$(dotnet msbuild src/SkyCD.Text.Encodings -getProperty:PackageVersion)"
```

Both jobs run on a single `ubuntu-latest` runner, so there is no operating system matrix. CI installs the .NET SDK version it pins through `actions/setup-dotnet@v6`; the repository has no `global.json`. On a tag push the `.nupkg` is uploaded as an artifact and a second job publishes it to `https://nuget.pkg.github.com/SkyCD/index.json` with the workflow's `GITHUB_TOKEN`.

`tests/SkyCD.Text.Encodings.Tests` uses xUnit 2.9.3 with `Microsoft.NET.Test.Sdk` 18.0.1 and holds six test methods, three `[Fact]` and three `[Theory]` with thirteen `[InlineData]` rows, over marked payloads, unmarked UTF-16, empty input, invalid UTF-8, and the Windows-1252 fallback choice. `Directory.Build.props` enables nullable reference types, fixes the single target framework for every project, and turns on lock-file restore against the committed `packages.lock.json` files, which resolve `UTF.Unknown` 2.8.0 as the library project's only dependency; it does not enable `ImplicitUsings` or treat warnings as errors, and this workflow has no license, SBOM, or vulnerability gate.

## Contributing

- Report a bug at <https://github.com/SkyCD/SkyCD.Text.Encodings/issues/new> with the package version, the operating system, and the smallest byte sample that reproduces it. Symptoms that show up in the application belong in <https://github.com/SkyCD/SkyCD> instead.
- Before fixing something, open an issue when none covers it, then branch from `main` as `<issue>-<short-slug>`, one issue per branch.
- Commit messages begin with the issue number in brackets, for example `[2] Share UTF-8 decoding with a Latin-1 fallback`.
- Pull requests target `main`, start with `Fixes #<issue-number>: <issue title>`, and list the commands from Testing & Quality that you ran.
- Run `dotnet format --verify-no-changes` from the repository root before committing, as CI does.
- A new NuGet dependency has to pass the SkyCD license gate, which rejects GPL, LGPL, AGPL, SSPL-1.0 and CC-BY-NC: <https://github.com/SkyCD/SkyCD/blob/main/docs/legal/dependency-policy.md>.

License: BSD 2-clause, the terms in `LICENSE`, copyright 2004 MekDrop.

## Third-party licenses

| Component | Role here | License | Upstream |
| --- | --- | --- | --- |
| [UTF.Unknown](https://github.com/CharsetDetector/UTF-unknown) | the content-based code page detection behind `LegacyEncodingDetector.Detect` | MPL-1.1, or at the user's option GPL-2.0 or LGPL-2.1 | CharsetDetector/UTF-unknown |
| [Mozilla universal charset detector](https://www-archive.mozilla.org/projects/intl/chardet.html) | the detection algorithms UTF.Unknown carries, through [Ude](https://github.com/errepi/ude) and [uchardet](https://gitlab.freedesktop.org/uchardet/uchardet) | MPL-1.1 / GPL-2.0 / LGPL-2.1 | Mozilla chardet archive |

UTF.Unknown has no root `LICENSE` file, so its terms were read in the upstream repository from the texts
under `license/`, the License section of its README, and the `MPL 1.1/GPL 2.0/LGPL 2.1` block at the top of
its source files, which names the Mozilla detector as the original code. This package relies on the MPL
arm; the GPL and LGPL texts are upstream alternatives. No upstream source file is copied into `src/`, the
`System.Text` code pages come from the base class library, and the test packages named under
[Testing & Quality](#testing--quality) are not shipped, so none of those gets a row. This repository has
no `THIRD-PARTY-NOTICES` file.
