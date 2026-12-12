# Design

## Context

- `MainWindow` draws its own title bar: `ExtendsContentIntoTitleBar = true` and `SetTitleBar(AppTitleBar)`. The title bar row in `MainWindow.xaml` is 40 px tall.
- Windows draws the caption buttons. Their colours come from `AppWindow.TitleBar`; its `PreferredTheme` is left at its default, so the buttons use light-mode colours in both themes. Their height comes from `PreferredHeightOption`, left at `Standard` (32 px).
- The approved UI design says "The theme follows Windows" (`docs/ui-design/README.md`); the app's content does, the caption buttons do not.
- WinParted (same author, MIT) sets `PreferredTheme` from the root element's `ActualTheme`, updates it on `ActualThemeChanged`, and uses `TitleBarHeightOption.Tall` with a 48 px title bar.

## Goals / Non-Goals

**Goals:**
- Caption buttons readable and correctly coloured in both themes, including after a mode switch while the app runs.
- Caption buttons as tall as the title bar.

**Non-Goals:**
- A theme setting in the app; the app keeps following Windows.
- Other changes to the title bar, such as buttons in it, or to the pages.

## Decisions

### D1. Caption button theme follows the root element's theme

In the `MainWindow` constructor, after `SetTitleBar`: set `AppWindow.TitleBar.PreferredTheme` to `TitleBarTheme.Dark` or `TitleBarTheme.Light` from the window content's `ActualTheme`, and set it again on `ActualThemeChanged`. This follows the theme the content actually uses, so the buttons and the content cannot differ.

Alternative: `TitleBarTheme.UseDefaultAppMode`, which follows the Windows app mode directly. Rejected: it follows Windows, not the content, and would drift if the app ever got its own theme setting. The explicit mapping is two lines.

Alternative: set every `Button*Color` of `AppWindow.TitleBar` by hand for each theme. Rejected: more code that has to match Windows' own colours.

### D2. Tall title bar

Set `AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall` (48 px) and make the title bar row in `MainWindow.xaml` 48 px tall, so the drag area and the buttons match. The icon and the app name stay vertically centred. The content moves 8 px down; the minimum window size (640 × 720) leaves the log enough rows.

Alternative: keep 40 px and use `Standard` buttons, with a 32 px row. Rejected: Windows 11 apps with a navigation pane use the tall title bar, as WinParted does.

### D3. How the fix is checked

The caption buttons are drawn by Windows outside the XAML tree, and the app project has no test project; a unit test would only restate the two assignments. The project rule asks for a regression test before the fix of a bug found by hand. Here the check is a developer step instead, on the same PC and with the same steps as the report: in dark mode, point at each caption button, then switch the mode with the app open. **This exception needs the developer's approval with this proposal.**

### D4. Screenshots

Both pictures are retaken with `docs/images/make-screenshots.ps1`, because the title bar is taller in both themes. The README shows them with:

```html
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/screenshot-dark.png">
  <img alt="…" src="docs/images/screenshot-light.png">
</picture>
```

CONTRIBUTING.md, Screenshots, again asks for both pictures.

### D5. Commits

`fix(status-ui): match the caption buttons to the theme` for the code, `docs: show the dark screenshot in the readme` for the pictures, README and CONTRIBUTING, then the archive. Branch `fix/caption-buttons`.

## Risks / Trade-offs

- [`PreferredTheme` does nothing on an older Windows build] → The app supports Windows 11 only (distribution spec), where it is available; the build would fail if the SDK lacked the API.
- [A taller title bar leaves less room for the log] → 8 px at the minimum height of 720 px; the developer checks the narrow and short window in task 2.1.
