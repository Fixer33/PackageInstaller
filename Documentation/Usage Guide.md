# Package Installer - Usage Guide

Package `com.fixer33.package-installer` 2.1.1 ("Package Installer"), Unity 6000.0 or newer. Editor-only: there is no runtime code and no public scripting API. Items marked (assumed) were inferred, not read directly in the code.

## 1. Installation

### How this package is installed

Use the Unity Package Manager:

1. Open **Window > Package Manager**.
2. Click **+** and choose **Add package from git URL**.
3. Enter `https://github.com/Fixer33/PackageInstaller.git` (also the URL in the README) and click **Add**.

The package declares no dependencies in `package.json`. Git must be available to the Unity Editor, because the Package Manager clones the repository (assumed from how Git URLs work).

### How it installs other packages

The window reads `packages-list.json` (shipped inside this package) and, for the packages you tick, calls `Client.AddAndRemove` of `UnityEditor.PackageManager` with the Git URLs of the selected packages plus their dependencies. Nothing is removed (the remove list is `Array.Empty<string>()`). Dependencies come from the `Dependencies` field of each entry in `packages-list.json`, not from the target packages' own `package.json`.

## 2. Minimal setup

1. Install this package by Git URL (above).
2. Wait for compilation, then open **Tools > Fixer33 > Package Installer**.

No configuration, scene objects or defines are needed when the package is installed through the Package Manager (it then lives under `Packages/com.fixer33.package-installer/`, which is the path the code loads from).

## 3. Using the editor window, step by step

1. Open **Tools > Fixer33 > Package Installer**. The window is titled "Package Installer" and starts with a rotating loading indicator while `Client.List()` runs.
2. When the list appears, packages are shown in group boxes (Core, NuGet packages, Tools, UI Extensions, Editor tools). Each row shows the package name and either:
   - the label "Installed" (the package is already in the project; no checkbox), or
   - a checkbox (`Toggle`) to select it.
3. Tick the packages you want. Selected rows get the USS class `toBeInstalled`. Every package that will be installed because of the selection (the selected ones and their dependencies, transitively) gets the USS class `dependencyPackage`, so dependencies are highlighted before you install. The **Install** button is disabled until at least one package is selected.
4. Click **Install**. The list is replaced by the loading indicator while `Client.AddAndRemove` runs. When the request completes, the selection is cleared and the list is refreshed, so newly installed packages show "Installed".
5. Unity may recompile or reload the domain after packages arrive (assumed, normal Package Manager behaviour).

Example: ticking "UI Core" (`com.fixer33.ui-core`). Its entry depends on `com.fixer33.core`, which depends on `com.fixer33.extenject-fork`. The installer sends, dependencies first, the URLs of `ZenjectPackage.git`, `PackageCore.git` and `UI-Core.git` (the order follows from `result.Reverse()` in `GetPackagesWithDependencies`; whether the Package Manager honours the order is assumed).

### packages-list.json format

```json
{
  "Groups": [
    {
      "Name": "Core",
      "Records": [
        {
          "PackageName": "UI Core",
          "PackageId": "com.fixer33.ui-core",
          "PackageUrl": "https://github.com/Fixer33/UI-Core.git",
          "Dependencies": [ "com.fixer33.core" ]
        }
      ]
    }
  ]
}
```

Field meaning (types `PackageRecord`, `PackageGroupRecord`, `PackageRecordArray` in `PackageRecord.cs`):

| Field | Meaning |
|---|---|
| `Groups[].Name` | Title of the group box. |
| `PackageName` | Text shown in the row. |
| `PackageId` | Package Manager package name; used for the installed check and as the key for `Dependencies`. |
| `PackageUrl` | String passed to `Client.AddAndRemove` (Git URL, optionally with `?path=...` or `#tag`, as in the TextFx and UniTask entries). |
| `Dependencies` | Optional array of `PackageId` values. Omit it if there are none. |

The file is parsed with `JsonUtility.FromJson`, so the field names are case-sensitive and must match exactly.

## 4. Editor windows and menu paths

| Menu path | Opens |
|---|---|
| `Tools/Fixer33/Package Installer` (priority 0) | `PackageInstallerWindow`, titled "Package Installer". |

That is the only menu item. (Note: some older docs say "Window > Fixer33"; the code uses `Tools/Fixer33`.)

## 5. Configuration and scripting defines

- **Settings:** none. There is no ScriptableObject, EditorPrefs or Project Settings page. The only configuration is the data in `packages-list.json`.
- **Assembly:** `com.fixer33.package-installer.Editor`, platform Editor only, `autoReferenced: true`, no references, no define constraints, no version defines.
- **Define `PACKAGES_DEV`:** read in `PackageInstaller.cs` and `PackageInstallerWindow.cs`. When defined, the asset paths for `packages-list.json`, the `.uss` style sheet and `ic_loading.png` are prefixed with `Assets/`, so the package works when it sits under `Assets/Packages/...` instead of `Packages/...`. The package never sets this define itself; add it manually in Player Settings > Scripting Define Symbols if you embed the package under `Assets/` (assumed to be its intended purpose).

## 6. Extension points

There is no code API. The package is extended through data: edit `packages-list.json`. Because all types except `PackageGroupElement` are `internal` (and `PackageGroupElement` is of no practical use outside the window), writing your own code against the package is not supported.

### Worked example: add a package that depends on UniTask

The edit must be made in the package's own `packages-list.json`. If the package is installed from Git it is read-only in the Package Manager cache, so copy it to the `Packages` folder as an embedded package first (assumed) or edit the source repository.

Add a record to an existing group (or a new group object in `Groups`):

```json
{
  "PackageName": "My Tool",
  "PackageId": "com.example.my-tool",
  "PackageUrl": "https://github.com/Example/MyTool.git",
  "Dependencies": [ "com.cysharp.unitask" ]
}
```

Reopen the window (or close and reopen it so that `CreateGUI` runs again). Because `com.cysharp.unitask` exists in the list, selecting "My Tool" highlights UniTask as a dependency, and the installer adds its URL (`https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask`) before the new package. Note that the list is loaded in a static constructor, so a change takes effect after the editor reloads scripts (assumed).

## 7. Common pitfalls (current behaviour)

- **Wrong location without `PACKAGES_DEV`.** Paths are hard-coded to `Packages/com.fixer33.package-installer/...`. If the folder is elsewhere (for example under `Assets/Packages/`) and `PACKAGES_DEV` is not defined, `AssetDatabase.LoadAssetAtPath<TextAsset>` returns null and the static constructor of `PackageInstaller` will throw when reading `file.text` (assumed; not run). A missing style sheet only means the window is unstyled (`style != null` check); a missing texture means no spinner image.
- **"Installed" is a substring check.** The window uses `installedPackages.Any(i => i.Contains(packageRecord.PackageId))` on the Package Manager `packageId`. An id that is contained in another installed id would be shown as "Installed".
- **No error handling.** Failures of `Client.List()` or `Client.AddAndRemove` (Git missing, no network, bad URL) are not inspected. When the add request completes, successfully or not, the window clears the selection and refreshes. Check the Unity Console and the Package Manager for the real result.
- **Dependencies are re-added even if installed.** `GetPackagesWithDependencies` returns all dependencies regardless of install state. How the Package Manager treats already-present ones was not verified (assumed to be harmless).
- **Unknown dependency ids** (not in `packages-list.json`) are passed to `AddAndRemove` unchanged, so they should be something the Package Manager can resolve. Currently all dependency ids used exist in the list.
- **Dependency cycles** throw `OverflowException` ("Dependency fetch cycle overloop!") after 1000 iterations.
- **Refresh does not clear internal state.** `RefreshList` adds to `_packageElements` without clearing it, so after a refresh the window keeps old element objects in that list. The effect on highlighting was not verified.
- **Spinner runs off the main thread.** The rotation loop is in `Task.Run` and changes `VisualElement.transform` from a background thread; cancellation is not observed. It has been in use, but this is not the usual Unity pattern.
- **A request is already running.** `RefreshInstalledPackages` returns false and `InstallPackages` returns silently if a previous request has not completed, so pressing Install during another Package Manager operation may do nothing visible.
- **NuGet entries.** The ZLinq and R3 rows say "Install ... from NuGet first": the Git package only adds the Unity integration, the NuGet library itself is installed by you through NuGetForUnity (assumed from the label). The installer only adds NuGetForUnity as a dependency.
- **The list is fixed per release.** It ships inside this package; to see new packages you need a newer version of Package Installer.
- **Not listed:** `com.fixer33.input-manager` and `com.fixer33.simple-animation` are not in `packages-list.json`.
- **Pinning:** only TextFx is pinned (`#v1.0.1-git`); the other entries follow the default branch of their repositories.

## 8. Other com.fixer33.* packages

Entries in `packages-list.json` (package name and Git URL):

| Package | Git URL |
|---|---|
| `com.fixer33.core` | https://github.com/Fixer33/PackageCore.git |
| `com.fixer33.ui-core` | https://github.com/Fixer33/UI-Core.git |
| `com.fixer33.extenject-fork` | https://github.com/Fixer33/ZenjectPackage.git |
| `com.fixer33.observable-variables` | https://github.com/Fixer33/ObservableVariablesPackage.git |
| `com.fixer33.easy-events` | https://github.com/Fixer33/EasyEventsPackage.git |
| `com.fixer33.item-combining` | https://github.com/Fixer33/ItemCombiningPackage.git |
| `com.fixer33.radial-menu` | https://github.com/Fixer33/RadialMenuPackage.git |
| `com.fixer33.utilities` | https://github.com/Fixer33/UtilitiesPackage.git |
| `com.fixer33.modular-console` | https://github.com/Fixer33/ModularConsolePackage.git |
| `com.fixer33.orientation-ui-elements` | https://github.com/Fixer33/Orientation-UI-Elements.git |
| `com.fixer33.build-finish-notifier` | https://github.com/Fixer33/BuildFinishNotifierPackage.git |

Declared dependencies in the list: `com.fixer33.core` needs `com.fixer33.extenject-fork`; `com.fixer33.ui-core` and `com.fixer33.item-combining` need `com.fixer33.core`. This package has no code reference to any other package.

## 9. Remaining open questions

These questions from the package's Open Questions list are still open and affect usage:

- **#2 Path and `PACKAGES_DEV`:** is the define meant only for the author's workbench project? It is undocumented and not set by the package; a wrong location leads to an exception.
- **#3 Installed detection:** the substring match may give false positives; whether this is intended is open.
- **#4 Dependencies not in the list:** whether raw ids are meant to be resolvable names or URLs is open.
- **#5 Already-installed dependencies:** re-adding them is not verified.
- **#6 Refresh flow:** stale `_packageElements` after a refresh are not verified in the editor.
- **#7 Spinner threading:** reliability of the background-thread spinner is open.
- **#8 Error handling:** whether the lack of error handling for failed requests is intended is open.
- **#10 Data:** only TextFx is pinned; whether that is deliberate is open.
- **#11 Fixed list:** whether a remotely fetched list is wanted is open.
- **#1 README:** the README package list omits TextFx and dependencies, so the README is not a full list.

## 4. Update, bulk and remove behaviour (redesigned window)

- **Versions and updates.** `packages-list.json` entries may have an optional `Version` (latest known version). The installed version comes from `Client.List`; if the listed version is newer the row shows an "Update x.y.z" badge and an **Update** button. The check runs when the window opens and on **Check for updates**; the result is cached for filtering/searching. Entries without `Version` never report updates.
- **Selection.** Every row has a checkbox (Core, `com.fixer33.core`, is locked and "required"). Clicking a row toggles it. A sticky bar shows "n selected", **Clear**, and only the buttons that apply: **Install (n)** (not installed), **Update (n)** (update available), **Remove (n)** (installed, up to date). The header has **Update all (n)**.
- **Search and filters.** Search by name or package id; tabs All / Installed / Updates (n).
- **Execution.** One `Client.AddAndRemove(toAdd, toRemove)` call per action, so Unity resolves and reloads once. A progress card shows n of m and per-row status. If the combined request fails, the changes are retried one by one (state is kept in `SessionState` across domain reloads) so the valid ones go through; a summary highlights failed rows. **Cancel remaining** is available during the one-by-one phase.
- **Safe removal.** Removing a package that an installed package depends on (per `Dependencies` in `packages-list.json`) opens a confirmation with a warning and **Also remove dependents** (on by default). With it off, packages that are still required are kept. Core can never be removed, and anything Core needs (Extenject) is kept.
- Editor tests: `Editor/Tests` (`PackageStateResolverTests`).
