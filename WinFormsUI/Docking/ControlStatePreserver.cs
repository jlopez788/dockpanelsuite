using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WeifenLuo.WinFormsUI.Docking
{
    internal static class ControlStatePreserver
    {
        private interface IControlStateSnapshot
        {
            void Restore();
        }

        private sealed class EmptyScope : IDisposable
        {
            public static readonly EmptyScope Instance = new EmptyScope();

            public void Dispose()
            {
            }
        }

        private sealed class StateScope : IDisposable
        {
            private readonly List<IControlStateSnapshot> _snapshots;
            private bool _disposed;

            public StateScope(List<IControlStateSnapshot> snapshots)
            {
                _snapshots = snapshots;
            }

            public void Dispose()
            {
                if (_disposed)
                    return;

                _disposed = true;
                for (int i = 0; i < _snapshots.Count; i++)
                {
                    _snapshots[i].Restore();
                }
            }
        }

        private sealed class RichTextBoxStateSnapshot : IControlStateSnapshot
        {
            private readonly RichTextBox _control;
            private readonly string _rtf;
            private readonly int _selectionStart;
            private readonly int _selectionLength;
            private readonly Color _foreColor;
            private readonly Color _backColor;
            private readonly bool _readOnly;
            private readonly float _zoomFactor;

            public RichTextBoxStateSnapshot(RichTextBox control)
            {
                _control = control;
                _rtf = control.Rtf;
                _selectionStart = control.SelectionStart;
                _selectionLength = control.SelectionLength;
                _foreColor = control.ForeColor;
                _backColor = control.BackColor;
                _readOnly = control.ReadOnly;
                _zoomFactor = control.ZoomFactor;
            }

            public void Restore()
            {
                if (_control.IsDisposed)
                    return;

                bool wasReadOnly = _control.ReadOnly;
                try
                {
                    if (wasReadOnly)
                        _control.ReadOnly = false;

                    if (_control.ForeColor != _foreColor)
                        _control.ForeColor = _foreColor;

                    if (_control.BackColor != _backColor)
                        _control.BackColor = _backColor;

                    if (!string.IsNullOrEmpty(_rtf) && !string.Equals(_control.Rtf, _rtf, StringComparison.Ordinal))
                        _control.Rtf = _rtf;

                    if (_zoomFactor > 0f && Math.Abs(_control.ZoomFactor - _zoomFactor) > 0.001f)
                        _control.ZoomFactor = _zoomFactor;

                    int textLength = _control.TextLength;
                    int start = Math.Max(0, Math.Min(_selectionStart, textLength));
                    int length = Math.Max(0, Math.Min(_selectionLength, textLength - start));
                    _control.Select(start, length);
                }
                finally
                {
                    if (!_control.IsDisposed)
                        _control.ReadOnly = _readOnly;
                }
            }
        }

        public static IDisposable Capture(Control root)
        {
            if (root == null || root.IsDisposed)
                return EmptyScope.Instance;

            List<IControlStateSnapshot> snapshots = null;
            CollectSnapshots(root, ref snapshots);
            if (snapshots == null || snapshots.Count == 0)
                return EmptyScope.Instance;

            return new StateScope(snapshots);
        }

        private static void CollectSnapshots(Control control, ref List<IControlStateSnapshot> snapshots)
        {
            if (control == null || control.IsDisposed)
                return;

            RichTextBox rtb = control as RichTextBox;
            if (rtb != null && rtb.IsHandleCreated)
            {
                if (snapshots == null)
                    snapshots = new List<IControlStateSnapshot>();
                snapshots.Add(new RichTextBoxStateSnapshot(rtb));
            }

            if (!control.HasChildren)
                return;

            foreach (Control child in control.Controls)
            {
                CollectSnapshots(child, ref snapshots);
            }
        }
    }
}
