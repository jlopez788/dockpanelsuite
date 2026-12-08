# Startup XML Layout Persistence

> Addresses issue `#700`

DockPanel Suite persists docking layouts using `DockPanel.SaveAsXml(...)` and restores them using `DockPanel.LoadFromXml(..., DeserializeDockContent)`.

## 1. Identify Each `DockContent` with `GetPersistString()`

By default, `DockContent.GetPersistString()` returns `GetType().ToString()`. Override it when you need to distinguish multiple instances of the same form type (for example, documents with file paths):

```csharp
using WeifenLuo.WinFormsUI.Docking;

public sealed class EditorDocument : DockContent
{
    public string FilePath { get; set; }

    protected override string GetPersistString()
    {
        return typeof(EditorDocument).FullName + "|" + (FilePath ?? string.Empty);
    }
}
```

## 2. Load Saved Layout on Startup (with Default Fallback)

Call `LoadFromXml` **before** showing any default panes (an empty `DockPanel` is required). If no saved file exists — or if the XML is corrupt — fall back to a default layout:

```csharp
using System;
using System.IO;
using System.Windows.Forms;
using WeifenLuo.WinFormsUI.Docking;

public sealed class MainForm : Form
{
    private readonly DockPanel _dockPanel;
    private readonly string _layoutFilePath;
    private readonly DockContent _explorer = new DockContent { Text = "Explorer", HideOnClose = true };
    private readonly DockContent _output = new DockContent { Text = "Output", HideOnClose = true };

    public MainForm()
    {
        _layoutFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MyApp",
            "DockLayout.xml");

        _dockPanel = new DockPanel { Dock = DockStyle.Fill };
        Controls.Add(_dockPanel);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (File.Exists(_layoutFilePath))
        {
            try
            {
                _dockPanel.LoadFromXml(_layoutFilePath, DeserializeContent);
                return;
            }
            catch
            {
                // Fall through to default layout on corrupt/incompatible XML
                ResetDockPanel();
            }
        }

        ApplyDefaultLayout();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        string dir = Path.GetDirectoryName(_layoutFilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        _dockPanel.SaveAsXml(_layoutFilePath);
        base.OnFormClosing(e);
    }

    private IDockContent DeserializeContent(string persistString)
    {
        if (persistString == _explorer.GetType().ToString() + "|Explorer")
            return _explorer;

        if (persistString == _output.GetType().ToString() + "|Output")
            return _output;

        string[] parts = persistString.Split('|');
        if (parts.Length == 2 && parts[0] == typeof(EditorDocument).FullName && File.Exists(parts[1]))
            return new EditorDocument { FilePath = parts[1], Text = Path.GetFileName(parts[1]) };

        // Return null to skip unknown/deleted items cleanly
        return null;
    }

    private void ApplyDefaultLayout()
    {
        _explorer.Show(_dockPanel, DockState.DockLeft);
        _output.Show(_dockPanel, DockState.DockBottom);
    }

    private void ResetDockPanel()
    {
        for (int i = _dockPanel.Contents.Count - 1; i >= 0; i--)
        {
            _dockPanel.Contents[i].DockHandler.DockPanel = null;
        }
    }
}
```

## 3. Reloading Layouts at Runtime

If you switch between multiple saved layouts at runtime:

1. Detach reusable (`HideOnClose = true`) contents via `content.DockPanel = null;` and close disposable contents.
2. Close any remaining `FloatWindow` instances (snapshot `dockPanel.FloatWindows` to a list first).
3. Call `dockPanel.LoadFromXml(path, DeserializeContent)`.
