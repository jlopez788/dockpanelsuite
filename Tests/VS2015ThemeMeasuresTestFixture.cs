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
    public class VS2015ThemeMeasuresTestFixture
    {
        [Test]
        public void DefaultVS2015ThemesPreserveV31PaddingDefaults()
        {
            var themes = new VS2015ThemeBase[]
            {
                new VS2015BlueTheme(),
                new VS2015DarkTheme(),
                new VS2015LightTheme()
            };

            foreach (var theme in themes)
            {
                Assert.That(theme.Measures.DockPadding, Is.EqualTo(6));
                Assert.That(theme.Measures.DockPaddingEdges, Is.Null);
                Assert.That(theme.Measures.DocumentTabGapTop, Is.EqualTo(0));
                Assert.That(theme.Measures.DocumentTabGapLeft, Is.EqualTo(0));
                Assert.That(theme.Measures.DocumentTabGapRight, Is.EqualTo(0));
                Assert.That(theme.Measures.ToolWindowTabStripPadding, Is.EqualTo(Padding.Empty));
            }
        }

        [Test]
        public void CustomSideAndTopTabPaddingAffectsMeasuredStripHeightAndDockPadding()
        {
            var theme = new VS2015LightTheme();
            using (var host = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                Size = new Size(800, 600),
                ShowInTaskbar = false
            })
            using (var dockPanel = new DockPanel { Dock = DockStyle.Fill, Theme = theme })
            using (var doc = new DockContent { Text = "Doc1" })
            using (var tool1 = new DockContent { Text = "Tool1" })
            using (var tool2 = new DockContent { Text = "Tool2" })
            {
                host.Controls.Add(dockPanel);
                host.Show();
                doc.Show(dockPanel, DockState.Document);
                tool1.Show(dockPanel, DockState.DockLeft);
                tool2.Show(tool1.Pane, null);
                Application.DoEvents();

                int defaultDocStripHeight = doc.Pane.TabStripControl.Height;
                int defaultToolStripHeight = tool1.Pane.TabStripControl.Height;

                // Customize top document tab gap and side tool-window tab strip padding independently (#665)
                theme.Measures.DockPaddingEdges = new Padding(0, 4, 0, 0);
                theme.Measures.DocumentTabGapTop = 5;
                theme.Measures.ToolWindowTabStripPadding = new Padding(2, 3, 2, 4);

                dockPanel.PerformLayout();
                doc.Pane.PerformLayout();
                tool1.Pane.PerformLayout();
                Application.DoEvents();

                Assert.That(dockPanel.DockPadding.Left, Is.EqualTo(0));
                Assert.That(dockPanel.DockPadding.Right, Is.EqualTo(0));
                Assert.That(dockPanel.DockPadding.Bottom, Is.EqualTo(0));
                Assert.That(dockPanel.DockPadding.Top, Is.EqualTo(4));
                Assert.That(doc.Pane.TabStripControl.Height, Is.GreaterThan(defaultDocStripHeight));
                Assert.That(tool1.Pane.TabStripControl.Height, Is.GreaterThanOrEqualTo(defaultToolStripHeight + 7));
            }
        }
    }
}
