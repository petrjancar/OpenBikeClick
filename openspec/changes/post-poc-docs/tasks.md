# Tasks

## 1. Post-POC rules (design D4)

- [ ] 1.1 Add the status note under the title of `docs/poc-spec.md`. Verify it links to `openspec/specs/`, and that nothing else in the file changed (`git diff --stat` shows only added lines).
- [ ] 1.2 Update `AGENTS.md`: introduction, the requirements line, "Agreed scope" in place of "One purpose", and `CONTRIBUTING.md` and `docs/images/` in the layout. Keep the build and test commands and the header checks; replace the coverage block with a link to CONTRIBUTING.md. Verify every file the layout and the links name exists once group 3 is done.
- [ ] 1.3 Update the context and the specs rule in `openspec/config.yaml`. Verify `openspec instructions proposal --change post-poc-docs --json` returns the new context, and that `openspec validate --specs --strict` passes.

## 2. Contributor docs (design D2)

- [ ] 2.1 Add `CONTRIBUTING.md` with the contents of D2, taking the build, coverage and installer commands from the current `AGENTS.md`, `README.md` and `ci.yml`. Verify:
  - each command is the one CI runs, or runs locally as written (build, test, coverage gate, `build-installer.ps1 -Version 1.2.3`);
  - every relative link points to a file that exists.

## 3. Screenshots (design D3)

- [ ] 3.1 Add `docs/images/make-screenshots.ps1`. Verify on the development PC:
  - with the app not running, it fails and says so;
  - with `-Theme` opposite to the Windows app mode, it fails and names the setting;
  - with the app running without a controller, `-OutDir` in a scratch folder writes a PNG of the window alone, with rounded transparent corners;
  - it changes no file in the repository during these checks.
- [ ] 3.2 Developer step: take the pictures.
  1. Start OpenBikeClick, connect the right-hand Click V2 and MyWhoosh, shift a few times with Y and B, and open the Status page.
  2. Run `pwsh docs/images/make-screenshots.ps1 -Theme light` with Windows in light mode.
  3. Switch Windows to dark mode (Settings, Personalization, Colors, "Choose your mode"), wait until the app follows, and run it with `-Theme dark`.
  4. Look at both pictures in `docs/images/`.

  Send back: "done", or what in the pictures should not be published.

## 4. Rider docs (design D1)

- [ ] 4.1 Rewrite `README.md` with the sections of D1 and the pictures of 3.2. Verify:
  - every button, page and setting named in the steps appears with the same text in the app's XAML;
  - every relative link and both picture paths exist;
  - nothing for developers is left in it except the link to CONTRIBUTING.md.

## 5. Record and close

- [ ] 5.1 Check that every commit builds and passes: `git rebase --exec "dotnet build -c Release && dotnet test -c Release --no-build" origin/main`. Verify it exits 0.
- [ ] 5.2 Open the pull request `docs: split readme and contributing after the poc`. Verify `build-test`, `commit-messages` and `pr-title` pass, and that the README renders on the pull request's branch on GitHub with the picture.

## Workflow follow-up

- Archive the change with `openspec archive post-poc-docs --skip-specs` as the last commit of the pull request (`docs(openspec): archive post-poc-docs`).
- Developer step: merge the pull request.
- Next changes, in the developer's order: Dependabot, the GitHub link in About, the notice of new releases (like WinParted's).
