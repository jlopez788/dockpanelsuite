using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace WeifenLuo.WinFormsUI.Docking
{
    partial class DockPanel
    {
        private MdiWindowListManager m_mdiWindowListManager;

        internal void RefreshMdiWindowList()
        {
            if (m_mdiWindowListManager != null)
                m_mdiWindowListManager.RefreshMenuItems();
        }

        private sealed class MdiWindowListManager : IDisposable
        {
            private readonly DockPanel _dockPanel;
            private readonly List<ToolStripItem> _managedItems = new List<ToolStripItem>();
            private readonly List<IDockContent> _trackedContents = new List<IDockContent>();
            private Form _hostForm;
            private ToolStripMenuItem _windowListItem;
            private bool _disposed;

            public MdiWindowListManager(DockPanel dockPanel)
            {
                _dockPanel = dockPanel;
                _dockPanel.ContentAdded += DockPanel_ContentAdded;
                _dockPanel.ContentRemoved += DockPanel_ContentRemoved;
                _dockPanel.ActiveDocumentChanged += DockPanel_ActiveDocumentChanged;
                _dockPanel.ActiveContentChanged += DockPanel_ActiveDocumentChanged;
            }

            public void AttachHostForm(Form hostForm)
            {
                if (_disposed)
                    return;

                if (_hostForm == hostForm)
                {
                    SyncWindowListItem();
                    return;
                }

                DetachHostForm();
                _hostForm = hostForm;
                if (_hostForm != null)
                {
                    _hostForm.ControlAdded += HostForm_ControlsChanged;
                    _hostForm.ControlRemoved += HostForm_ControlsChanged;
                    _hostForm.MdiChildActivate += HostForm_MdiChildActivate;
                }

                SyncWindowListItem();
            }

            public void RefreshMenuItems()
            {
                if (_disposed || _dockPanel.IsDisposed)
                    return;

                SyncWindowListItem();
                if (_windowListItem == null || _windowListItem.IsDisposed)
                    return;

                ClearManagedItems();
                RemoveNativeMdiListDuplicates(_windowListItem);

                List<IDockContent> openDocuments = CollectOpenDocuments();
                if (openDocuments.Count == 0)
                    return;

                if (_windowListItem.DropDownItems.Count > 0 &&
                    !(_windowListItem.DropDownItems[_windowListItem.DropDownItems.Count - 1] is ToolStripSeparator))
                {
                    ToolStripSeparator separator = new ToolStripSeparator();
                    _managedItems.Add(separator);
                    _windowListItem.DropDownItems.Add(separator);
                }

                IDockContent activeDoc = _dockPanel.ActiveDocument;
                if (activeDoc == null && _hostForm != null && !_hostForm.IsDisposed)
                    activeDoc = _hostForm.ActiveMdiChild as IDockContent;
                foreach (IDockContent doc in openDocuments)
                {
                    string label = string.IsNullOrEmpty(doc.DockHandler.TabText)
                        ? doc.DockHandler.Form.Text
                        : doc.DockHandler.TabText;

                    ToolStripMenuItem item = new ToolStripMenuItem(label);
                    item.Tag = doc;
                    item.Checked = (doc == activeDoc);
                    item.Click += DocumentMenuItem_Click;
                    _managedItems.Add(item);
                    _windowListItem.DropDownItems.Add(item);
                }
            }

            public void Dispose()
            {
                if (_disposed)
                    return;

                _disposed = true;
                _dockPanel.ContentAdded -= DockPanel_ContentAdded;
                _dockPanel.ContentRemoved -= DockPanel_ContentRemoved;
                _dockPanel.ActiveDocumentChanged -= DockPanel_ActiveDocumentChanged;
                _dockPanel.ActiveContentChanged -= DockPanel_ActiveDocumentChanged;

                for (int i = _trackedContents.Count - 1; i >= 0; i--)
                    UntrackContent(_trackedContents[i]);

                DetachWindowListItem();
                DetachHostForm();
            }

            private List<IDockContent> CollectOpenDocuments()
            {
                List<IDockContent> result = new List<IDockContent>();
                foreach (IDockContent doc in _dockPanel.Documents)
                {
                    if (doc == null || doc.DockHandler == null)
                        continue;

                    Form form = doc.DockHandler.Form;
                    if (form == null || form.IsDisposed || doc.DockHandler.IsHidden)
                        continue;

                    TrackContent(doc);
                    result.Add(doc);
                }

                Form host = _hostForm ?? _dockPanel.FindForm();
                if (_dockPanel.DocumentStyle == DocumentStyle.SystemMdi &&
                    host != null && !host.IsDisposed && host.IsMdiContainer)
                {
                    foreach (Form child in host.MdiChildren)
                    {
                        IDockContent doc = child as IDockContent;
                        if (doc == null || child.IsDisposed || !child.Visible || result.Contains(doc))
                            continue;

                        TrackContent(doc);
                        result.Add(doc);
                    }
                }

                return result;
            }

            private void SyncWindowListItem()
            {
                ToolStripMenuItem target = ResolveWindowListItem();
                if (_windowListItem == target)
                    return;

                DetachWindowListItem();
                _windowListItem = target;
                if (_windowListItem != null)
                {
                    _windowListItem.DropDownOpening += WindowListItem_DropDownOpening;
                }
            }

            private ToolStripMenuItem ResolveWindowListItem()
            {
                Form host = _hostForm ?? _dockPanel.FindForm();
                if (host == null || host.IsDisposed)
                    return null;

                if (host.MainMenuStrip != null && host.MainMenuStrip.MdiWindowListItem != null)
                    return host.MainMenuStrip.MdiWindowListItem;

                foreach (Control control in host.Controls)
                {
                    MenuStrip menuStrip = control as MenuStrip;
                    if (menuStrip != null && menuStrip.MdiWindowListItem != null)
                        return menuStrip.MdiWindowListItem;
                }

                return null;
            }

            private void DetachHostForm()
            {
                if (_hostForm != null)
                {
                    _hostForm.ControlAdded -= HostForm_ControlsChanged;
                    _hostForm.ControlRemoved -= HostForm_ControlsChanged;
                    _hostForm.MdiChildActivate -= HostForm_MdiChildActivate;
                    _hostForm = null;
                }
            }

            private void DetachWindowListItem()
            {
                if (_windowListItem != null)
                {
                    ClearManagedItems();
                    _windowListItem.DropDownOpening -= WindowListItem_DropDownOpening;
                    _windowListItem = null;
                }
            }

            private void ClearManagedItems()
            {
                if (_windowListItem != null && !_windowListItem.IsDisposed)
                {
                    for (int i = 0; i < _managedItems.Count; i++)
                    {
                        ToolStripItem item = _managedItems[i];
                        item.Click -= DocumentMenuItem_Click;
                        _windowListItem.DropDownItems.Remove(item);
                        item.Dispose();
                    }
                }

                _managedItems.Clear();
            }

            private static void RemoveNativeMdiListDuplicates(ToolStripMenuItem windowListItem)
            {
                for (int i = windowListItem.DropDownItems.Count - 1; i >= 0; i--)
                {
                    ToolStripMenuItem menuItem = windowListItem.DropDownItems[i] as ToolStripMenuItem;
                    if (menuItem != null && menuItem.IsMdiWindowListEntry)
                    {
                        windowListItem.DropDownItems.RemoveAt(i);
                    }
                }
            }

            private void TrackContent(IDockContent content)
            {
                if (content == null || _trackedContents.Contains(content))
                    return;

                _trackedContents.Add(content);
                if (content.DockHandler != null && content.DockHandler.Form != null)
                {
                    content.DockHandler.Form.TextChanged += TrackedContent_Changed;
                    content.DockHandler.Form.FormClosed += TrackedContent_FormClosed;
                    content.DockHandler.DockStateChanged += TrackedContent_Changed;
                }
            }

            private void UntrackContent(IDockContent content)
            {
                if (content == null)
                    return;

                _trackedContents.Remove(content);
                if (content.DockHandler != null && content.DockHandler.Form != null)
                {
                    content.DockHandler.Form.TextChanged -= TrackedContent_Changed;
                    content.DockHandler.Form.FormClosed -= TrackedContent_FormClosed;
                    content.DockHandler.DockStateChanged -= TrackedContent_Changed;
                }
            }

            private void HostForm_MdiChildActivate(object sender, EventArgs e)
            {
                RefreshMenuItems();
                if (_dockPanel.IsHandleCreated && !_dockPanel.IsDisposed)
                {
                    _dockPanel.BeginInvoke(new MethodInvoker(RefreshMenuItems));
                }
            }

            private void TrackedContent_FormClosed(object sender, FormClosedEventArgs e)
            {
                IDockContent content = sender as IDockContent;
                if (content != null)
                    UntrackContent(content);
                if (_dockPanel.IsHandleCreated && !_dockPanel.IsDisposed)
                {
                    _dockPanel.BeginInvoke(new MethodInvoker(RefreshMenuItems));
                }
                else
                {
                    RefreshMenuItems();
                }
            }

            private void HostForm_ControlsChanged(object sender, ControlEventArgs e)
            {
                SyncWindowListItem();
                RefreshMenuItems();
            }

            private void WindowListItem_DropDownOpening(object sender, EventArgs e)
            {
                RefreshMenuItems();
            }

            private void DockPanel_ContentAdded(object sender, DockContentEventArgs e)
            {
                TrackContent(e.Content);
                RefreshMenuItems();
            }

            private void DockPanel_ContentRemoved(object sender, DockContentEventArgs e)
            {
                UntrackContent(e.Content);
                RefreshMenuItems();
            }

            private void DockPanel_ActiveDocumentChanged(object sender, EventArgs e)
            {
                RefreshMenuItems();
            }

            private void TrackedContent_Changed(object sender, EventArgs e)
            {
                RefreshMenuItems();
            }

            private void DocumentMenuItem_Click(object sender, EventArgs e)
            {
                ToolStripMenuItem item = sender as ToolStripMenuItem;
                if (item == null)
                    return;

                IDockContent content = item.Tag as IDockContent;
                if (content == null || content.DockHandler == null || content.DockHandler.Form.IsDisposed)
                    return;

                if (_dockPanel.DocumentStyle == DocumentStyle.SystemMdi && content.DockHandler.Form.MdiParent != null)
                    content.DockHandler.Form.Activate();
                else
                    content.DockHandler.Activate();
                RefreshMenuItems();
            }
        }
    }
}
