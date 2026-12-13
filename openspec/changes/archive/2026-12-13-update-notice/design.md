## Context

- The app has no network code apart from the local OBC server. `AppServices.Version` is the informational version without build metadata: `0.4.1`, `0.4.1-dev`, `0.4.1-dev.57` and, after this change, `0.5.0-beta.1`.
- Settings are an `AppSettings` record saved as `settings.json` by `JsonSettingsStore`, changed through `SettingsService.Update`. `SettingsViewModel` already reaches the shell through `IAppActions.OpenWebPage` (about-link).
- `release.yml` takes only `vX.Y.Z` tags, through `get-version.ps1 -Tag`. `build-installer.ps1` already accepts a Semantic Versioning pre-release such as `1.2.3-beta.1`.
- WinParted's update notice is the model (its `update-notice` spec, `UpdateCheck` and `UpdateService`). Its code is the developer's and MIT; ideas are reused, the code is written anew for this architecture.
- The UI design lives on the canvas recorded in `docs/ui-design/README.md`; UI changes update it first.

## Goals / Non-Goals

**Goals:**
- Every decision about releases and versions is a pure function in Core, tested without a network.
- The request to GitHub sits behind an interface with a thin adapter, like the other OS and hardware adapters.

**Non-Goals:**
- Downloading or installing the update, checking it, or any update channel other than GitHub Releases.
- Checking again while the app runs; a ride may last hours, and a start-up check is enough.
- Pre-release labels other than `beta.N` (`alpha`, `rc`). The app's comparison handles any Semantic Versioning label, so adding one later touches only the release workflow.

## Decisions

### D1. Versions and releases as pure functions (Core, `Updates`)

- `SemanticVersion`: parses `X.Y.Z[-pre][+build]`, with or without a leading `v`, and orders by Semantic Versioning 2.0.0 precedence: numeric parts first; a version with a pre-release label comes before the same version without one; labels compare identifier by identifier, numeric identifiers numerically and below alphanumeric ones, and a shorter label first when all shared identifiers are equal. Build metadata is dropped. Written here rather than taken from a package: about a hundred lines, and no new dependency to clear.
- `ReleaseList.Parse(json)`: reads the array that `GET /repos/{owner}/{repo}/releases` returns into `ReleaseInfo(Tag, IsPrerelease, IsDraft, PageUrl)`. Entries without a tag or an `https` page URL are skipped. Anything other than an array throws `JsonException`.
- `UpdateCheck.FindNewer(releases, current, includePrereleases)`: the highest eligible release newer than `current`, as `AvailableUpdate(Version, IsPrerelease, PageUrl)`, or null. Drafts never count; pre-releases only with the switch; unparsable tags are ignored. The GitHub flag decides what a pre-release is, as in WinParted; our workflow sets it exactly for `-beta.N` tags.

Alternative: compare only X.Y.Z like WinParted. Rejected: this app's versions carry pre-release labels (`-dev`, `-beta.N`), and 0.5.0 must count as newer than 0.5.0-beta.2.

### D2. The release feed

- `IReleaseFeed.GetReleasesAsync(CancellationToken)` returns the parsed list or throws.
- `GitHubReleaseFeed(HttpClient, string version)` sends one `GET https://api.github.com/repos/petrjancar/OpenBikeClick/releases?per_page=30` with `User-Agent: OpenBikeClick/<version>` and `Accept: application/vnd.github+json`, and nothing else. A status other than 2xx throws `HttpRequestException` naming the status. The 30 newest releases are enough: an eligible newer one is always among them.
- The `HttpClient` is created in `AppServices` with a 10 s timeout and the system proxy. Tests give the adapter a recording `HttpMessageHandler`, so the request itself (URL, method, headers, no body) is tested.

### D3. The check at startup (Presentation, `UpdateService`)

`UpdateService(SettingsService, IReleaseFeed, UpdateNoticeViewModel, IUiDispatcher, ILogger)` has `CheckAsync(SemanticVersion current, CancellationToken)`:

- reads the switches from `SettingsService.Current` once, so a change during this run applies from the next start;
- with checks off: logs "Update check skipped (turned off)" and returns without touching the feed;
- otherwise asks the feed, picks the update with `FindNewer`, logs the outcome ("0.4.1 is up to date (12 releases, pre-releases ignored)" or "0.5.0 (pre-release) is available") and posts `notice.Show(update)` to the UI thread;
- catches every exception except cancellation and logs "Update check failed: <type>: <message>".

`AppServices.StartAsync` starts it without awaiting it, after the runtime has started, so the controller and the server never wait for GitHub.

The log is the file log (`ILogger`), not the Status page's activity log: nothing about the check is shown, as the spec asks, and the Status log stays about the ride.

### D4. The notice (Presentation, `UpdateNoticeViewModel`)

- `Show(AvailableUpdate)` opens the notice the first time it is called in a run and ignores later calls, also after the notice was closed.
- `IsOpen` (two-way, so the InfoBar's own close button closes it), `Message` ("OpenBikeClick 0.5.0 is available." or "OpenBikeClick 0.5.0-beta.1 is available. This is a pre-release."), `ViewReleaseCommand` (→ `IAppActions.OpenWebPage(PageUrl)`, notice stays open).
- The texts stay in English like the rest of the app.

### D5. The notice in the window

- The `NavigationView` content becomes a two-row grid: the page (`*`) and, below it, an `InfoBar` (`Auto`) aligned right, 440 px wide, with the page's 24 px right margin and 16 px below, as in WinParted. Being in its own row, it pushes the page up instead of covering it; when closed it takes no space.
- `Severity="Informational"`, `IsClosable="True"`, `ActionButton` "View release". An `InfoBar` does not take focus when it opens.
- When it opens, the `InfoBar` itself raises a UI Automation notification with its message, so Narrator reads it once; the window adds none, which would read it twice (as in WinParted). The close button in the template gets the name "Close update notice" once loaded and again when the notice opens.

Alternative: a message bar at the top of the Status page, with the error and warning messages. Rejected by the developer: the notice should be seen on every page, as in WinParted.

### D6. Settings

- `AppSettings` gains `CheckForUpdates = true` and `IncludePrereleases = false` (optional record parameters, so existing callers stay). `JsonSettingsStore` writes `checkForUpdates` and `includePrereleases`; a file without them reads with those defaults, because the file class initializes them.
- `SettingsViewModel` gains `CheckForUpdates` and `IncludePrereleases`, saved at once through `SettingsService.Update`, without applying anything in this run.
- `SettingsPage`: a new "Updates" section between Logging and About, one card with two rows like "Raw BLE dump" (title, secondary text, switch with On/Off) and a privacy line below:
  - "Check for updates when OpenBikeClick starts" — "Asks GitHub once at startup and shows a notice when a newer version is out."
  - "Include pre-releases" — "Early versions that may be less tested." `IsEnabled` follows `CheckForUpdates`.
  - "Nothing about your PC, controller or rides is sent. A new version is never downloaded or installed by the app."

### D7. Pretend version

`--pretend-version X.Y.Z[-pre]` on the command line makes `UpdateService` compare against that version instead of `AppServices.Version`. It is for the developer check: no newer release than the running build exists otherwise. An invalid value is logged and ignored. Settings, the log and the About card keep showing the real version.

### D8. Pre-release releases

- `get-version.ps1 -Tag` accepts `vX.Y.Z` and `vX.Y.Z-beta.N` (N without leading zeros), requires X.Y.Z to equal the project's version, and prints the full version (`1.2.3-beta.1`). Without `-Tag` it still checks only `vX.Y.Z`, so a published beta does not count as the release.
- `release.yml` builds the installer with that version, and the publish step adds `--prerelease` when the version contains `-`. GitHub never makes a pre-release the "latest" release.
- `test-get-version.ps1` gains cases for valid, malformed and mismatched beta tags, and for a project whose beta is tagged but not released.

### D9. Docs

- README: "Update" says that the app tells you about new versions (switches in Settings) and that you still run the installer; "Privacy" names the one request to GitHub and how to turn it off.
- CONTRIBUTING and `docs/git-workflow.md`, Releasing: how to publish a pre-release (`v0.5.0-beta.1` on `main`, the version unchanged), and that riders see it only with "Include pre-releases" on.
- AGENTS.md: the release feed joins the list of adapters.

### D10. Design first

Before the code, the design canvas gets the notice at the bottom of the Status page (light and dark) and the Updates section on Settings; the canvas also gets the "Off" label to the right of the switches, as the app draws it. The developer approves the canvas with this proposal, and its version goes into `docs/ui-design/README.md`.

## Risks / Trade-offs

- [GitHub's unauthenticated limit is 60 requests per hour per IP; a shared network may exhaust it] → one request per start; a 403 is a silent failure, and the next start tries again.
- [A stale local build, such as 0.4.1-dev after 0.4.1 is out, shows the notice] → correct by Semantic Versioning, and CI makes the next pull request raise the version, so it happens only with old builds.
- [A rider on a beta with the pre-release switch off does not hear about the next beta, only about the final release] → same as WinParted; the switch says what it does.
- [A firewall or proxy blocks `api.github.com`] → silent failure, logged; the ride is unaffected.
- [The app now talks to the internet, which the README promised it would not] → the README changes with the code, the switch turns it off, and the request carries nothing about the rider.

## Migration Plan

Settings files of older versions read with the new defaults (D6), so the first start after the update checks for updates. Nothing to roll back: turning the switch off restores the old behaviour.
