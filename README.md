![Splashcut. Your first frame is yours, too.](docs/cover.png)

<p align="center">
  <a href="https://sparksabhi.github.io/splashcut/"><strong>Explore the gallery</strong></a> &nbsp; · &nbsp;
  <a href="https://github.com/SparksAbhi/splashcut/archive/refs/heads/main.zip"><strong>Download ZIP</strong></a> &nbsp; · &nbsp;
  <a href="https://sparksabhi.github.io/splashcut/#studio"><strong>Make your own</strong></a>
</p>

The first thing you see when you sit down to animate could be a train by the sea, a midnight eclipse or a goldfish escaping through a paper scoop. **Splashcut** lets you choose the artwork that greets you when After Effects opens.

Choose from seven designs, preview the transparent edges over different backgrounds, or make one from your own illustration. Add an **Artwork by** credit in the Windows menu.

> [!IMPORTANT]
> **Windows x64 · After Effects 2027 build 27.0.1.10 only.** The gallery works independently in a modern browser. Installation requires the exact supported Adobe file. The customized library is unsigned and can be blocked or replaced by updates. Keep your verified backup and restore before updating. No Adobe DLLs are distributed.

## Pick your opening shot

| 01 · The Last Wall | 02 · August Line | 03 · Velvet Eclipse |
|:--:|:--:|:--:|
| ![Mikasa with a windswept red scarf](docs/art/wall-1x.png) | ![Rei over a seaside train](docs/art/august-1x.png) | ![Robin and Hancock under a gold crescent](docs/art/velvet-1x.png) |
| **04 · Seven After Midnight** | **05 · Reze** | **06 · Overdrive** |
| ![Seven figures under an eclipse](docs/art/midnight-1x.png) | ![Reze holding a red flower](docs/art/reze-1x.png) | ![A convertible chasing a flying hat](docs/art/overdrive-1x.png) |

<p align="center"><strong>07 · Goldfish Run</strong><br><img src="docs/art/goldfish-1x.png" width="530" alt="A giant goldfish breaks through a festival scoop"></p>

## Install

1. Check the build in **Help → About After Effects**. Download and extract the entire ZIP. Keep the scripts and `docs` together. Review the source before running it.
2. Close After Effects and its render processes. Open **Choose splash.cmd**. If Windows denies write access to the app folder, use **Run as administrator**. If a downloaded script is blocked, review its contents and follow your device’s software policy.
3. Pick **1–7**. Accept the default or paste your own application folder, `Support Files` folder or `AfterFX.exe` path. The menu remembers the last successful folder for your Windows account.
4. Enter a short credit and confirm the target. Launch After Effects. English loading text is simulated in the gallery. Actual messages, fonts and localized credits may vary.

| Key | Action |
| --- | --- |
| **G** | Open the offline gallery and studio. You can also open `docs/index.html` directly. |
| **C** | Install a local `.splashcut` export. Only open packs you trust. |
| **R** | Restore the verified original Adobe library. |
| **Q** | Quit without installing. |

## Create a design

In [Make your own](https://sparksabhi.github.io/splashcut/#studio), describe a subject in motion, pick an art direction and copy the editable prompt into your preferred image generator. Or draw your own transparent PNG or WebP. A square cutout of at least 1024 pixels works well. Leave a small margin around hair, fabric and particles.

Import the illustration, choose the panel and accent colors, and adjust the scale. Keep the panel dark for the white loading text. Export **one .splashcut file**, then select **C** in the launcher. The credit preview stays separate so you can reuse the same pack with a different name. Use accurate credits and artwork you have permission to share.

The studio runs in the browser. It does not upload your file or send the prompt to an AI service. The installer runs locally and stores the selected folder in `%LOCALAPPDATA%\Splashcut\folder.txt`. No account, API key or third-party runtime is required for installation.

## Restore and troubleshoot

- **Return to the original** with **R**. Keep `Splashcut.original` and `Splashcut.sha256` in the installation’s Support Files folder. The first is the verified backup. The second records the last switch.
- **Unknown DLL or missing backup** means the tool cannot safely build a replacement. Restore your original through the tool that made the previous change, or repair the installation using Adobe’s installer. Never use a DLL from another build.
- **Credit too long** means it exceeds 32 UTF-8 bytes. Some characters take multiple bytes. Control characters, `=` and `$` are reserved. Use a shorter display name if the app clips the line.
- **Export too large** means the three images do not fit in the original resource space. Reduce the art size or simplify fine textures, then export again.

## Under the hood

[Splashcut.ps1](Splashcut.ps1) checks the original SHA-256, builds from that original each time, writes the three PNG resources and the English splash credit, recomputes the Windows file checksum, verifies the staged bytes and swaps the file with a rollback copy. The PE checksum is separate from Adobe’s digital signature. A modified file does not carry Adobe’s signature.

The three RGBA PNGs measure 766 × 516, 1149 × 774 and 1532 × 1032. The upper-left panel covers the area behind the application text. A version 1 pack is JSON with `format` set to `splashcut-v1` and `images` holding three base64 PNGs in resource order **1×, 2×, 1.5×**. Keep the combined size at or below 3,711,656 bytes after rounding each image size up to eight bytes.

To check compatibility without writing to the installation, run from the project directory in Windows PowerShell.

```powershell
.\Splashcut.ps1 -InstallPath 'D:\Apps\Adobe After Effects 2027' -Design august -Credit 'Studio' -CheckOnly
```

The [test script](tests/Check.ps1) takes a verified original as input and works on disposable copies. Optionally supply `-Pack` to test a browser export.

```powershell
.\tests\Check.ps1 -Original 'D:\Apps\Adobe After Effects 2027\Support Files\AfterFXLib.dll'
```

Contributions are welcome. Include the build, the exact steps and the result. Keep personal paths, logs with private data, application binaries and local backups out of issues and pull requests. Support for another build needs its own verified layout and restoration tests.

## Credits and license

The software is [MIT licensed](LICENSE). The gallery includes fan artwork and AI-assisted illustrations. The code license excludes the illustrations, characters and brand assets. Their respective owners retain their rights. Splashcut is an independent community project unaffiliated with Adobe or the franchises depicted.
