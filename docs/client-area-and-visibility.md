# Client Area & Visibility Checks

> Addresses issues `#701` and `#710`

## 1. Working Safely with the `DockPanel` Document / Client Area (`#701`)

Do **not** add regular WinForms controls directly to `DockPanel.Controls` or assume `DockPanel.ClientRectangle` is the open document area — `DockPanel` manages its own `DockWindow` children, `AutoHideStrip`, and `DockPadding`.

Instead, use `DockPanel.DocumentWindowBounds` (or `DockPanel.DockWindows[DockState.Document].Bounds`) to inspect the central document region:

```csharp
using System.Drawing;
using WeifenLuo.WinFormsUI.Docking;

// Rectangle of the central document area in DockPanel client coordinates
Rectangle documentArea = dockPanel.DocumentWindowBounds;

// To host custom UI inside the document region, wrap it in a DockContent:
var dashboard = new DockContent
{
    Text = "Dashboard",
    DockAreas = DockAreas.Document,
    CloseButtonVisible = false
};
dashboard.Controls.Add(new Panel { Dock = DockStyle.Fill });
dashboard.Show(dockPanel, DockState.Document);
```

If you need to adjust padding around the `DockPanel` edges or tabs in VS 2015 themes (`#665`), configure `theme.Measures`:

```csharp
using System.Windows.Forms;
using WeifenLuo.WinFormsUI.ThemeVS2015;

var theme = new VS2015LightTheme();
theme.Measures.DockPaddingEdges = new Padding(0, 4, 0, 0);
theme.Measures.DocumentTabGapTop = 3;
theme.Measures.ToolWindowTabStripPadding = new Padding(0, 2, 0, 2);
dockPanel.Theme = theme;
```

## 2. Reliably Checking Whether a `DockContent` Is Visible on Screen (`#710`)

Checking `content.Visible` alone is **not** sufficient in DockPanel Suite:

* An inactive tab in a multi-tab `DockPane` has `Visible == false` even though its tab is shown.
* An auto-hidden tool window (`DockLeftAutoHide`, etc.) has `IsHidden == false`, yet its content is collapsed unless `dockPanel.ActiveAutoHideContent == content`.
* A closed content with `HideOnClose = true` has `IsHidden == true` and `DockState == DockState.Hidden`.

Use a helper tailored to what "visible" means for your scenario:

```csharp
using WeifenLuo.WinFormsUI.Docking;

public static class DockContentVisibility
{
    /// <summary>
    /// True if the content is currently docked or floating (not closed/hidden),
    /// including inactive tabs and collapsed auto-hide strips.
    /// </summary>
    public static bool IsOpen(IDockContent content)
    {
        if (content == null || content.DockHandler == null || content.DockHandler.Form.IsDisposed)
            return false;

        DockState state = content.DockHandler.DockState;
        return !content.DockHandler.IsHidden &&
               state != DockState.Hidden &&
               state != DockState.Unknown;
    }

    /// <summary>
    /// True if the content's client area is actually painted and visible to the user right now.
    /// </summary>
    public static bool IsDisplayedOnScreen(IDockContent content)
    {
        if (!IsOpen(content))
            return false;

        DockContentHandler handler = content.DockHandler;
        DockPanel panel = handler.DockPanel;
        if (panel == null || !panel.Visible)
            return false;

        // Auto-hide content is only painted when actively slid out
        if (DockHelper.IsDockStateAutoHide(handler.DockState))
            return panel.ActiveAutoHideContent == content;

        // In a tabbed DockPane, only the pane's ActiveContent is painted
        DockPane pane = handler.Pane;
        if (pane == null || pane.IsDisposed || !pane.Visible)
            return false;

        if (pane.ActiveContent != content)
            return false;

        // If floating, verify the owning FloatWindow is visible
        if (pane.IsFloat)
            return pane.FloatWindow != null && !pane.FloatWindow.IsDisposed && pane.FloatWindow.Visible;

        return handler.Form.Visible;
    }
}
```
