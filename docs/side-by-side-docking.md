# Side-by-Side & Nested Docking Recipes

> Addresses issue `#697`

DockPanel Suite lets you dock multiple `DockContent` windows either as **tabs in the same `DockPane`** or **side-by-side / stacked** using `Show(DockPane previousPane, DockAlignment alignment, double proportion)`.

## 1. Side-by-Side Tool Windows (Split Vertically or Horizontally)

To place a second tool window below or beside an existing one inside the same `DockWindow`, pass the first content's `Pane`, a `DockAlignment`, and a split proportion (`0.0`–`1.0`):

```csharp
using WeifenLuo.WinFormsUI.Docking;

// Dock Explorer on the left edge
var explorer = new DockContent { Text = "Solution Explorer" };
explorer.Show(dockPanel, DockState.DockLeft);

// Dock Properties below Explorer inside the left DockWindow (50% height)
var properties = new DockContent { Text = "Properties" };
properties.Show(explorer.Pane, DockAlignment.Bottom, 0.5);
```

## 2. Side-by-Side Documents (Split Document Area)

The same `Show(previousPane, alignment, proportion)` overload splits the `Document` region horizontally (`DockAlignment.Right` / `Left`) or vertically (`DockAlignment.Bottom` / `Top`):

```csharp
var leftDoc = new DockContent { Text = "Left.cs" };
leftDoc.Show(dockPanel, DockState.Document);

// Open Right.cs in a side-by-side document pane taking 50% of the width
var rightDoc = new DockContent { Text = "Right.cs" };
rightDoc.Show(leftDoc.Pane, DockAlignment.Right, 0.5);
```

## 3. Adding a Tab Next to an Existing Content

To add a new `DockContent` as a tab inside an existing `DockPane` (instead of splitting), use `Show(DockPane pane, IDockContent beforeContent)`:

```csharp
// Append as the last tab in leftDoc's pane
var secondTab = new DockContent { Text = "Second.cs" };
secondTab.Show(leftDoc.Pane, null);

// Insert directly before leftDoc
var firstTab = new DockContent { Text = "First.cs" };
firstTab.Show(leftDoc.Pane, leftDoc);
```

## 4. Side-by-Side Panes Inside a `FloatWindow`

Because `FloatWindow` implements `INestedPanesContainer`, you can split panes inside a floating window the exact same way:

```csharp
using System.Drawing;

var floatLeft = new DockContent { Text = "Watch 1" };
floatLeft.Show(dockPanel, new Rectangle(100, 100, 600, 350));

var floatRight = new DockContent { Text = "Watch 2" };
floatRight.Show(floatLeft.Pane, DockAlignment.Right, 0.5);
```

## Notes

* Always show the anchor content first so `anchor.Pane` is non-null before calling `second.Show(anchor.Pane, ...)`.
* `proportion` specifies the fraction of the parent region allocated to the **new** pane (`0.5` = 50/50 split, `0.3` = 30% for the new pane).
* Compatible with both `.NET Framework 4.8` (`net48`) and `.NET 10` (`net10.0-windows`).
