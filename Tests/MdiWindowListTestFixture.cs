using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;
using WeifenLuo.WinFormsUI.ThemeVS2015;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class MdiWindowListTestFixture
    {
        private static Form CreateMdiHost(DocumentStyle style, out DockPanel dockPanel, out ToolStripMenuItem windowMenuItem)
        {
            var host = new Form
            {
                IsMdiContainer = true,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                Size = new Size(800, 600),
                ShowInTaskbar = false
            };

            windowMenuItem = new ToolStripMenuItem("&Window");
            var menuStrip = new MenuStrip
            {
                MdiWindowListItem = windowMenuItem
            };
            menuStrip.Items.Add(windowMenuItem);

            dockPanel = new DockPanel
            {
                Dock = DockStyle.Fill,
                Theme = new VS2015LightTheme(),
                DocumentStyle = style
            };

            host.MainMenuStrip = menuStrip;
            host.Controls.Add(dockPanel);
            host.Controls.Add(menuStrip);
            host.Show();
            Application.DoEvents();
            return host;
        }

        [TestCase(DocumentStyle.DockingMdi)]
        [TestCase(DocumentStyle.SystemMdi)]
        public void MdiWindowListPopulatesSyncsTabTextActiveCheckAndCleanup(DocumentStyle style)
        {
            using (var host = CreateMdiHost(style, out var dockPanel, out var windowMenuItem))
            {
                var doc1 = new DockContent { Text = "Doc1", TabText = "First Document" };
                var doc2 = new DockContent { Text = "Doc2", TabText = "Second Document" };

                try
                {
                    if (style == DocumentStyle.SystemMdi)
                    {
                        doc1.MdiParent = host;
                        doc1.Show();
                        doc2.MdiParent = host;
                        doc2.Show();
                    }
                    else
                    {
                        doc1.Show(dockPanel, DockState.Document);
                        doc2.Show(dockPanel, DockState.Document);
                    }

                    Application.DoEvents();

                    var items = windowMenuItem.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                    Assert.That(items.Select(i => i.Text), Is.EquivalentTo(new[] { "First Document", "Second Document" }));
                    Assert.That(items.Count(i => i.Checked), Is.EqualTo(1));

                    // Rename TabText and verify sync without duplicates
                    doc1.TabText = "Renamed First";
                    Application.DoEvents();
                    items = windowMenuItem.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                    Assert.That(items.Select(i => i.Text), Is.EquivalentTo(new[] { "Renamed First", "Second Document" }));

                    // Clicking menu item activates doc1 and checks it
                    var firstMenuItem = items.Single(i => i.Text == "Renamed First");
                    firstMenuItem.PerformClick();
                    Application.DoEvents();
                    var expectedActive = style == DocumentStyle.SystemMdi
                        ? (IDockContent)host.ActiveMdiChild
                        : dockPanel.ActiveDocument;
                    Assert.That(expectedActive, Is.SameAs(doc1));

                    items = windowMenuItem.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                    Assert.That(items.Single(i => i.Text == "Renamed First").Checked, Is.True);
                    Assert.That(items.Single(i => i.Text == "Second Document").Checked, Is.False);

                    // Close doc2 and verify stale entry removed
                    doc2.Close();
                    Application.DoEvents();
                    items = windowMenuItem.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                    Assert.That(items.Select(i => i.Text), Is.EqualTo(new[] { "Renamed First" }));

                    // Close doc1 and verify list is empty
                    doc1.Close();
                    Application.DoEvents();
                    items = windowMenuItem.DropDownItems.OfType<ToolStripMenuItem>().ToList();
                    Assert.That(items, Is.Empty);
                }
                finally
                {
                    if (!doc1.IsDisposed)
                        doc1.Dispose();
                    if (!doc2.IsDisposed)
                        doc2.Dispose();
                }
            }
        }
    }
}
