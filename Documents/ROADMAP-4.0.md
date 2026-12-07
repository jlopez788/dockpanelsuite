# DockPanelSuite v4.0 Roadmap

## Vision

**v4.0** is the next major architectural release of DockPanelSuite. Building on the stabilized **v3.2** baseline (see [ROADMAP-3.2.md](./ROADMAP-3.2.md)), v4.0 decouples layout logic from Win32 window handles, modernizes High-DPI and floating window management, introduces DI-first serialization, and brings the public API up to modern .NET standards.

---

## Pillar 1 — Decoupled Core Layout Engine (`DockPanelSuite.Core`)

- Separate pure docking geometry, nested pane trees, split proportions, and state transitions into a headless `DockPanelSuite.Core` assembly.
- Keep WinForms controls, themes, and `user32.dll` P/Invoke hooks isolated in `DockPanelSuite.WinForms`.
- Build a fast, deterministic, headless unit test suite for layout operations and invariants without requiring WinForms handles.
- Define clean `IDockRenderer` and `IWindowHost` abstractions to enable alternative UI backends (such as cross-platform WinForms / Skia / Avalonia experiments).

---

## Pillar 2 — Unified `PerMonitorV2` High-DPI & `FloatWindow` Engine

- **Dynamic DPI Scaling (#693):** Replace startup-cached pixel constants with dynamic `DeviceDpi` / `DpiChanged` recalculation across tab strips, captions, auto-hide strips, and splitters, using vector/SVG glyph rendering so close/auto-hide buttons scale crisply at 150%–200%+ DPI.
- **Modernized `FloatWindow` Hosting (#713, #717):** Refactor `FloatWindow` lifecycle, owner management, and mixed-DPI multi-monitor bounds calculation.
- **Live Drag & Multi-Tab Tear-Off (#682):** Support live content dragging and tearing off multi-tab `DockPane` groups cleanly.

---

## Pillar 3 — DI-First Versioned Workspace & Layout Serialization

- **Dependency Injection:** Resolve `DockContent` instances from `Microsoft.Extensions.DependencyInjection` (`IServiceProvider`) via stable string keys rather than manual `DeserializeDockContent` switch callbacks.
- **Versioned JSON + Hardened XML:** Introduce versioned `System.Text.Json` layout snapshots alongside hardened XML serialization (`DtdProcessing.Prohibit`, `XmlResolver = null`) with migration hooks and fallback placeholder panes for missing content types.
- **Named Workspaces / Perspectives:** Support switching between saved layouts (e.g., *Coding*, *Debugging*, *Design*) without tearing down and recreating active controls.

---

## Pillar 4 — Modern .NET API Surface, Accessibility & Tooling

- **Modern C# & .NET Hygiene:** Enable `#nullable enable`, replace legacy non-generic collections, expose strongly typed layout lifecycle events, and retire obsolete .NET 2.0/4.0 compatibility `PatchController` toggles.
- **Accessibility & Keyboard Routing (#690):** Implement `AccessibleObject` / Windows UI Automation (`UIA`) tree support and fix deep keyboard focus routing (e.g., `ObjectListView` headers and items).
- **Opt-In Tab/Toolbar Enhancements (#705, #711):** Evaluate opt-in multi-line tab text wrapping and top-level "Close All" buttons on the modernized strip architecture.
- **Developer Tooling & Diagnostics:**
  - `DockPanelSuite.Templates` (`dotnet new dockpanel-app`) and focused minimal samples (DI + JSON layout, custom themes, multi-monitor floating).
  - Optional `DockPanelSuite.Diagnostics` runtime layout inspector showing live `DockWindows`, `NestedPanes`, `FloatWindows`, bounds, and `DeviceDpi`.
  - Supply-chain & quality automation: NuGet Trusted Publishing (OIDC), SourceLink, zero-alloc paint loop caches, `BenchmarkDotNet` layout benchmarks, GDI/USER handle-leak assertions, and Visual Studio out-of-process WinForms Designer validation.
