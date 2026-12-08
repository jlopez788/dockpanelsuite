using System;
using System.Drawing;
using System.Windows.Forms;

namespace WeifenLuo.WinFormsUI.Docking
{
    public static class Win32Helper
    {
        private static readonly bool _isRunningOnMono = Type.GetType("Mono.Runtime") != null;

        public static bool IsRunningOnMono { get { return _isRunningOnMono; } }

        internal static Control ControlAtPoint(Point pt)
        {
            return Control.FromChildHandle(NativeMethods.WindowFromPoint(pt));
        }

        internal static uint MakeLong(int low, int high)
        {
            return (uint)((high << 16) + low);
        }

        internal static uint HitTestCaption(Control control)
        {
            return HitTestCaption(control, Control.MousePosition);
        }

        internal static uint HitTestCaption(Control control, Point screenPoint)
        {
            var clientOrigin = control.PointToScreen(Point.Empty);
            var captionHeight = clientOrigin.Y - control.Top;
            if (captionHeight <= 0)
                return 0;

            var captionRectangle = new Rectangle(control.Left, control.Top, control.Width, captionHeight);
            return captionRectangle.Contains(screenPoint) ? (uint)2 : 0;
        }
    }
}
