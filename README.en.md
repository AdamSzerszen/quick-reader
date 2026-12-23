# Quick Reader

[Polski](README.md) | **English**

A Windows app that guides your eyes through text on the screen. You select a rectangle, and the app recognises the text in it (OCR), highlights one group of words after another and dims the rest. As it nears the end of the visible text, it scrolls the page with the mouse wheel by itself.

It works on the screen image, so it needs no plugins for your browser, PDF reader or editor.

The interface is available in English and Polish.

## Requirements

- Windows 10 version 2004 or later, or Windows 11
- at least one Windows language with OCR support, preferably the language of the texts you read
- .NET 10 SDK, only to run from source

## Download

Get the ZIP file from the [releases](https://github.com/AdamSzerszen/quick-reader/releases) page, unpack it and run `QuickReader.exe`. You don't need .NET. The app is not digitally signed, so Windows may show a SmartScreen warning the first time you run it.

## Running from source

```
dotnet run --project src/QuickReader.App
```

The app opens no window at startup. Its icon appears in the system tray.

## Usage

1. Press `Ctrl+Alt+R` with the cursor on the monitor that shows the text.
2. Select one column of text with the mouse.
3. After the countdown, read the highlighted groups of words.

| Key | Action |
| --- | --- |
| `Ctrl+Alt+R` | select an area; while reading, stops reading |
| `Space` | pause and resume |
| `↑` / `↓` | speed up or down by 25 words per minute (range 100–900); saved in the active profile |
| `Esc` | cancel the selection or stop reading |

While you read, `Space`, `↑`, `↓` and `Esc` control the app and don't reach other programs, even during a pause.

The mouse cursor can be anywhere. If it is outside the selected area when the page needs to scroll, the app moves it there for a moment, scrolls and puts it back. During a pause you can scroll the page yourself, and the app will find where it left off.

## Settings

Double-click the tray icon or choose **Settings…** from its menu. The window previews your changes as you make them.

Reading settings are stored in profiles. You can keep several, for example for different people or kinds of text. To switch quickly, use the **Profile** submenu of the tray icon.

A profile contains:

- reading speed
- maximum words in a group (1–8)
- highlight width, meaning the maximum characters in a group (10–60)
- dimming of the rest of the screen
- dimming of the current line outside the highlighted group
- highlight style: window, marker, underline or frame
- colour of the marker, underline or frame
- margin around the highlighted words
- font of the highlighted words: the original look from the screen or a font you choose
- size of the highlighted words (100–300% of the original)

The original look is enlarged as an image. With another font, the app shows the text recognised by OCR, so it may contain typos.

All profiles share one keyboard shortcut and one language. The **System default** language is Polish on Polish Windows and English everywhere else.

Settings are stored in `%AppData%\QuickReader\settings.json`.

## Limitations

- Select one column at a time. Words from neighbouring columns would be joined into one line.
- E-books that turn page by page are not supported. The app only scrolls with the mouse wheel.
- Windows running as administrator can't be scrolled. The app reads only the text visible in them.
- Lines cut by the top or bottom edge of the selection are skipped.

## Diagnostics

Coordinates `x,y,w,h` (top-left corner, width, height) are in physical screen pixels.

```
dotnet run --project src/QuickReader.App -- --probe x,y,w,h image.png
dotnet run --project src/QuickReader.App -- --read x,y,w,h log.txt [speed]
```

- `--probe` saves a capture of the area with boxes around words, plus a `.txt` file with the recognised text and OCR time.
- `--read` starts reading the given area at once and logs the lines read and each scroll.

## Tests

```
dotnet test
```

## Releases

Pushing a `vX.Y.Z` tag runs the tests, builds the app and publishes a release with a ZIP file and its SHA-256 checksum:

```
git tag v1.0.0
git push origin v1.0.0
```

A tag with a suffix, such as `v1.0.0-beta.1`, creates a pre-release. Running the **Release** workflow by hand only builds the package and publishes nothing.

## Project structure

- `src/QuickReader.Core`: line layout, word grouping, pacing, matching text after a scroll, profiles and the settings file format
- `src/QuickReader.App`: the WPF app with area selection, OCR, overlay, scrolling, shortcuts and the settings window
- `tests/QuickReader.Core.Tests`: tests of the logic in `QuickReader.Core`

## License

[MIT](LICENSE)
