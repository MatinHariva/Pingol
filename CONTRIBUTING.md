# Contributing to Pingol

Use the [issue forms](https://github.com/MatinHariva/Pingol/issues/new/choose) to describe a bug, a host-monitoring workflow, a performance change or a translation issue. Describe the user's goal and a way to verify the result. For sensitive issues follow [SECURITY.md](SECURITY.md).

## Local workflow

1. Fork the project and create a topic branch from main.
2. On Windows, install the .NET desktop build tools and .NET Framework 4.8 Developer Pack. Follow [BUILD.md](BUILD.md) and run `.\Build.ps1` from a developer shell.
3. Keep changes focused. Add tests for the behavior you change. Run `.\Tests\Run.ps1` against your Release build to repeat the checks. The installer requires Inno Setup.
4. Submit a pull request against main. Describe your test environment, any remaining limitations and the privacy or performance impact. Remove local data from examples and screenshots.

## Design and engineering

Keep network measurements independent from display work. Use the existing scheduler, preserve the current RTT exactly and avoid polling from individual views. Test zero, failures and recovery. For numeric changes include 90, 91, 99, 100, 230, 231, 999, 1000 and overflow. Check native tray size.

Follow the surrounding C# conventions. Bound history and cache lifetimes, dispose graphics resources and avoid idle animation. Use the existing HARIVA palette and spacing, test light and dark modes and check reduced motion. Update the Persian TSV with new labels. Inspect mirrored layout and mixed-direction identifiers in both languages.

Keep the upstream MIT text, notices, creator credits and existing font licenses intact. Supply source and redistribution terms for any new dependency or asset. Keep private fonts and user data out of Git. Record new contributor and update-developer credits in CONTRIBUTORS.md and the appropriate application credits with the contributor’s preferred name. Historical creator roles stay separate.

Maintainers review changes to measurement code, identity, release workflows and distribution assets using CODEOWNERS. Publication is a separate owner decision.
