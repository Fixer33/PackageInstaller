# Package Installer - Package Description

Package: `com.fixer33.package-installer` 2.1.1, display name "Package Installer". Unity 6000.0+. Author: Fixer33. License: MIT. Git URL: `https://github.com/Fixer33/PackageInstaller.git`.

## 1. Purpose and users

An editor-only tool that lists a curated set of Git-hosted Unity packages (the author's `com.fixer33.*` packages plus selected third-party ones), shows which are already installed, and installs the selected ones, together with their dependencies, in one click through the Unity Package Manager. Intended users are the author and anyone who wants the same package family in a project without typing Git URLs by hand. It is meant to be the first package installed in a project (assumed).

It has no runtime code and no public API; the README states "No API - fully UI-driven".

## 2. Contents

```
package.json
packages-list.json            data: groups, packages, URLs, dependencies
README.md, CHANGELOG.md, LICENSE.md
Editor/
  com.fixer33.package-installer.Editor.asmdef
  PackageInstaller.cs         static logic (Package Manager calls, dependency resolution)
  PackageInstallerWindow.cs   EditorWindow
  PackageElement.cs           one row in the list
  PackageGroupElement.cs      one group box
  PackageRecord.cs            serializable data structs for the JSON
  Styles/PackageInstallerWindow.uss
  Textures/ic_loading.png     spinner image
```

There are no Runtime, Samples or Tests folders.

## 3. Architecture and main components

Everything lives in namespace `PackageInstaller.Editor` in one Editor-only assembly.

- `PackageRecord`, `PackageRecordArray`, `PackageGroupRecord` (internal `[Serializable]` structs): mirror the JSON shape `{ "Groups": [ { "Name", "Records": [ { "PackageName", "PackageId", "PackageUrl", "Dependencies": [ids] } ] } ] }`. Parsed with `JsonUtility.FromJson`.
- `PackageInstaller` (internal static class): the logic layer. Its static constructor loads `packages-list.json` as a `TextAsset` through `AssetDatabase`.
  - `RefreshInstalledPackages(Action<List<string>> callback)` runs `Client.List()` and polls it through `EditorApplication.update`; the callback receives the `packageId` of every installed package. Returns `false` if a list request is already running.
  - `InstallPackages(PackageRecord[] packages, Action callback)` expands dependencies and calls `Client.AddAndRemove` with the packages' URLs (nothing is removed); invokes the callback when the request completes. Ignored if a request is running.
  - `GetPackagesWithDependencies(PackageRecord[])` resolves dependencies transitively. Dependency ids found in the JSON are expanded to their records; ids not found are passed through as-is (assumed to be a name or URL the Package Manager accepts). The result is reversed so dependencies come first. Throws `OverflowException` after 1000 cycles.
  - `GetPackageById(string)` and `GetPackageGroupRecords()` are lookups.
- `PackageInstallerWindow` (internal `EditorWindow`): builds a UI Toolkit UI in code (header label, `ScrollView`, "Install" button, spinner). On creation and after each install it refreshes the list. Ticking a toggle adds the record to a pending list; packages that will be installed as dependencies are highlighted, and the Install button is enabled when something is selected. A spinner (rotated by a `Task.Run` loop every 100 ms) shows while a request runs.
- `PackageGroupElement` (the only `public` type): a titled box for one group.
- `PackageElement` (internal): shows the name and either an "Installed" label or a selection `Toggle`. Methods `HighlightAsDependency` and `HighlightAsToBeInstalled` toggle USS classes `dependencyPackage` and `toBeInstalled`.
- `Styles/PackageInstallerWindow.uss`: styling, loaded by path.

An installed package is detected by `installedPackages.Any(i => i.Contains(packageRecord.PackageId))`, a substring match on the Package Manager's `packageId`.

## 4. Public API surface

None for consumers: all types except `PackageGroupElement` are `internal`, and the assembly is Editor-only. The extension point is data: edit `packages-list.json` to add groups, packages or dependencies.

## 5. Editor tools and menu items

- Menu: `Tools/Fixer33/Package Installer` (priority 0) opens the window titled "Package Installer". The README was corrected to this path.

## 6. Dependencies

- `package.json` declares no dependencies.
- Assembly `com.fixer33.package-installer.Editor` (root namespace `PackageInstaller.Editor`): platform Editor only, `autoReferenced: true`, no define constraints, no version defines. It has no assembly references (an unused reference to the `com.fixer33.observable-variables` runtime assembly was removed at the author's request).
- Unity APIs used: `UnityEditor.PackageManager`, `UnityEngine.UIElements`, `AssetDatabase`.
- Define symbol `PACKAGES_DEV`: when set, asset paths (`packages-list.json`, the USS, the spinner texture) get an `Assets/` prefix, so the package works when embedded under `Assets/Packages/` rather than installed under `Packages/`. The package does not set it; the developer sets it in Player Settings (assumed).
- Hard-coded paths: `Packages/com.fixer33.package-installer/...`. Using the package from a different folder without `PACKAGES_DEV` fails to load the JSON (the `TextAsset` would be null and `file.text` would throw, assumed).

### Packages offered by `packages-list.json`

| Group | Package (id) | URL |
|---|---|---|
| Core | `com.fixer33.core` (deps: extenject-fork) | https://github.com/Fixer33/PackageCore.git |
| Core | `com.fixer33.ui-core` (deps: core) | https://github.com/Fixer33/UI-Core.git |
| Core | `com.fixer33.extenject-fork` | https://github.com/Fixer33/ZenjectPackage.git |
| Core | `com.cysharp.unitask` | https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask |
| NuGet packages | `com.github-glitchenzo.nugetforunity` | https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity |
| NuGet packages | `com.cysharp.zlinq` (deps: nugetforunity) | https://github.com/Cysharp/ZLinq.git?path=src/ZLinq.Unity/Assets/ZLinq.Unity |
| NuGet packages | `com.cysharp.r3` (deps: nugetforunity) | https://github.com/Cysharp/R3.git?path=src/R3.Unity/Assets/R3.Unity |
| Tools | `com.fixer33.observable-variables` | https://github.com/Fixer33/ObservableVariablesPackage.git |
| Tools | `com.fixer33.easy-events` | https://github.com/Fixer33/EasyEventsPackage.git |
| Tools | `com.fixer33.item-combining` (deps: core) | https://github.com/Fixer33/ItemCombiningPackage.git |
| Tools | `com.fixer33.radial-menu` | https://github.com/Fixer33/RadialMenuPackage.git |
| Tools | `com.fixer33.utilities` | https://github.com/Fixer33/UtilitiesPackage.git |
| Tools | `com.fixer33.modular-console` | https://github.com/Fixer33/ModularConsolePackage.git |
| Tools | `com.gitamend.unityutils` | https://github.com/adammyhre/Unity-Utils.git |
| UI Extensions | `com.fixer33.orientation-ui-elements` | https://github.com/Fixer33/Orientation-UI-Elements.git |
| UI Extensions | `me.freedee.text-fx` | https://github.com/kay-af/TextFx.git#v1.0.1-git |
| Editor tools | `com.fixer33.build-finish-notifier` | https://github.com/Fixer33/BuildFinishNotifierPackage.git |

Not listed: `com.fixer33.input-manager`, `com.fixer33.simple-animation`. The ZLinq and R3 display names say "Install ... from NuGet first": the Git packages only provide the Unity integration, and the NuGet libraries must be installed by the user (assumed from the label).

## 7. How other projects consume it

Add via Package Manager > "Add package from git URL": `https://github.com/Fixer33/PackageInstaller.git`, then open `Tools/Fixer33/Package Installer`. The package list ships inside this package, so changing it requires a new release. Release practice: bump the `package.json` version, add a CHANGELOG entry, tag (tags `2.1.0` and `2.1.1` exist).

## 8. Samples and tests

None.

## 9. Current state

Finished and in use. The CHANGELOG (2.1.0 on 2026-03-24, 2.1.1 on 2026-04-16) only records additions to the list. Observations (details in Open Questions):
- Failures of the `Client.List()` and `Client.AddAndRemove` requests are not inspected.
- The "installed" check is a substring match.
- The loading spinner runs in `Task.Run` and touches UI elements from a background thread.
- `RefreshList` does not clear `_packageElements` between refreshes (effect unverified).
- The README lists a subset of the packages, without TextFx.
