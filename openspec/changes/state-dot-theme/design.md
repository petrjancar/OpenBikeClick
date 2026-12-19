## Context

`Ui.ToneBrush` looks the brush up in the application's resources when the card's tone changes. A brush found this way belongs to the theme of that moment, and nothing looks it up again when the theme changes. Everything else on the page uses `{ThemeResource}`, which follows the theme.

## Decisions

### D1. One style per tone

`StatusPage.xaml` gets one `Ellipse` style per tone whose `Fill` is a `{ThemeResource}`. The binding chooses the style instead of the brush, and WinUI then keeps the colour right. `Ui.ToneBrush` goes.

*Alternative:* looking the brushes up again on `ActualThemeChanged`. Rejected: it depends on the order in which WinUI updates the application's resources and raises the event, and a later dot could forget it.

### D2. How it is tested

The colours exist only in the WinUI project, which has no unit tests, as with the caption buttons (`caption-buttons`). The regression check is a temporary build that switches the theme of the window's content while the state stays the same, and compares the colour of both dots with the theme's own brush, for every tone and in both directions. It runs first without the fix, where it must fail. The developer then checks the real switch of Windows.
