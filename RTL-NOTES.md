# Arabic interface and right-to-left layout: reference notes

Reference branch for #496. It adds the Arabic interface (from #493) on top of `main` and shows one way to handle right-to-left (RTL) layout. It does not fix the four display defects listed in #496.

## Files changed

| File | Change |
|---|---|
| `src/OverTranslate/Resources/Strings.ar.xaml` | The Arabic dictionary from #493, plus the 18 keys added to `main` since then (window titles from #498, screenshot hints from #499). Keys match `Strings.en.xaml` exactly. |
| `src/OverTranslate/Services/LocalizationService.cs` | Registers `ar` in `Options` with the existing `S.Lang.Arabic` key, adds an Arabic font list (Segoe UI Variable Text has no Arabic glyphs), and calls `InterfaceDirection.Apply` from `Apply`. |
| `src/OverTranslate/Services/InterfaceDirection.cs` | **New.** The only place the interface direction is decided and applied. |
| 13 window XAML files under `Views/Capture`, `Views/Overlay`, `Views/QuickTranslate`, `Views/Realtime` | One attribute each: `FlowDirection="LeftToRight"` on the `<Window>` root. |
| `src/OverTranslate/Views/Overlay/AnnotationTextEditor.cs` | The same opt-out, in code, because this window has no XAML. |
| `src/OverTranslate/OverTranslate.csproj` | Adds `ar` to `SatelliteResourceLanguages`, following the rule in that file's comment: keep the framework satellites for the UI languages the app ships. |
| `src/OverTranslate.Tests/LocalizationServiceTests.cs`, `StringsParityTests.cs` | Arabic added to the expected language list and to the parity check. |

## Where the direction is managed

`InterfaceDirection` (one file):

1. `IsRightToLeft(language)` holds the list of RTL interface languages. Today that is only `ar`. A later RTL language (Persian, Hebrew, Urdu) is one entry here plus its `Strings.*.xaml`.
2. `Apply(language)` runs on every language change, through `LocalizationService.Apply`. It sets the direction on every window that is already open. The first time it runs, it also registers a class handler for `Window.Loaded`, so every window opened later gets the same direction.
3. The direction is set with `SetCurrentValue`, never as a local value. That keeps a window's own `FlowDirection` distinguishable from the one set here, however many times the user switches language. Switching back to English puts every window back to left to right with no restart.

## How a new window gets it

- **A new page, card, dialog overlay or control inside an existing window:** nothing to do. WPF's `FlowDirection` is inherited down the element tree, and a `Popup` (combo box drop-downs, context menus) is mirrored with the element it belongs to.
- **A new top-level `Window`:** nothing to do. The `Loaded` class handler sets its direction when it opens. No list to update, no base class.
- **A new window drawn over another application in screen coordinates:** add `FlowDirection="LeftToRight"` to its `<Window>` root. This is the only per-window work, and only for this kind of window.

## What keeps its direction, and why

RTL in WPF mirrors the whole coordinate system of an element, not just its text: `Canvas.Left`, margins and horizontal alignment all count from the right edge. That is what the app's own interface needs. It is wrong for a window whose content lines up with pixels on someone else's screen.

These windows keep `LeftToRight`:

| Window | Why |
|---|---|
| `ScreenCaptureWindow`, `OverlayWindow`, `AnnotationTextEditor` | Selection rectangle, translated blocks and annotations are placed in screen coordinates over the capture. |
| `RealtimeBlockWindow`, `RealtimeEditWindow`, `RealtimeDockHandleWindow` | Same, over the watched application, and the dock handle is tied to the right edge of the screen. |
| `ToolbarWindow`, `AnnotationPanelWindow`, `QuickTranslateHintWindow`, `RealtimeControlWindow`, `RealtimeAppearancePanel`, `RealtimeFramingPanel`, `RealtimeProfilePanel`, `RealtimeTranslationPanel` | Controls that sit next to the session windows above and are positioned from them. Kept as they were in the Arabic build tested in #496; their text is still translated. They could follow the interface later by deleting the attribute, after checking that their placement code does not assume left to right. |

The translated text inside the overlays is not affected by any of this. It already takes its own direction from the text and target language (`Layout/TextDirection.cs`, added for Persian in #372), whatever the interface language is.

## What this approach does not solve

- **Mixed-direction strings:** brackets and digits next to Latin text inside an Arabic sentence (defects 2 and 3 in #496). That is per string or per element, not per window.
- **Fixed widths sized for shorter names** (defect 1 in #496).
- **Digit shapes:** contextual number substitution on an Arabic Windows (defect 4 in #496).

## How it was checked

- Debug build of the solution: 0 errors.
- Unit tests: 5428 pass. The 13 that fail (Arabic OCR sample, glossary file handling, OpenAI context, `UpdateCardState` date format) fail the same way on unmodified `main` on the same machine (Arabic Windows locale), so they are not caused by this branch.
- Live switch, in a test build isolated from the installed app's settings: the real interface-language picker was driven English → Arabic → English → Arabic. After each switch: `ShellWindow` and two plain `Window`s that are not mentioned anywhere in the code (one opened before the switch, one after) took the interface direction; `RealtimeDockHandleWindow` and a plain window with its own `FlowDirection` kept `LeftToRight`. 18 of 18 checks passed. The probe that did this is not in the branch.
