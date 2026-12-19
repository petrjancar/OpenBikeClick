# OpenBikeClick

[![CI](https://github.com/petrjancar/OpenBikeClick/actions/workflows/ci.yml/badge.svg)](https://github.com/petrjancar/OpenBikeClick/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Shift gears in MyWhoosh with a Zwift Click V2. OpenBikeClick is a small Windows 11 app that reads the controller over Bluetooth LE and passes shifting and steering to MyWhoosh through the [OpenBikeControl](https://github.com/OpenBikeControl/openbikecontrol-protocol) protocol. Your smart trainer stays connected directly to MyWhoosh; the app only adds the controller.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/screenshot-dark.png">
  <img alt="OpenBikeClick's Status page with the controller and MyWhoosh connected" src="docs/images/screenshot-light.png">
</picture>

## Features

- **Y shifts up, B shifts down** on the right-hand Zwift Click V2. Each press is one shift, and quick presses are neither lost nor doubled.
- **Z steers left, A steers right** in a MyWhoosh ride, for as long as you hold the button.
- **Shows the button map:** the **Buttons** page has a picture of the controller with what each button does.
- **No pairing in Windows.** The app finds the controller itself and remembers it.
- **MyWhoosh finds the app by itself** when it searches for OpenBikeControl devices. MyWhoosh must run on the same PC.
- **Reconnects by itself** when the controller wakes from sleep, after the PC wakes up, when Bluetooth is turned off and on again, and when MyWhoosh restarts.
- **Connects when you want:** clear **Connect when the app starts** under the saved controller on **Devices**, and the app leaves the controller free until you press **Connect**. From then on it reconnects by itself.
- **Keeps running without its window:** turn on **Keep running when the window is closed** in **Settings**, and the close button hides the window while the app goes on as an icon next to the clock. Click the icon to open the window; right-click it for **Open** and **Quit**. Windows may put the icon behind the arrow for hidden icons; drag it from there to the taskbar to keep it in view.
- **Starts with Windows** if you want: turn on **Start with Windows** in **Settings**. With **Keep running when the window is closed** on as well, only the icon appears after you sign in. The app then also connects the controller at each sign-in; to leave it free for another app, clear **Connect when the app starts**.
- **Shows what is happening:** the state of the controller (with its battery level) and of MyWhoosh, and a log of every press and how long it took to pass on.

## Download and install

You need Windows 11 (x64) with Bluetooth LE. Nothing else has to be installed, and no admin rights are needed.

1. Download `OpenBikeClick-X.Y.Z-setup.exe` from the [latest release](https://github.com/petrjancar/OpenBikeClick/releases/latest) and run it.
2. The installer is not signed, so Windows SmartScreen may warn about it. Choose **More info**, then **Run anyway**. If Smart App Control is on in Windows Security, it blocks the app and offers no way around it.
3. Accept the licence terms, choose **Next** and then **Install**. The app is then in the Start menu as **OpenBikeClick**.
4. When the app starts for the first time, Windows Firewall may ask about network access. Allow **private networks**, so that MyWhoosh can find the app. Windows may ask for an administrator here.

## Connect

1. Open the app and go to **Devices**. Press **Scan**, then press any button on the right-hand Click V2 to wake it.
2. Press **Connect** next to it. The app remembers it and reconnects by itself from then on, also each time the app starts. To connect only when you are ready to ride, clear **Connect when the app starts** under it; the app then starts with **Connect** on the **Status** page.
3. Open MyWhoosh; if you installed it from the Microsoft Store, **Open MyWhoosh** on the **Status** page starts it. On its device pairing screen, press the button that searches for OpenBikeControl devices; when MyWhoosh finds OpenBikeClick and asks whether to connect, answer yes. MyWhoosh asks for this each time it starts. The **Status** page shows when it has connected.

Do not pair the controller in Windows, MyWhoosh, Zwift or Zwift Companion: it accepts one connection at a time.

## Update and uninstall

**Update:** when a new version is out, the app shows a notice at the bottom of its window; **View release** opens its page. Close the app and run the installer of the new version; if the app runs as an icon next to the clock, right-click the icon and choose **Quit**. Your settings are kept. The app never downloads or installs anything itself.

In **Settings**, **Updates**, you can turn the check off, or include pre-releases: early versions for riders who want to try them, which may be less tested. All versions are on the [releases](https://github.com/petrjancar/OpenBikeClick/releases) page.

**Uninstall:** Windows Settings, Apps, Installed apps, OpenBikeClick. Settings and logs stay in `%LocalAppData%\OpenBikeClick`; delete that folder if you do not want them.

## Limitations

- Only the right-hand Zwift Click V2 is supported, with the fixed assignment above, also shown on the **Buttons** page. The + button does nothing. The left-hand unit, the Click V1, Zwift Play and Zwift Ride do not appear in **Devices**.
- Only MyWhoosh on the same PC is supported and tested. The controller does not vibrate when you shift.
- Steering moves the rider across the road; it does not choose the direction at a junction, which MyWhoosh does not offer to OpenBikeControl devices yet. If MyWhoosh stops listing steering, the **Status** page shows "MyWhoosh did not report steering support"; the app still sends it.
- After about a minute without a press the controller goes to sleep, and the Status page shows it as **Asleep**. Press any button to wake it; that press does not shift or steer, and the app reconnects within a few seconds.
- One MyWhoosh at a time: a new connection replaces the previous one.

## Privacy

The app talks to the controller, over Bluetooth, and to MyWhoosh, through your PC's local network. Its only request to the internet is the update check: once at each start, it asks GitHub for the list of OpenBikeClick releases. That request names the app and its version, and nothing about your PC, controller or rides. With **Check for updates when OpenBikeClick starts** off in **Settings**, the app sends nothing to the internet.

## Problems

Settings are stored in `%LocalAppData%\OpenBikeClick\settings.json`. Logs are written to `%LocalAppData%\OpenBikeClick\logs`, one file per day, kept for 7 days; **Settings**, **Open log folder** opens them.

If something does not work, [open an issue](https://github.com/petrjancar/OpenBikeClick/issues) and attach the log of that day. For problems with the controller, first turn on **Raw BLE dump** in **Settings**, so that the log also records what the controller sends, and turn it off again afterwards.

## Contributing

Building, testing and how work is planned: [CONTRIBUTING.md](CONTRIBUTING.md).

## Licence

[MIT](LICENSE). The app ships third-party components under their own licences, listed in `THIRD-PARTY-NOTICES.txt` in its folder. The installer is made with [Inno Setup](https://jrsoftware.org/isinfo.php).
