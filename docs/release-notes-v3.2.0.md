# DockPanel Suite v3.2.0 Release Notes

**Release Type:** Non-Breaking Stabilization & Modernization Release  
**Target Frameworks:** `.NET 10` (`net10.0-windows`) and `.NET Framework 4.8` (`net48`)  
**Compatibility:** 100% backward compatible with `v3.1.x` public APIs, theme signatures, and XML layout serialization formats.

---

## Highlights

### Modernization & Packaging
* **`.NET 10` & `.NET Framework 4.8` Multi-Targeting:** All core and theme packages now target `net48` and `net10.0-windows`.
* **Visual Studio 2022 Themes:** Ships `DockPanelSuite.ThemeVS2022` alongside `ThemeVS2005`, `ThemeVS2012`, `ThemeVS2013`, and `ThemeVS2015`.
* **Deterministic Builds & SourceLink Symbols:** All NuGet packages are built deterministically with portable PDBs, SourceLink metadata, and companion `.snupkg` symbol packages.

### Stability & Bug Fixes
* **`#584` Rapid Tab-Close Double-Click:** Prevented rapid double-clicks on a document tab's close (`X`) button from floating the next tab that slides under the cursor.
* **`#706` FloatWindow Collection Modification & Drag Guard:** Snapshotted `VisibleNestedPanes`, `NestedPanes`, and `pane.Contents` during activation/deactivation/double-click docking and guarded `DockDragHandler.TestDrop` against null drag state.
* **`#715` `DockContentCollection.IndexOf` Fix:** Removed redundant `Contains` check when `DockPane` is null.
* **`#668` `ActiveContent` Invariant & XML Reload Stability:** Hardened `DockPane.ValidateActiveContent()`, `DockContentHandler.SetDockState()`, and `DockPanel.Persistor.LoadFromXml()` (including `IsFloat` deserialization when `ShowHint == DockState.Float`) so closing, hiding, auto-hiding, floating, or reloading XML layouts never throws `InvalidOperationException`.
* **`#714` Window-List Crash & Focus Restoration:** Added safe icon-to-bitmap conversion (with bitmap disposal) in `DockPaneStripBase` across VS2005/VS2012/VS2013/VS2015/VS2022 strips, marked the active document checked in the window list, and improved focus transfer to the content's `ActiveControl`.
* **`#718` `MenuStrip.MdiWindowListItem` Sync:** Dynamically populates and synchronizes open documents, `TabText` renames, active document checkmarks, click-to-activate, and cleanup across `DockingMdi` and `SystemMdi` modes without duplicates.
* **`#681` Child Control State Preservation on Float:** Preserves `RichTextBox` RTF formatting, colors, selection, and read-only state across `DockWindow` ↔ `FloatWindow` reparenting handle recreations.
* **`#666` `TopMost` Z-Order Synchronization:** Synchronizes `FloatWindow.Owner` and `FloatWindow.TopMost` with the host `Form.TopMost` at creation and on dynamic toggles while yielding `TopMost` during modal `ShowDialog()` sessions so modal dialogs remain interactive in the foreground.
* **`#644` `FloatWindow` Caption Hit Test & `DoubleClickTitleBarToDock`:** Respects `DoubleClickTitleBarToDock = false` on `WM_NCLBUTTONDBLCLK` without falling through to `HitTestCaption`, and fixes `Win32Helper.HitTestCaption` to compute the caption rectangle in screen coordinates using vertical (`Y`) offset.
* **`#622` `VS2015BlueTheme` Unselected Tab Background:** Uses `ColorPalette.TabUnselected.Background` for unselected document tabs in VS2012/VS2013/VS2015/VS2022 strips, falling back to `MainWindowActive.Background` when unset.
* **`#612` Tab Reordering With Floated/Hidden Contents:** Maps visual tab indices against `DockPane.DisplayingContents` in `DockContentHandler.DockTo` and preserves `-1` (append-to-end) drops when `Pane.Contents != Pane.DisplayingContents`.
* **`#30` Hidden `DockPanel` Docking Indicators:** Suppresses docking indicators and skips screen-coordinate calculations when `DockPanel.Visible` is `false`.
* **`#126` Auto-Hide `DockContent` Disposal Refresh:** Refreshes the auto-hide strip and triggers `DockPanel.PerformLayout()` when an auto-hide `DockPane` is disposed.
* **`#665` Customizable Side vs. Top Tab Padding (VS 2015 Theme):** Added opt-in `Measures.DockPaddingEdges`, `Measures.DocumentTabGapTop/Left/Right`, and `Measures.ToolWindowTabStripPadding` properties with defaults matching `v3.1` pixel-for-pixel.
* **Developer Documentation & Cookbook (`#716`, `#697`, `#700`, `#701`, `#710`):** Added guides under `docs/` covering core architecture, side-by-side & nested docking, startup XML layout persistence, and client area & visibility checks, linked from `README.md`.

---

## Credits

Thank you to Weifen Luo, Lex Li, and all DockPanel Suite community contributors and issue reporters who helped shape `v3.2.0`.
