using System;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;
using WeifenLuo.WinFormsUI.ThemeVS2015;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class WindowListAndFocusTestFixture
    {
        private static Form CreateOffScreenHost(out DockPanel dockPanel)
        {
            var host = new Form
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-32000, -32000),
                Size = new Size(800, 600),
                ShowInTaskbar = false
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
        public void WindowListHandlesNullIconAndMarksActiveDocumentChecked()
        {
            using (var host = CreateOffScreenHost(out var dockPanel))
            using (var doc1 = new DockContent { Text = "Doc1", TabText = "Doc1", Icon = null })
            using (var doc2 = new DockContent { Text = "Doc2", TabText = "Doc2" })
            {
                doc1.Show(dockPanel, DockState.Document);
                doc2.Show(dockPanel, DockState.Document);
                doc2.Activate();
                Application.DoEvents();

                var strip = doc2.Pane.TabStripControl;
                var selectMenuProp = strip.GetType().GetProperty("SelectMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(selectMenuProp, Is.Not.Null);

                var populateMethod = typeof(DockPaneStripBase).GetMethod("PopulateSelectMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(populateMethod, Is.Not.Null);

                var menu = (ContextMenuStrip)selectMenuProp.GetValue(strip, null);
                Assert.DoesNotThrow(() => populateMethod.Invoke(strip, new object[] { menu, null }));

                Assert.That(menu.Items.Count, Is.EqualTo(2));
                var item1 = (ToolStripMenuItem)menu.Items[0];
                var item2 = (ToolStripMenuItem)menu.Items[1];
                Assert.That(item1.Checked, Is.False);
                Assert.That(item2.Checked, Is.True);
            }
        }

        [Test]
        public void ActivatingContentRestoresFocusToChildControlAcrossDockedAndFloatingWindows()
        {
            using (var host = CreateOffScreenHost(out var dockPanel))
            using (var doc1 = new DockContent { Text = "Doc1" })
            using (var doc2 = new DockContent { Text = "Doc2" })
            using (var tool = new DockContent { Text = "Tool1" })
            {
                var tb1 = new TextBox { Name = "tb1", Dock = DockStyle.Top };
                var tb2 = new TextBox { Name = "tb2", Dock = DockStyle.Top };
                var tbTool = new TextBox { Name = "tbTool", Dock = DockStyle.Top };
                doc1.Controls.Add(tb1);
                doc2.Controls.Add(tb2);
                tool.Controls.Add(tbTool);

                doc1.Show(dockPanel, DockState.Document);
                doc2.Show(dockPanel, DockState.Document);
                tool.Show(dockPanel, DockState.DockLeft);
                Application.DoEvents();

                doc1.ActiveControl = tb1;
                doc2.ActiveControl = tb2;
                tool.ActiveControl = tbTool;

                doc1.Activate();
                Application.DoEvents();
                Assert.That(doc1.Pane.ActiveContent, Is.SameAs(doc1));
                Assert.That(doc1.ActiveControl, Is.SameAs(tb1));

                tool.Activate();
                Application.DoEvents();
                Assert.That(tool.Pane.ActiveContent, Is.SameAs(tool));
                Assert.That(tool.ActiveControl, Is.SameAs(tbTool));

                // Float tool and switch back to doc2 via window list helper
                tool.DockState = DockState.Float;
                Application.DoEvents();

                var strip = doc2.Pane.TabStripControl;
                var activateMethod = typeof(DockPaneStripBase).GetMethod("ActivateFromWindowList", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(activateMethod, Is.Not.Null);

                using (var fakeItem = new ToolStripMenuItem("Doc2") { Tag = doc2 })
                {
                    activateMethod.Invoke(strip, new object[] { fakeItem });
                    Application.DoEvents();
                }

                Assert.That(doc2.Pane.ActiveContent, Is.SameAs(doc2));
                Assert.That(doc2.ActiveControl, Is.SameAs(tb2));
            }
        }
    }
}
