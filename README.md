# Package Installer


![Unity](https://img.shields.io/badge/Unity-UPM%20Package-blue)
![GitHub](https://img.shields.io/github/license/Fixer33/PackageInstaller)

Package Installer is a Unity Editor tool designed to simplify the installation and management of Git-based Unity packages. It provides a dedicated **Package Installer**, allowing you to view installed custom packages and install missing ones with a single click.

## Features

- Works **only in the Unity Editor**.
- No API—fully UI-driven for ease of use.
- Custom **Package Installer** to list installed packages.
- One-click installation for missing custom packages.
- Used with **UPM (Unity Package Manager)**.

### Core
- [Core](https://github.com/Fixer33/PackageCore)
- [UI Core](https://github.com/Fixer33/UI-Core)
- [Extenject](https://github.com/Fixer33/ZenjectPackage)
- [UniTask](https://github.com/Cysharp/UniTask)

### Tools
- [Easy events](https://github.com/Fixer33/EasyEventsPackage)
- [Observable Variables](https://github.com/Fixer33/ObservableVariablesPackage)
- [Item Combining](https://github.com/Fixer33/ItemCombiningPackage)
- [Radial Menu](https://github.com/Fixer33/RadialMenuPackage.git)
- [Build Finish Notifier](https://github.com/Fixer33/BuildFinishNotifierPackage)
- [Utilities](https://github.com/Fixer33/UtilitiesPackage.git)
- [Orientation UI Elements](https://github.com/Fixer33/Orientation-UI-Elements.git)
- [Input Manager](https://github.com/Fixer33/InputManagerPackage.git)
- [Test Automation](https://github.com/Fixer33/Test-Automation-Package.git)
- [Modular console](https://github.com/Fixer33/ModularConsolePackage.git)
- [Unity Utility Library (gitamend)](https://github.com/adammyhre/Unity-Utils.git)

### Nuget
- [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity)
- [ZLinq](https://github.com/Cysharp/ZLinq.git?path=src/ZLinq.Unity/Assets/ZLinq.Unity)
- [R3](https://github.com/Cysharp/R3.git?path=src/R3.Unity/Assets/R3.Unity)

## Installation

### Using UPM (Unity Package Manager)

1. Open Unity and go to **Window > Package Manager**.
2. Click the **+** button and select **Add package from git URL**.
3. Enter the repository URL:
   ```
   https://github.com/Fixer33/PackageInstaller.git
   ```
4. Click **Add** and wait for Unity to install the package.

## Usage

### Opening the Packages Window
Once installed, open the **Package Installer** window from:

**Tools > Fixer33 > Package Installer**

### Managing Packages
- The window displays all installed custom Git packages.
- Any missing custom packages can be installed with a single button click.
- No manual URL entry needed—just select and install!

## License
This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

---

Make installation of custom Unity packages easier with Package Installer!


## Documentation

- [Package Description](Documentation/Package%20Description.md)
- [Open Questions](Documentation/Open%20Questions.md)
