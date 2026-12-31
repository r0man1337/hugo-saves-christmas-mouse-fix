![Hugo Saves Christmas Mouse Fix](docs/winter.svg)

# Hugo Saves Christmas — Mouse & Fullscreen Fix

[![Download for Windows](https://img.shields.io/badge/Download-HugoMouseFix.zip-147966?style=for-the-badge&logo=github)](https://github.com/r0man1337/hugo-saves-christmas-mouse-fix/releases/latest/download/HugoMouseFix.zip)
[![Release](https://img.shields.io/github/v/release/r0man1337/hugo-saves-christmas-mouse-fix?style=for-the-badge&color=285993)](https://github.com/r0man1337/hugo-saves-christmas-mouse-fix/releases/latest)
[![MIT license](https://img.shields.io/badge/License-MIT-554592?style=for-the-badge)](LICENSE)

**Does the keyboard work while the hand cursor stays frozen or disappears?** This unofficial Windows patch restores mouse movement and clicks in *Hugo Saves Christmas* (HugoXmas / HugoXMAS2). It also runs the game in a borderless fullscreen window with the original 4:3 picture.

Tested on **Windows 11** with the 2007 Russian edition, **Кузя спасает Рождество** (Новый Диск). You need your own copy of the game. The installer checks your graphics DLL before making changes.

## Play in three steps

1. Close the game and **[download HugoMouseFix.zip](https://github.com/r0man1337/hugo-saves-christmas-mouse-fix/releases/latest/download/HugoMouseFix.zip)**. Open the ZIP and copy `HugoMouseFix.exe` into the folder containing `run.exe` and `gfxdirx.dll`.
2. Double-click **HugoMouseFix.exe**, type **1** and press **Enter**. Setup backs up the original files and downloads [cnc-ddraw 7.1.0.0](https://github.com/FunkyFr3sh/cnc-ddraw/releases/tag/v7.1.0.0) if needed.
3. Double-click **run.exe** in that same folder. Skip the old desktop shortcut, `startup.bat` and DxWnd.

> [!TIP]
> Move the mouse after the intro. The little hand should follow your pointer. In the stable, click the reindeer’s red nose to open the board game. Try a column near either edge.

**To undo** · Close the game, open `HugoMouseFix.exe` again and choose **2**. Keep the `HugoMouseFix-backup` folder until you restore. Setup keeps a dated copy after restoration.

## Troubleshooting

| What you see | What to do |
| --- | --- |
| A different `ddraw.dll` is installed | Move the old wrapper, such as dgVoodoo, out of the game folder and rerun setup. Keep it somewhere safe. |
| Access denied | Copy the entire game folder to a writable location such as Documents, then install and play from that copy. |
| The hand still disappears | Check that you opened the patched `run.exe` directly. Turn off Windows 95 compatibility for that executable and close any external wrappers. |
| Black bars on the sides | This is expected on widescreen displays. A 2560×1440 screen shows the 640×480 game at 3× scale, centered without stretching. |
| Download failed or PC is offline | Download the [original cnc-ddraw.zip](https://github.com/FunkyFr3sh/cnc-ddraw/releases/download/v7.1.0.0/cnc-ddraw.zip) on another PC. Put the unopened ZIP beside the installer and choose **1**. |
| Restore says a file changed | Move that file to a safe location first. Run Restore again to bring back the original. |

### Other editions

You may know the game as *Hugo Redder Julen*, *Hugo rettet das Weihnachtsfest*, *Hugo salva la Navidad* or *Hugo Wintergames 2*. These are [regional titles](https://en.wikipedia.org/wiki/List_of_Hugo_video_games#Hugo_Saves_Christmas) for the [same game](https://sites.google.com/view/ajugarconhugopc/juegos/hugo-salva-la-navidad). Compatibility depends on the exact `gfxdirx.dll` build. Other releases are untested.

If setup reports **Unsupported gfxdirx.dll**, [open an issue](https://github.com/r0man1337/hugo-saves-christmas-mouse-fix/issues/new) with the SHA-256 printed by the installer, your edition, language and Windows version. Please keep the game files private.

<details>
<summary><strong>How the fix works and which files change</strong></summary>

The game reads desktop coordinates from a Windows mouse hook. When Windows displays a scaled picture, the desktop position can fall outside the game's 640×480 playfield. That explains why the hand can disappear while the keyboard still works.

[MousePatch.cs](src/MousePatch.cs) updates the game's `CGraphicsSystemPC::MouseProc` in `gfxdirx.dll`. Before the game draws the cursor and forwards the event, the patch uses the [GetCursorPos implementation provided by cnc-ddraw](https://github.com/FunkyFr3sh/cnc-ddraw/blob/541b5de218ec3fbd6ea91e606ebfadc07c1786b0/src/winapi_hooks.c) to get the position in game coordinates. The same position drives the hand and the click.

| File | Change |
| --- | --- |
| `gfxdirx.dll` | Patched locally after an exact SHA-256 match. The installer verifies the result too. |
| `ddraw.dll` | Extracted from the pinned, verified cnc-ddraw archive or reused if identical. |
| `ddraw.ini` | Replaced with a fullscreen profile that enables `hook=3`, `adjmouse=true` and `maintas=true`. |

The installer leaves `run.exe`, game data, saves and system settings alone. It sends no game files to GitHub.

**Supported original graphics DLL** · 86,016 bytes

```text
4279596FA8D21802CE2B3FD87C97A22EBD355F17BCBE1B4FF67B44905FF63F31
```

</details>

<details>
<summary><strong>Build and test from source</strong></summary>

Run `build.cmd` on Windows with .NET Framework 4.8 installed. The script uses the Framework C# compiler and produces `dist\HugoMouseFix.exe`. There are no NuGet dependencies. The [release executable](https://github.com/r0man1337/hugo-saves-christmas-mouse-fix/releases/latest) is unsigned.

To run the offline tests in PowerShell, supply your original game DLL and the official v7.1.0.0 ZIP. The tests use copies under `test-tmp`.

```powershell
.\tests\Smoke.ps1 -GraphicsDll 'D:\Games\HugoXmas\gfxdirx.dll' -CncZip 'D:\Downloads\cnc-ddraw.zip'
```

The installer also accepts `--install` and `--restore`. It always operates in the folder containing the executable.

</details>

## Credits

Thanks to [FunkyFr3sh and the cnc-ddraw contributors](https://github.com/FunkyFr3sh/cnc-ddraw) for DirectDraw support. The patch and installer are available under the [MIT license](LICENSE). The game and cnc-ddraw belong to their respective owners and are distributed separately.
