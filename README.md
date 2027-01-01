![Splashcut. Your first frame is yours, too.](docs/cover.png)

<p align="center">
  <a href="https://github.com/SparksAbhi/splashcut/releases/latest/download/Splashcut.exe"><strong>Download for Windows</strong></a> &nbsp; · &nbsp;
  <a href="https://sparksabhi.github.io/splashcut/"><strong>Explore the gallery</strong></a> &nbsp; · &nbsp;
  <a href="https://sparksabhi.github.io/splashcut/#studio"><strong>Make your own</strong></a> &nbsp; · &nbsp;
  <a href="#compatibility"><strong>Compatibility</strong></a> &nbsp; · &nbsp;
  <a href="BETA.md"><strong>Join the beta</strong></a>
</p>

**Splashcut** lets you choose the artwork that greets you when After Effects opens. The Windows app also has **experimental support for Photoshop, Premiere Pro and Illustrator**. Each design adapts to the app you choose.

Choose an app and version, pick a design and enter your credit in one window. Click a background swatch to check the transparent edges. The gallery below shows the After Effects versions.

![Splashcut for Windows showing August Line, version selection and a live artwork credit](docs/desktop.png)

> [!IMPORTANT]
> **Windows x64.** The portable app and customized After Effects library are unsigned. Windows or your organization may block them. Use **Test compatibility** before applying. A file check cannot guarantee that an Adobe app will start or open documents. Restore the original before Adobe updates. No Adobe application binaries or backups are distributed.

## Get started

1. Download [Splashcut.exe](https://github.com/SparksAbhi/splashcut/releases/latest/download/Splashcut.exe). Check the SHA-256 against the [release files](https://github.com/SparksAbhi/splashcut/releases/latest) and open the app. You can preview designs offline without After Effects.
2. Choose an app next to the Splashcut logo and select a detected version. If it is missing, click **Browse** and select the executable listed below. Hover over the folder to check its full path.
3. Click a thumbnail and type a name under **Artwork by**. Or use **Import design** with a trusted Studio export for the same app. Only the After Effects preview simulates loading text.
4. Click **Test compatibility**. If it passes, close the target app and any renders. Click **Apply splash**, verify the path and confirm. Protected folders may require **Run as administrator**.
5. Reopen the app and check that a document opens. To undo the change, close the app, choose the same installation and click **Restore original**.

## Compatibility

[![Windows checks](https://github.com/SparksAbhi/splashcut/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/SparksAbhi/splashcut/actions/workflows/windows.yml) &nbsp; [Live dashboard](https://sparksabhi.github.io/splashcut/#compatibility) · [Test a build](BETA.md) · [Submit a report](https://github.com/SparksAbhi/splashcut/issues/new?template=compatibility.yml) · [All reports](https://github.com/SparksAbhi/splashcut/issues?q=is%3Aissue%20label%3Acompatibility)

Each year summarizes the builds listed below. **Untested** means we need evidence. **Partial** and **Files only** stop short of a complete app test. **Passed** requires a visible custom splash, launch, document check and successful restore on a specific build. **Issue** flags a failure and **Mixed** means successes and failures were both reported.

<!-- dashboard:start -->
| Windows app | 2024 | 2025 | 2026 | 2027 |
| --- | :---: | :---: | :---: | :---: |
| After Effects | Untested | Partial | Untested | Files only |
| Photoshop | Untested | Untested | Untested | Untested |
| Premiere Pro | Untested | Untested | Untested | Untested |
| Illustrator | Untested | Untested | Untested | Untested |

- **After Effects 2025 · 25.6.4.3 · Partial** — Customized DLL, layout checked
- **After Effects 2027 · 27.0.1.10 · Files only** — Original DLL copy, switch and restore passed
<!-- dashboard:end -->

Windows checks build Splashcut, exercise the After Effects preview and test simulated resources for the other apps. Only reviewed build evidence changes the table. [What gets tested](BETA.md#how-reports-reach-the-dashboard)

## Pick your opening shot

| 01 · The Last Wall | 02 · August Line | 03 · Velvet Eclipse |
|:--:|:--:|:--:|
| ![Mikasa with a windswept red scarf](docs/art/wall-1x.png) | ![Rei over a seaside train](docs/art/august-1x.png) | ![Robin and Hancock under a gold crescent](docs/art/velvet-1x.png) |
| **04 · Seven After Midnight** | **05 · Reze** | **06 · Overdrive** |
| ![Seven figures under an eclipse](docs/art/midnight-1x.png) | ![Reze holding a red flower](docs/art/reze-1x.png) | ![A convertible chasing a flying hat](docs/art/overdrive-1x.png) |

<p align="center"><strong>07 · Goldfish Run</strong><br><img src="docs/art/goldfish-1x.png" width="530" alt="A giant goldfish breaks through a festival scoop"></p>

## Will my version work?

Splashcut checks the registry and standard Adobe folders, then reads build numbers. After Effects also remembers the last successful installation folder. If several versions are present, choose one explicitly. A detected version can have an unsupported file layout.

| Windows app | Browse to | Supported file layout |
| --- | --- | --- |
| After Effects | `AfterFX.exe` or `AfterFXLib.dll` | Three named PNG resources and the English credit in a compatible library. |
| Photoshop · experimental | `Photoshop.exe` | `Resources\IconResources.idx` version 1.0 with 368-byte records, one recognized splash key and matching low/high PSIcons archives. |
| Premiere Pro · experimental | `Adobe Premiere Pro.exe` | `PNG\pr_splash.png` and recognized scale variants. |
| Illustrator · experimental | `Illustrator.exe` | `ai_cc_splash.png` or `aiccsplash.png` alongside the executable, typically under `Support Files\Contents\Windows`. |

**Experimental workflows** have passed switch, corruption refusal, rollback and restoration tests on synthetic files. See [Compatibility](#compatibility) for real build results. Only the recognized layouts above are attempted. PNG sets can include `@3to2x`, `@2x` and `@3x`. Splashcut preserves each detected size. Photoshop retains its original icon bytes and changes the index references for `SplashBackground` or `Splash1080Background`. Application text and overlays may vary.

### After Effects checks

| Windows build | What we verified |
| --- | --- |
| 27.0.1.10 (2027) | All seven designs, credit changes, custom import, switching and byte-for-byte restoration on disposable copies of an original Adobe file. |
| 25.6.4.3 (2025) | All seven designs and the credit field on a previously customized sample. All 3,016 other resources matched. A clean installation and application launch remain untested. |
| Other x64 releases | Compatibility depends on the DLL layout. Run **Test compatibility** before installing. |

The test checks the original file, writes a design to a temporary copy and reads all three sizes back. It leaves the installation untouched. A passing file test cannot guarantee startup. Beta builds, unrecognized modifications, different image sizes and missing or ambiguous resources are refused.

<details>
<summary>Use the command menu for After Effects</summary>

Download and extract the [source ZIP](https://github.com/SparksAbhi/splashcut/archive/refs/heads/main.zip). Review the scripts and keep the folder intact. Open **Choose splash.cmd**. Pick **1–7**, choose an installation by number or paste a custom path, then enter your credit and confirm.

| Key | Action |
| --- | --- |
| **T** | Test compatibility on a disposable copy without installing. |
| **G** | Open the offline gallery and studio. You can also open `docs/index.html` directly. |
| **C** | Install a local `.splashcut` export. Only open packs you trust. |
| **R** | Restore the verified original Adobe library. |
| **Q** | Quit without installing. |

</details>

## Create a design

In [Make your own](https://sparksabhi.github.io/splashcut/#studio), describe a subject in motion, pick an art direction and copy the editable prompt into your preferred image generator. Or draw your own transparent PNG or WebP. A square cutout of at least 1024 pixels works well. Leave a small margin around hair, fabric and particles.

Select your app in Studio. Import the illustration, choose the panel and accent colors, and adjust the scale. Use accurate credits and artwork you have permission to share.

- **After Effects** exports a `.splashcut` pack with three sizes. Enter your credit in the Windows app.
- **Photoshop, Premiere Pro and Illustrator** export a PNG with your credit included. You can also import a finished landscape PNG close to 3∶2, ideally 1500 × 1000. Splashcut resizes the whole PNG without adding text.

The studio runs in the browser. It does not upload your file or send the prompt to an AI service. The desktop app runs locally and remembers the After Effects folder in `%LOCALAPPDATA%\Splashcut\folder.txt`. No account or API key is required.

## Restore and troubleshoot

- **Photoshop, Premiere Pro and Illustrator** save the files present at first use in a `Splashcut.<size>.original` folder beside the resources. Keep the folder and its `state.txt`. Hashes detect changes to the executable, resources and backup. They cannot establish whether those files were stock before first use. If the app fails to launch, close it and restore the backup. If a restore fails, keep the backup and repair the app through Creative Cloud.
- **After Effects** uses `Splashcut.original` and `Splashcut.sha256` in Support Files. The first is the verified backup. The second records the last switch.
- **After an Adobe update**, recheck compatibility. When Splashcut verifies a clean, updated After Effects installation, the next switch saves that build’s original and keeps any previous backup in a separate `.bak` file.
- **After Effects original needed** can appear if an older tool changed the splash or Splashcut lost its backup history. Use the dialog to select the original Adobe backup for the same build. If you have no backup, reinstall After Effects in Creative Cloud. Select the reinstalled version and retry. A successful recovery keeps a verified original for future switches.
- **Credit too long** means it exceeds 32 UTF-8 bytes. Some characters take multiple bytes. Control characters, `=` and `$` are reserved. Use a shorter display name if the app clips the line.
- **Export too large** means the pack exceeds the studio’s size limit. Reduce the art size or simplify fine textures, then export again.

## Under the hood

The [Windows app](desktop) uses WPF, .NET Framework and Windows PowerShell 5.1. It embeds the seven designs and installer in a single executable. The **Open studio** button launches the website in your browser. The desktop installer runs locally.

To build from a reviewed checkout on Windows x64 with .NET Framework 4.8, run the following in Windows PowerShell. The desktop test exercises the compiled app, version selection, previews, credit checks and a temporary copy of your original. Supply `-Pack` to include a custom design.

```powershell
.\Build.ps1
.\tests\Products.ps1
.\tests\Desktop.ps1 -Original 'D:\Apps\Adobe After Effects 2027\Support Files\AfterFXLib.dll'
```

[AdobeFiles.cs](desktop/AdobeFiles.cs) handles Photoshop, Premiere Pro and Illustrator. It checks replacements in memory, stages them beside the originals and rolls back completed replacements if a later step fails. [Products.ps1](tests/Products.ps1) builds disposable fixtures without Adobe files. Format references include [SplashPatch](https://github.com/TheOneCodes/SplashPatch/tree/master/SplashPatchEngine), [PShop](https://github.com/jz5/pshop) and [PSIRM](https://github.com/CoolCat467/PSIRM).

[Splashcut.ps1](Splashcut.ps1) accepts the known pristine 27.0.1.10 hash or an original AfterFXLib.dll with a valid Adobe signature. The installer binds each backup to its SHA-256 and builds from that verified original each time.

[SplashResources.cs](SplashResources.cs) locates the English credit in read-only data and uses the Windows resource API to replace the three named PNGs in a staged copy. It checks image dimensions, resource languages, the resulting image bytes and the other sections, then recomputes the Windows checksum. Splashcut swaps the file with a rollback copy. The PE checksum is separate from Adobe’s digital signature. A modified file does not carry Adobe’s signature.

The three RGBA PNGs measure 766 × 516, 1149 × 774 and 1532 × 1032. The upper-left panel covers the area behind the application text. A version 1 pack is JSON with `format` set to `splashcut-v1` and `images` holding three base64 PNGs in resource order **1×, 2×, 1.5×**. Keep the combined size at or below 3,711,656 bytes after rounding each image size up to eight bytes.

To list installations and test a specific design, run these commands in Windows PowerShell from the project directory. For a single detected installation you can omit `-InstallPath`.

```powershell
.\Splashcut.ps1 -List
.\Splashcut.ps1 -InstallPath 'D:\Apps\Adobe After Effects 2025' -Design august -Credit 'Studio' -CheckOnly
```

The [test script](tests/Check.ps1) takes a verified original as input and works on disposable copies. Optionally supply `-Pack` to test a browser export.

```powershell
.\tests\Check.ps1 -Original 'D:\Apps\Adobe After Effects 2027\Support Files\AfterFXLib.dll'
```

Contributions are welcome. Include the build, the exact steps and the result. Keep personal paths, logs with private data, application binaries and local backups out of issues and pull requests. For a compatibility report, include whether the file test, launch and restore each worked.

## Credits and license

The software is [MIT licensed](LICENSE). The gallery includes fan artwork and AI-assisted illustrations. The code license excludes the illustrations, characters and brand assets. Their respective owners retain their rights. Splashcut is an independent community project unaffiliated with Adobe or the franchises depicted.
