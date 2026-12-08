using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;
using WeifenLuo.WinFormsUI.ThemeVS2015;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class TopMostZOrderTestFixture
    {
        private static Form CreateOffScreenHost(out DockPanel dockPanel, bool topMost = false)
        {
            var host = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                Size = new Size(800, 600),
                ShowInTaskbar = false,
                TopMost = topMost
            };

            dockPanel = new DockPanel
            {
                Dock = DockStyle.Fill,
                Theme = new VS2015LightTheme(),
                DocumentStyle = DocumentStyle.DockingWindow
            };

            host.Controls.Add(dockPanel);
            host.Show();
            Application.DoEvents();
            return host;
        }

        [Test]
        public void FloatWindowInheritsAndTracksHostTopMostChanges()
        {
            using (var host = CreateOffScreenHost(out var dockPanel, topMost: true))
            using (var content = new DockContent { Text = "FloatingTool" })
            {
                content.Show(dockPanel, new Rectangle(-31900, -31900, 220, 180));
                Application.DoEvents();

                var floatWindow = content.FloatPane.FloatWindow;
                Assert.That(floatWindow.Owner, Is.SameAs(host));
                Assert.That(floatWindow.TopMost, Is.True);

                // Toggle TopMost off
                host.TopMost = false;
                Application.DoEvents();
                Assert.That(floatWindow.TopMost, Is.False);

                // Toggle TopMost back on
                host.TopMost = true;
                Application.DoEvents();
                Assert.That(floatWindow.TopMost, Is.True);
            }
        }

        [Test]
        public void FloatWindowYieldsTopMostWhileModalDialogIsOpenAndRestoresOnClose()
        {
            using (var host = CreateOffScreenHost(out var dockPanel, topMost: true))
            using (var content = new DockContent { Text = "FloatingTool" })
            {
                content.Show(dockPanel, new Rectangle(-31900, -31900, 220, 180));
                Application.DoEvents();

                var floatWindow = content.FloatPane.FloatWindow;
                Assert.That(floatWindow.TopMost, Is.True);

                bool floatTopMostDuringModal = true;
                using (var dialog = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(-31800, -31800),
                    Size = new Size(200, 120),
                    ShowInTaskbar = false
                })
                {
                    dialog.Shown += (s, e) =>
                    {
                        floatTopMostDuringModal = floatWindow.TopMost;
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    };

                    dialog.ShowDialog(host);
                }

                Application.DoEvents();
                Assert.That(floatTopMostDuringModal, Is.False);
                Assert.That(floatWindow.TopMost, Is.True);
            }
        }
    }
}
