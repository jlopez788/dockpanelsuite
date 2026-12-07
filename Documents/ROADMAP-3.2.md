# DockPanelSuite v3.2 Roadmap

## Release Goal

**v3.2** is a **non-breaking** stabilization and modernization release designed to bring DockPanelSuite cleanly onto modern .NET while preserving full backward compatibility for existing .NET Framework applications.

- **Target Frameworks:** `net10.0-windows` (primary) and `net48` (backward compatibility)
- **Compatibility Guarantee:** No breaking public API changes; additive theme options and bug fixes only
- **Companion Plan:** See [ROADMAP-4.0.md](./ROADMAP-4.0.md) for breaking architectural modernization

---

## Milestone 1 — Modernization Baseline, CI & Critical Crash Fixes

- [x] **PR #722** — Multi-target `net10.0-windows` + `net48`, add Visual Studio 2022 Light/Dark themes, update CI/packaging scripts, and fix rapid tab-close clicks unexpectedly floating the next tab (#584)
- [x] **#706** — Fix `InvalidOperationException` ("Collection was modified") and drag `NullReferenceException` when docking or activating/restoring a floating window
- [x] **#715** — Remove redundant `Contains` scan in `DockContentCollection.IndexOf` and add unit test coverage

---

## Milestone 2 — State Invariants, Focus & Interop Stability

- [ ] **#668** — Guard `ActiveContent` state transitions during hide, close, and float operations before invariant checks fire
- [ ] **#714** — Stabilize window-list and focus restoration when switching between panes and documents
- [ ] **#718** — Fix `MDIWindowListItem` population and active-item synchronization on `MenuStrip`
- [ ] **#681** — Preserve child control styling/state (e.g., `RichTextBox` formatting/colors) across WinForms handle recreation when floating
- [ ] **#666** — Resolve `TopMost` Z-order edge cases between parent forms, floating windows, and docked panes

---

## Milestone 3 — Opt-In Theme Polish, Documentation & Release Prep

- [ ] **#665** — Add customizable side vs. top tab padding metrics in the VS 2015 theme with backward-compatible defaults
- [ ] **#716, #697, #700, #701, #710** — Add architecture documentation and a "How Do I..." cookbook under `docs/` covering:
  - Core class relationships (`DockPanel`, `DockWindow`, `DockPane`, `FloatWindow`, `DockContent`)
  - Side-by-side docking and nested pane placement
  - Startup XML layout persistence and fallback handling
  - Client area sizing and visibility checks
- [ ] **Community PR Audit** — Review, rebase, and triage existing open upstream Pull Requests
- [ ] **Release Engineering** — Verify NuGet packaging, deterministic builds, SourceLink/symbols (`.snupkg`), and cut `v3.2.0`

---

## Release Criteria

1. Solution builds cleanly for both `net10.0-windows` and `net48` with zero errors.
2. Automated WinForms NUnit test suite passes in CI for all Milestone 1–3 fixes.
3. No breaking changes to existing v3.1 public APIs or XML layout format.
4. `DockSample` launches and exercises all shipped themes (VS2012, VS2013, VS2015, VS2022).

---

## Deferred to v4.0

Items requiring breaking API or structural changes are tracked in [ROADMAP-4.0.md](./ROADMAP-4.0.md), including:
- Unified `PerMonitorV2` High-DPI scaling (#693)
- `FloatWindow` host and live-drag architecture refactor (#713, #717, #682)
- Deep keyboard tab routing and Windows UI Automation (`UIA`) support (#690)
- Opt-in multi-line tabs and "Close All" toolbar features (#705, #711)
