# Package Installer - Open Questions

## Still open

### Documentation
1. **README package list** omits TextFx and does not mention dependencies or the NuGet prerequisite. Should it be updated?

### Path and define handling
2. Paths are hard-coded to `Packages/com.fixer33.package-installer/`, with `PACKAGES_DEV` adding the `Assets/` prefix. `PACKAGES_DEV` is undocumented and not set by the package. Is it meant to be set manually only in the author's workbench project? A missing asset currently leads to a null `TextAsset` and an exception in the static constructor.

### Behaviour
3. **Installed detection** uses `i.Contains(PackageId)` on the Package Manager `packageId` (substring). It could give false positives when one id is contained in another. Intended simplification?
4. **Dependencies not in the list:** ids missing from `packages-list.json` are passed to `AddAndRemove` as raw strings. Is the intention that such ids are resolvable names or URLs? All dependency ids currently used exist in the list.
5. **Already-installed dependencies:** `GetPackagesWithDependencies` includes dependencies even when they are installed. The Package Manager presumably tolerates re-adding them, but this was not checked (assumed).
6. **Refresh flow:** `RefreshList` appends to `_packageElements` without clearing it, and `_packagesToInstall` is cleared only after an install. Could stale elements affect highlighting after a refresh? Not verified in the editor.
7. **Spinner threading:** the spinner loop runs in `Task.Run`, mutates `VisualElement.transform` off the main thread, and loops on `this == true`. `Task.Delay` throws `TaskCanceledException` on cancel, which nothing observes. Works reliably in practice?
8. **No error handling** for failed `Client.List()` or `Client.AddAndRemove` (for example Git missing or no network): the UI just refreshes. Intended?
9. **`PackageGroupElement` is `public`** while everything else is `internal`. Deliberate or accidental?

### Data
10. Only TextFx is pinned (`#v1.0.1-git`); other entries follow the default branch. Deliberate? `com.fixer33.input-manager` and `com.fixer33.simple-animation` are not listed; probably deliberate since they appear to have no code (assumed).
11. The list ships inside the package, so every new package needs a new release of this one. Has a remotely fetched list been considered?

### Tests
12. There are no tests. Is a test of dependency resolution wanted? `GetPackagesWithDependencies` is internal and the assembly has no `InternalsVisibleTo`.

## Answered

- **Menu path** (README said Window > Fixer33, code uses Tools/Fixer33): the code is right; README corrected to `Tools > Fixer33 > Package Installer`.
- **Unused asmdef reference** to the observable-variables runtime assembly: removed; the Editor asmdef now has an empty `references` array.
