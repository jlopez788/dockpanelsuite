# Core Architecture Overview

> Addresses issue `#716`

DockPanel Suite models Visual Studio–style docking with five primary types that form a strict containment hierarchy:

```
MainForm
 └── DockPanel
      ├── DockWindow[DockLeft / DockRight / DockTop / DockBottom / Document]
      │    └── NestedPaneCollection -> DockPane(s)
      │         └── DockContent / IDockContent (tabs inside the pane)
      ├── AutoHideStripBase & AutoHideWindowControl
      └── FloatWindowCollection -> FloatWindow (owned top-level Form)
           └── NestedPaneCollection -> DockPane(s)
                └── DockContent / IDockContent
```

## Key Types & Responsibilities

| Type | Role |
| :--- | :--- |
| **`DockPanel`** | Root container placed inside the host `Form`. Owns the 5 `DockWindow` regions, `FloatWindows`, `Panes`, `Contents`, `Theme`, focus manager, drag handlers, and XML persistor (`SaveAsXml` / `LoadFromXml`). |
| **`DockWindow`** | One of the five fixed docking areas (`DockLeft`, `DockRight`, `DockTop`, `DockBottom`, `Document`). Implements `INestedPanesContainer` and arranges nested `DockPane` instances with splitters. |
| **`FloatWindow`** | Top-level `Form` owned by the host `Form` (`Owner = DockPanel.FindForm()`). Implements `INestedPanesContainer` so multiple `DockPane`s can be docked side-by-side inside a single floating window. |
| **`DockPane`** | A tabbed host containing one or more `IDockContent` items (`Contents` / `DisplayingContents`), a caption bar (`DockPaneCaptionBase`), and a tab strip (`DockPaneStripBase`). Exactly one visible item is `ActiveContent`. |
| **`DockContent` / `IDockContent`** | User-defined `Form` (typically inheriting `DockContent`) representing a document or tool window. Delegates all docking state, lifecycle, and persistence to its `DockContentHandler` (`DockHandler`). |

## Lifecycle Flow

1. **Initialization:** Place a `DockPanel` on your main `Form` (`Dock = DockStyle.Fill`), assign a `Theme` (for example `new VS2015BlueTheme()`), and choose a `DocumentStyle` (`DockingMdi`, `DockingWindow`, `DockingSdi`, or `SystemMdi`).
2. **Showing Content:** Calling `content.Show(dockPanel, DockState.DockLeft)` registers `content` in `DockPanel.Contents`, attaches it to an existing or newly created `DockPane`, and places that pane in the matching `DockWindow` (or `FloatWindow` for `DockState.Float`).
3. **Transitions:** Changing `content.DockState`, dragging tabs, auto-hiding, or calling `LoadFromXml` moves `DockPane` / `DockContent` between `DockWindow`, `AutoHideWindow`, and `FloatWindow` while `DockPane.ValidateActiveContent()` keeps `ActiveContent` pointing to a visible tab (or `null`).
4. **Focus Tracking:** `DockPanel.ContentFocusManager` tracks active windows via Win32 focus hooks and keeps `ActiveContent`, `ActivePane`, `ActiveDocument`, and `ActiveDocumentPane` synchronized.
5. **Cleanup:** Closing a `DockContent` either hides it (`HideOnClose = true`, keeping it in `DockPanel.Contents` for reuse) or disposes and removes it from its `DockPane` and `DockPanel`. Empty `DockPane`s and `FloatWindow`s dispose automatically.

## Minimal Setup Example (`net48` & `net10.0-windows`)

```csharp
using System.Windows.Forms;
using WeifenLuo.WinFormsUI.Docking;
using WeifenLuo.WinFormsUI.ThemeVS2015;

public sealed class MainForm : Form
{
    private readonly DockPanel _dockPanel;

    public MainForm()
    {
        IsMdiContainer = true;

        _dockPanel = new DockPanel
        {
            Dock = DockStyle.Fill,
            Theme = new VS2015BlueTheme(),
            DocumentStyle = DocumentStyle.DockingMdi
        };

        Controls.Add(_dockPanel);

        var explorer = new DockContent { Text = "Explorer" };
        var editor = new DockContent { Text = "Program.cs" };

        explorer.Show(_dockPanel, DockState.DockLeft);
        editor.Show(_dockPanel, DockState.Document);
    }
}
```
