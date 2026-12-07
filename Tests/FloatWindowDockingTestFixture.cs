using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class FloatWindowDockingTestFixture
    {
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static IntPtr MakeLParam(int x, int y)
        {
            return (IntPtr)((y << 16) | (x & 0xFFFF));
        }

        private static (Form form, DockPanel panel) CreateHost()
        {
            var form = new Form
            {
                Size = new Size(800, 600),
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
            };
            var panel = new DockPanel
            {
                Dock = DockStyle.Fill,
                Theme = new VS2015LightTheme(),
            };
            form.Controls.Add(panel);
            form.Show();
            Application.DoEvents();
            return (form, panel);
        }

        private sealed class MutatingDockContent : DockContent
        {
            private readonly Action<DockContent> _onActivated;
            private readonly Action<DockContent> _onDeactivate;

            public MutatingDockContent(Action<DockContent> onActivated = null, Action<DockContent> onDeactivate = null)
            {
                _onActivated = onActivated;
                _onDeactivate = onDeactivate;
            }

            protected override void OnActivated(EventArgs e)
            {
                base.OnActivated(e);
                _onActivated?.Invoke(this);
            }

            protected override void OnDeactivate(EventArgs e)
            {
                base.OnDeactivate(e);
                _onDeactivate?.Invoke(this);
            }
        }

        [Test]
        public void DoubleClickTitleBar_RestoresMultipleFloatingPanes_WithoutCollectionModified()
        {
            var (form, panel) = CreateHost();
            try
            {
                var content1 = new DockContent { Text = "Tool 1" };
                var content2 = new DockContent { Text = "Tool 2" };

                content1.Show(panel, DockState.DockLeft);
                content2.Show(panel, DockState.DockRight);

                content1.DockState = DockState.Float;
                var floatWindow = content1.Pane.FloatWindow;
                Assert.That(floatWindow, Is.Not.Null);

                // Dock content2 as a second nested pane inside the same FloatWindow
                content2.Show(content1.Pane, DockAlignment.Bottom, 0.5);
                Application.DoEvents();

                Assert.That(floatWindow.NestedPanes.Count, Is.EqualTo(2));

                // Double-click the FloatWindow caption to restore all panes to the DockPanel
                var captionScreenPoint = new Point(
                    floatWindow.Left + floatWindow.Width / 2,
                    floatWindow.Top + SystemInformation.ToolWindowCaptionHeight / 2 + 2);

                Assert.DoesNotThrow(() =>
                {
                    SendMessage(floatWindow.Handle, WM_NCLBUTTONDBLCLK, IntPtr.Zero, MakeLParam(captionScreenPoint.X, captionScreenPoint.Y));
                    Application.DoEvents();
                });

                Assert.That(content1.DockState, Is.EqualTo(DockState.DockLeft));
                Assert.That(content2.DockState, Is.EqualTo(DockState.DockRight));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }

        [Test]
        public void FloatWindow_OnActivated_WhenContentDocksDuringCallback_DoesNotThrow()
        {
            var (form, panel) = CreateHost();
            try
            {
                bool armed = false;
                bool mutated = false;
                var content1 = new MutatingDockContent(onActivated: c =>
                {
                    if (armed && !mutated && c.DockState == DockState.Float)
                    {
                        mutated = true;
                        c.DockState = DockState.DockLeft;
                    }
                }) { Text = "Mutating 1" };
                var content2 = new DockContent { Text = "Sibling 2" };

                content1.Show(panel, DockState.Float);
                var floatWindow = content1.Pane.FloatWindow;
                content2.Show(content1.Pane, DockAlignment.Bottom, 0.5);
                Application.DoEvents();

                var onActivated = typeof(FloatWindow).GetMethod(
                    "OnActivated",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(onActivated, Is.Not.Null);

                armed = true;
                Assert.DoesNotThrow(() => onActivated.Invoke(floatWindow, new object[] { EventArgs.Empty }));
                Assert.That(mutated, Is.True);
                Assert.That(content1.DockState, Is.EqualTo(DockState.DockLeft));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }

        [Test]
        public void FloatWindow_OnDeactivate_WhenContentDocksDuringCallback_DoesNotThrow()
        {
            var (form, panel) = CreateHost();
            try
            {
                bool armed = false;
                bool mutated = false;
                var content1 = new MutatingDockContent(onDeactivate: c =>
                {
                    if (armed && !mutated && c.DockState == DockState.Float)
                    {
                        mutated = true;
                        c.DockState = DockState.DockRight;
                    }
                }) { Text = "Mutating 1" };
                var content2 = new DockContent { Text = "Sibling 2" };

                content1.Show(panel, DockState.Float);
                var floatWindow = content1.Pane.FloatWindow;
                content2.Show(content1.Pane, DockAlignment.Bottom, 0.5);
                Application.DoEvents();

                var onDeactivate = typeof(FloatWindow).GetMethod(
                    "OnDeactivate",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(onDeactivate, Is.Not.Null);

                armed = true;
                Assert.DoesNotThrow(() => onDeactivate.Invoke(floatWindow, new object[] { EventArgs.Empty }));
                Assert.That(mutated, Is.True);
                Assert.That(content1.DockState, Is.EqualTo(DockState.DockRight));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }

        [Test]
        public void DockDragHandler_TestDrop_WhenNotDragging_DoesNotThrowNullReference()
        {
            var (form, panel) = CreateHost();
            try
            {
                var getDragHandler = typeof(DockPanel).GetMethod(
                    "GetDockDragHandler",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(getDragHandler, Is.Not.Null);

                var dragHandler = getDragHandler.Invoke(panel, null);
                Assert.That(dragHandler, Is.Not.Null);

                var testDrop = dragHandler.GetType().GetMethod(
                    "TestDrop",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(testDrop, Is.Not.Null);

                Assert.DoesNotThrow(() => testDrop.Invoke(dragHandler, null));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }
    }
}
