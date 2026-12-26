# Violeta

[Español](README.md) · **English**

A Windows program that helps prepare **textile DTF** gang sheets with CorelDRAW, made for people who aren't designers. It's named after the violet background it uses to reveal white boxes and missing parts before printing.

![Violeta](docs/screenshot-en.png)

> **Test version.** The part that drives CorelDRAW was tested against a simulated Corel and has connected to CorelDRAW 2026, but each step still needs real testing. Try it on a copy of your file first.

## What it does

1. **New sheet:** creates the Corel page with a violet background that isn't exported.
2. **Prepare image:** removes the background without erasing the same color inside the logo, and makes halftones for dark or light fabric. Dots are based on the printed size, so the same lpi looks the same on any image. You can load several files or a folder, use the same settings for all and send them together.
   It can also add a **cut outline** for printable TPU or vinyl: the logo is printed whole and the plotter only cuts the edge.
3. **Vectorize:** runs PowerTRACE with simple options.
4. **Arrange:** repeats designs and places them to use less length.
5. **Export:** checks the sheet and exports a PDF 1.7, which supports transparency. If there are outlines, they go in a separate cut PDF.
6. **Check a PDF:** warns if the format doesn't support transparency or if images have a white box. Works without Corel.

It looks for new versions on GitHub when it opens (you can turn that off) and updates with one click. It never sends your files anywhere. Change the language and theme (light, dark or same as Windows) in Settings.

## Use it

**[Download the latest version](https://github.com/Galahad555/Violeta_dtf_maker/releases/latest)** (`Violeta.zip`).

You need Windows 10 or 11 and, for steps 1, 3, 4 and 5, CorelDRAW open. Instructions and a guided test are in [README.txt](README.txt).

## Build it

On Windows, double-click `compilar.bat`: it uses the compiler that ships with the system. On Linux, run `./compilar.sh` with Mono (`mono-devel` package). The program ends up in `dist/`.

Tests: `dist\Pruebas.exe .`

## Releasing a version

1. Change the number in `src/Version.cs`.
2. Add that version to `CAMBIOS.md`, with `es:` and `en:` lines.
3. Push to `main`. GitHub builds, tests and publishes it, and users see the notice.

The repo must be public for updates to work.

## Adding a language

Texts live in `src/Idioma.cs`, keyed by the Spanish string. The tests fail if any text lacks its English translation.

## To do

- [ ] Test every step with a real CorelDRAW
- [ ] Open it from a button inside Corel
- [ ] Per-shop settings
- [ ] Registration marks for plotters
- [ ] White and varnish layers for UV DTF

Independent project, not affiliated with Corel. CorelDRAW and PowerTRACE are trademarks of their owners.
