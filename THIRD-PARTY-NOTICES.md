# Third-party notices

Project code is MIT (see LICENSE). Third-party components retain their own licenses.

| Component | Version | Source and evidence | Distribution |
| --- | --- | --- | --- |
| Microsoft.NETCore.App.Runtime.win-x64 | 10.0.16 | Official NuGet package: MIT license expression, LICENSE.TXT, THIRD-PARTY-NOTICES.TXT | Included in self-contained EXE |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 | 10.0.16 | Official NuGet package: MIT, LICENSE; WPF notices from matching repository commit | Included in self-contained EXE |
| PySNMP | 7.1.35 | PyPI wheel LICENSE.rst and BSD-2-Clause metadata | Test tool only, not included in EXE |
| pyasn1 | 0.6.5 | PyPI wheel LICENSE.rst and BSD-2-Clause metadata | Test tool only, not included in EXE |

Runtime package repository commit: `dotnet/dotnet@70751fcf866e05a69b085a8d9e233b5da81aef80`.
WPF notices source: https://github.com/dotnet/dotnet/blob/70751fcf866e05a69b085a8d9e233b5da81aef80/src/wpf/THIRD-PARTY-NOTICES.TXT

## Scope of additional terms in the retained runtime notices

Upstream notice files are kept verbatim, even where a section does not apply to the win-x64 EXE; this table states what is actually distributed. Listing a notice that does not apply creates no obligation, while removing one that does would.

| Notice section | License (SPDX) | Distributed in this EXE | Basis |
| --- | --- | --- | --- |
| License notice for Unicode data | Unicode-3.0 | Yes | Unicode character data is part of the .NET runtime bundled in the self-contained EXE (present since v0.1.0) |
| License notice for ICU (ICU 58 and later) | Unicode-3.0 | No | Added to the runtime notice file in 10.0.16. The win-x64 runtime package 10.0.14 and 10.0.16 contain no ICU binaries; .NET on Windows uses the operating system's ICU |
| ICU 1.8.1 to ICU 57.1 | ICU | No | Part of the ICU section above |
| Time Zone Database (within the ICU section) | Public domain | No | Part of the ICU section above |
| Google double-conversion (within the ICU section) | BSD-3-Clause | No | Part of the ICU section above |

Unicode-3.0 and ICU were added to the project's permitted license list on 2026-12-16 (see AGENTS.md). The 10.0.16 notice file otherwise differs from 10.0.14 only in an AMD copyright year. The WPF notices are unchanged between the two versions.

Full runtime/WPF notices and licenses are retained verbatim in `licenses/` and embedded in the EXE, accessible using the 授權聲明 button. The broad runtime notice list may cover components not present on Windows; its presence does not mean every listed component is separately shipped by this application.

There are no direct or transitive third-party PackageReference dependencies in the application projects. This does not mean there are no bundled runtime/native components. This inventory records package-level license evidence and retained upstream notices, not a completed per-native-component legal compliance opinion. Final binary-level attribution review is pending before formal release, especially for additional permissive terms in the runtime notice bundle.

Build tools (.NET SDK, GitHub Actions, Python) execute during development/CI and are not included in the application. No application fonts, icons or third-party copied snippets have been added.
