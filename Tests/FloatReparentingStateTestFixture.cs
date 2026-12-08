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
    public class FloatReparentingStateTestFixture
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
        public void RichTextBoxPreservesRtfFormattingAndColorsAcrossFloatAndRedock()
        {
            using (var host = CreateOffScreenHost(out var dockPanel))
            using (var logContent = new DockContent
            {
                Text = "Log",
                DockAreas = DockAreas.DockBottom | DockAreas.Float | DockAreas.Document
            })
            {
                var rtb = new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.FromArgb(30, 30, 30),
                    ForeColor = Color.LightGray,
                    ReadOnly = true
                };
                logContent.Controls.Add(rtb);
                logContent.Show(dockPanel, DockState.DockBottom);
                Application.DoEvents();

                // Append colored segments like a log viewer (#681)
                rtb.ReadOnly = false;
                rtb.SelectionColor = Color.Red;
                rtb.AppendText("ERROR: ");
                rtb.SelectionColor = Color.LimeGreen;
                rtb.AppendText("Connection restored");
                rtb.ReadOnly = true;

                string expectedRtf = rtb.Rtf;
                Assert.That(expectedRtf, Does.Contain("colortbl"));

                // Float
                logContent.DockState = DockState.Float;
                Application.DoEvents();

                Assert.That(rtb.BackColor, Is.EqualTo(Color.FromArgb(30, 30, 30)));
                Assert.That(rtb.ForeColor, Is.EqualTo(Color.LightGray));
                Assert.That(rtb.ReadOnly, Is.True);
                Assert.That(rtb.Rtf, Does.Contain("colortbl"));

                rtb.Select(0, 5);
                Assert.That(rtb.SelectionColor.ToArgb(), Is.EqualTo(Color.Red.ToArgb()));
                rtb.Select(7, 10);
                Assert.That(rtb.SelectionColor.ToArgb(), Is.EqualTo(Color.LimeGreen.ToArgb()));

                // Re-dock
                logContent.DockState = DockState.DockBottom;
                Application.DoEvents();

                Assert.That(rtb.Rtf, Does.Contain("colortbl"));
                rtb.Select(0, 5);
                Assert.That(rtb.SelectionColor.ToArgb(), Is.EqualTo(Color.Red.ToArgb()));
                rtb.Select(7, 10);
                Assert.That(rtb.SelectionColor.ToArgb(), Is.EqualTo(Color.LimeGreen.ToArgb()));
            }
        }
    }
}
