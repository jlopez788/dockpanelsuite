using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;
using WeifenLuo.WinFormsUI.Docking;

namespace Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)]
    public class DockContentCollectionTestFixture
    {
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

        [Test]
        public void IndexOf_WhenUnfilteredCollection_ReturnsExpectedIndices()
        {
            var (form, panel) = CreateHost();
            try
            {
                var doc1 = new DockContent { Text = "Doc 1" };
                var doc2 = new DockContent { Text = "Doc 2" };
                var unshown = new DockContent { Text = "Unshown" };

                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);

                // DockPanel.Contents and DockPane.Contents are DockContentCollection instances with DockPane == null
                Assert.That(panel.Contents.IndexOf(doc1), Is.EqualTo(0));
                Assert.That(panel.Contents.IndexOf(doc2), Is.EqualTo(1));
                Assert.That(panel.Contents.IndexOf(unshown), Is.EqualTo(-1));
                Assert.That(panel.Contents.IndexOf(null), Is.EqualTo(-1));

                var pane = doc1.Pane;
                Assert.That(pane.Contents.IndexOf(doc1), Is.EqualTo(0));
                Assert.That(pane.Contents.IndexOf(doc2), Is.EqualTo(1));
                Assert.That(pane.Contents.IndexOf(unshown), Is.EqualTo(-1));
                Assert.That(pane.Contents.IndexOf(null), Is.EqualTo(-1));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }

        [Test]
        public void IndexOf_WhenDisplayingContentsCollection_SkipsHiddenContents()
        {
            var (form, panel) = CreateHost();
            try
            {
                var doc1 = new DockContent { Text = "Doc 1" };
                var doc2 = new DockContent { Text = "Doc 2" };
                var doc3 = new DockContent { Text = "Doc 3" };

                doc1.Show(panel, DockState.Document);
                doc2.Show(panel, DockState.Document);
                doc3.Show(panel, DockState.Document);

                var pane = doc1.Pane;
                doc2.Hide();
                Application.DoEvents();

                // DockPane.DisplayingContents is backed by DockPane != null
                Assert.That(pane.DisplayingContents.IndexOf(doc1), Is.EqualTo(0));
                Assert.That(pane.DisplayingContents.IndexOf(doc2), Is.EqualTo(-1));
                Assert.That(pane.DisplayingContents.IndexOf(doc3), Is.EqualTo(1));
                Assert.That(pane.DisplayingContents.IndexOf(null), Is.EqualTo(-1));
            }
            finally
            {
                form.Close();
                form.Dispose();
            }
        }
    }
}
