using System;
using System.Windows.Forms;

namespace WeifenLuo.WinFormsUI.Docking
{
    partial class DockPanel
    {
        private HostTopMostWatcher m_topMostWatcher;

        internal bool IsHostEnabledForTopMost
        {
            get { return m_topMostWatcher == null || !m_topMostWatcher.IsHostModalBlocked; }
        }

        internal void SyncFloatWindowsTopMost(bool allowTopMost)
        {
            Form hostForm = FindForm();
            bool targetTopMost = allowTopMost && IsFormTopMost(hostForm);
            ApplyFloatWindowsTopMost(targetTopMost);
        }

        internal void ApplyFloatWindowsTopMost(bool targetTopMost)
        {
            if (IsDisposed || FloatWindows == null)
                return;

            for (int i = 0; i < FloatWindows.Count; i++)
            {
                FloatWindow fw = FloatWindows[i];
                if (fw != null && !fw.IsDisposed)
                {
                    fw.SyncTopMostWithOwner(targetTopMost);
                }
            }
        }

        internal static bool IsFormTopMost(Form form)
        {
            if (form == null || form.IsDisposed)
                return false;

            if (!Win32Helper.IsRunningOnMono && form.IsHandleCreated)
            {
                int exStyle = NativeMethods.GetWindowLong(form.Handle, (int)Win32.GetWindowLongIndex.GWL_EXSTYLE);
                return (exStyle & (int)Win32.WindowExStyles.WS_EX_TOPMOST) != 0;
            }

            return form.TopMost;
        }

        private sealed class HostTopMostWatcher : NativeWindow, IDisposable
        {
            private readonly DockPanel _dockPanel;
            private Form _hostForm;
            private bool _lastTopMost;
            private bool _isHostModalBlocked;
            private bool _disposed;

            public HostTopMostWatcher(DockPanel dockPanel)
            {
                _dockPanel = dockPanel;
            }

            public bool IsHostModalBlocked
            {
                get { return _isHostModalBlocked; }
            }

            public void AttachHostForm(Form hostForm)
            {
                if (_disposed)
                    return;

                if (_hostForm == hostForm)
                {
                    SyncNow();
                    return;
                }

                DetachHostForm();
                _hostForm = hostForm;
                if (_hostForm == null || _hostForm.IsDisposed)
                    return;

                _lastTopMost = _hostForm.TopMost;
                _isHostModalBlocked = false;
                _hostForm.HandleCreated += HostForm_HandleCreated;
                _hostForm.HandleDestroyed += HostForm_HandleDestroyed;

                if (_hostForm.IsHandleCreated)
                    AssignHandle(_hostForm.Handle);

                SyncNow();
            }

            public void Dispose()
            {
                if (_disposed)
                    return;

                _disposed = true;
                DetachHostForm();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);

                if (_disposed || _hostForm == null || _hostForm.IsDisposed)
                    return;

                if (m.Msg == (int)Win32.Msgs.WM_ENABLE)
                {
                    bool enabled = (m.WParam != IntPtr.Zero);
                    _isHostModalBlocked = !enabled;
                    bool targetTopMost = enabled && _hostForm.TopMost;
                    if (enabled)
                        _lastTopMost = _hostForm.TopMost;
                    _dockPanel.ApplyFloatWindowsTopMost(targetTopMost);
                }
                else if (m.Msg == (int)Win32.Msgs.WM_WINDOWPOSCHANGING ||
                         m.Msg == (int)Win32.Msgs.WM_WINDOWPOSCHANGED ||
                         m.Msg == (int)Win32.Msgs.WM_STYLECHANGED)
                {
                    bool currentTopMost = IsFormTopMost(_hostForm);
                    if (currentTopMost != _lastTopMost)
                    {
                        _lastTopMost = currentTopMost;
                        _dockPanel.ApplyFloatWindowsTopMost(!_isHostModalBlocked && currentTopMost);
                    }
                }
            }

            private void SyncNow()
            {
                if (_hostForm == null || _hostForm.IsDisposed)
                    return;

                _lastTopMost = IsFormTopMost(_hostForm);
                _dockPanel.ApplyFloatWindowsTopMost(!_isHostModalBlocked && _lastTopMost);
            }

            private void DetachHostForm()
            {
                if (Handle != IntPtr.Zero)
                    ReleaseHandle();

                if (_hostForm != null)
                {
                    _hostForm.HandleCreated -= HostForm_HandleCreated;
                    _hostForm.HandleDestroyed -= HostForm_HandleDestroyed;
                    _hostForm = null;
                }

                _isHostModalBlocked = false;
            }

            private void HostForm_HandleCreated(object sender, EventArgs e)
            {
                if (!_disposed && _hostForm != null && _hostForm.IsHandleCreated)
                {
                    if (Handle != IntPtr.Zero)
                        ReleaseHandle();
                    AssignHandle(_hostForm.Handle);
                    SyncNow();
                }
            }

            private void HostForm_HandleDestroyed(object sender, EventArgs e)
            {
                if (Handle != IntPtr.Zero)
                    ReleaseHandle();
            }
        }
    }
}
