## Why

The dots next to "Connected" and the other states on the Status page keep the colour of the old theme when Windows switches between light and dark while the app is open. The developer's dark README screenshot for 1.0.0 showed it: the MyWhoosh dot was the dark green of the light theme, next to the controller's light green one. The developer asked to fix it before release 1.0.0.

## What Changes

- The dots on both cards take the colour of the current theme, also when it changes while the app is open and the state stays the same.

Not in this change: any colour itself, and the README screenshots, which the release pull request updates. The design canvas already shows the right colours in both themes.

## Capabilities

### Modified Capabilities

- `status-ui`: new requirement that the state dots follow the theme.

## Impact

`src/OpenBikeClick.App`: `StatusPage.xaml`, `StatusPage.xaml.cs` and `Ui.cs`. No new dependency.
