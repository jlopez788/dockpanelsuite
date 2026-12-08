using System;
using System.Drawing;
using System.Linq;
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
    public class Tier1BugFixesTestFixture
    {
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static IntPtr MakeLParam(int x, int y)
        {
            return (IntPtr)((y << 16) | (x & 0xFFFF));
        }

        private static (Form form, DockPanel panel) CreateHost(ThemeBase theme = null)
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
                Theme = theme ?? new VS2015LightTheme(),
            };
            form.Controls.Add(panel);
            form.Show();
            Application.DoEvents();
            return (form, panel);
        }

        [Test]
        public void Issue644_HitTestCaption_MatchesTitleBarInScreenCoordinates()
        {
            using (var form = new Form
            {
                Size = new Size(300, 200),
                FormBorderStyle = FormBorderStyle.Sizable,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(250, 180),
            })
            {
                form.Show();
                Application.DoEvents();

                var hitTestMethod = typeof(Win32Helper).GetMethod(
                    "HitTestCaption",
                    BindingFlags.Static | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Control), typeof(Point) },
                    null);
                Assert.That(hitTestMethod, Is.Not.Null);

                Point clientOrigin = form.PointToScreen(Point.Empty);
                int captionHeight = clientOrigin.Y - form.Top;
                Assert.That(captionHeight, Is.GreaterThan(0));

                var captionPoint = new Point(form.Left + form.Width / 2, form.Top + captionHeight / 2);
                var clientPoint = new Point(form.Left + form.Width / 2, clientOrigin.Y + 20);

                uint captionResult = (uint)hitTestMethod.Invoke(null, new object[] { form, captionPoint });
                uint clientResult = (uint)hitTestMethod.Invoke(null, new object[] { form, clientPoint });

                Assert.That(captionResult, Is.EqualTo(2u));
                Assert.That(clientResult, Is.EqualTo(0u));
            }
        }

        [Test]
        public void Issue644_DoubleClickTitleBar_WhenDisabled_DoesNotRedock()
        {
            var (form, panel) = CreateHost();
            try
            {
                var content = new DockContent { Text = "Tool" };
                content.Show(panel, DockState.DockLeft);
                content.DockState = DockState.Float;
                Application.DoEvents();

                FloatWindow floatWindow = content.Pane.FloatWindow;
                Assert.That(floatWindow, Is.Not.Null);
                floatWindow.DoubleClickTitleBarToDock = false;
                floatWindow.FormBorderStyle = FormBorderStyle.Sizable;
                floatWindow.Location = new Point(100, 100);
                Application.DoEvents();

                int captionX = floatWindow.Left + floatWindow.Width / 2;
                int captionY = floatWindow.Top + 10;
                SendMessage(floatWindow.Handle, WM_NCLBUTTONDBLCLK, (IntPtr)2, MakeLParam(captionX, captionY));
                Application.DoEvents();

                Assert.That(content.DockState, Is.EqualTo(DockState.Float));
            }
            finally
            {
                form.Dispose();
            }
        }

        [Test]
        public void Issue622_VS2015BlueTheme_UnselectedDocumentTab_UsesTabUnselectedBackground()
        {
            var theme = new VS2015BlueTheme();
            var (form, panel) = CreateHost(theme);
            try
            {
                var doc1 = new DockContent { Text = "Document 1" };
                var doc2 = new DockContent { Text = "Document 2" };
                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                doc1.Activate();
                Application.DoEvents();

                DockPane pane = doc1.Pane;
                DockPaneStripBase strip = pane.TabStripControl;
                strip.Refresh();
                Application.DoEvents();

                Color expected = theme.ColorPalette.TabUnselected.Background;
                Color mainWindowBg = theme.ColorPalette.MainWindowActive.Background;
                Assert.That(expected, Is.Not.EqualTo(mainWindowBg));

                using (var bmp = new Bitmap(strip.Width, strip.Height))
                {
                    strip.DrawToBitmap(bmp, new Rectangle(Point.Empty, strip.Size));

                    bool foundExpectedColor = false;
                    for (int x = 0; x < bmp.Width && !foundExpectedColor; x++)
                    {
                        for (int y = 0; y < bmp.Height; y++)
                        {
                            Color pixel = bmp.GetPixel(x, y);
                            if (pixel.R == expected.R && pixel.G == expected.G && pixel.B == expected.B)
                            {
                                foundExpectedColor = true;
                                break;
                            }
                        }
                    }

                    Assert.That(foundExpectedColor, Is.True,
                        $"Expected unselected document tab color {expected} to be painted on VS2015BlueTheme strip.");
                }
            }
            finally
            {
                form.Dispose();
            }
        }

        [Test]
        public void Issue612_DockTo_ReordersTabsCorrectly_WhenPaneHasFloatedContents()
        {
            var (form, panel) = CreateHost();
            try
            {
                var docs = Enumerable.Range(1, 5)
                    .Select(i => new DockContent { Text = "Doc " + i })
                    .ToArray();

                foreach (var doc in docs)
                    doc.Show(panel, DockState.Document);

                DockPane mainPane = docs[0].Pane;

                // Float first two documents so Pane.Contents (5) != Pane.DisplayingContents (3: Doc 3, Doc 4, Doc 5).
                docs[0].DockState = DockState.Float;
                docs[1].DockState = DockState.Float;
                Application.DoEvents();

                IDockContent[] SnapshotDisplaying(DockPane pane) =>
                    Enumerable.Range(0, pane.DisplayingContents.Count).Select(i => pane.DisplayingContents[i]).ToArray();

                Assert.That(mainPane.Contents.Count, Is.EqualTo(5));
                Assert.That(SnapshotDisplaying(mainPane), Is.EqualTo(new IDockContent[] { docs[2], docs[3], docs[4] }));

                // Move first visible tab (Doc 3) to last visual position (index 2).
                docs[2].DockHandler.DockTo(mainPane, DockStyle.Fill, 2);
                Assert.That(SnapshotDisplaying(mainPane), Is.EqualTo(new IDockContent[] { docs[3], docs[4], docs[2] }));

                // Move first visible tab (Doc 4) to end using -1.
                docs[3].DockHandler.DockTo(mainPane, DockStyle.Fill, -1);
                Assert.That(SnapshotDisplaying(mainPane), Is.EqualTo(new IDockContent[] { docs[4], docs[2], docs[3] }));

                // Dock floating Doc 1 back into the last position (-1).
                docs[0].DockHandler.DockTo(mainPane, DockStyle.Fill, -1);
                Assert.That(SnapshotDisplaying(mainPane), Is.EqualTo(new IDockContent[] { docs[4], docs[2], docs[3], docs[0] }));

                // Dock floating Doc 2 back at visual index 1 (before Doc 3).
                docs[1].DockHandler.DockTo(mainPane, DockStyle.Fill, 1);
                Assert.That(SnapshotDisplaying(mainPane), Is.EqualTo(new IDockContent[] { docs[4], docs[1], docs[2], docs[3], docs[0] }));
            }
            finally
            {
                form.Dispose();
            }
        }

        [Test]
        public void Issue30_DockIndicator_HidesAllIndicators_WhenDockPanelNotVisible()
        {
            var (form, panel) = CreateHost();
            try
            {
                var content = new DockContent { Text = "Tool" };
                content.Show(panel, DockState.Float);
                Application.DoEvents();

                panel.Visible = false;
                Application.DoEvents();

                var dragHandler = new DockPanel.DockDragHandler(panel);
                dragHandler.DragSource = content.Pane.FloatWindow;

                Type indicatorType = typeof(DockPanel.DockDragHandler.DockIndicator);
                using (var indicator = new DockPanel.DockDragHandler.DockIndicator(dragHandler))
                {
                    indicator.Show();
                    var refreshMethod = indicatorType.GetMethod("RefreshChanges", BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.That(refreshMethod, Is.Not.Null);
                    refreshMethod.Invoke(indicator, null);

                    foreach (string propName in new[] { "PanelLeft", "PanelRight", "PanelTop", "PanelBottom", "PanelFill", "PaneDiamond" })
                    {
                        var control = (Control)indicatorType.GetProperty(propName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(indicator);
                        Assert.That(control.Visible, Is.False, $"{propName} should not be visible when DockPanel is hidden.");
                    }
                }
            }
            finally
            {
                form.Dispose();
            }
        }

        [Test]
        public void Issue126_DisposeAutoHideContent_RefreshesAutoHideStripAndLayout()
        {
            var (form, panel) = CreateHost();
            try
            {
                var content = new DockContent { Text = "AutoHide Tool" };
                content.Show(panel, DockState.DockLeftAutoHide);
                Application.DoEvents();

                var stripProp = typeof(DockPanel).GetProperty("AutoHideStripControl", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(stripProp, Is.Not.Null);
                var autoHideStrip = (AutoHideStripBase)stripProp.GetValue(panel);
                var getNumberOfPanes = typeof(AutoHideStripBase).GetMethod("GetNumberOfPanes", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(getNumberOfPanes, Is.Not.Null);

                int autoHideLeftPadding = panel.DockPadding.Left;
                Assert.That((int)getNumberOfPanes.Invoke(autoHideStrip, new object[] { DockState.DockLeftAutoHide }), Is.EqualTo(1));
                Assert.That(autoHideLeftPadding, Is.GreaterThan(panel.Theme.Measures.DockPadding));

                content.Dispose();
                Application.DoEvents();

                Assert.That((int)getNumberOfPanes.Invoke(autoHideStrip, new object[] { DockState.DockLeftAutoHide }), Is.EqualTo(0));
                Assert.That(panel.DockPadding.Left, Is.EqualTo(panel.Theme.Measures.DockPadding));
            }
            finally
            {
                form.Dispose();
            }
        }
    }
}
