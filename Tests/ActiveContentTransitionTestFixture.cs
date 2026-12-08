using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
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
    public class ActiveContentTransitionTestFixture
    {
        private sealed class NamedDockContent : DockContent
        {
            protected override string GetPersistString()
            {
                return Text;
            }
        }

        private static Form CreateOffScreenHost(out DockPanel dockPanel, DocumentStyle documentStyle = DocumentStyle.DockingSdi)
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
                DocumentStyle = documentStyle
            };

            host.Controls.Add(dockPanel);
            host.Show();
            Application.DoEvents();
            return host;
        }

        [Test]
        public void ReloadingFloatingAndDockedXmlWithHideOnCloseDoesNotThrow()
        {
            using (var host = CreateOffScreenHost(out var dockPanel))
            using (var contentForm = new NamedDockContent
            {
                Text = "ContentForm",
                DockAreas = DockAreas.Document,
                ShowHint = DockState.Document,
                HideOnClose = true
            })
            using (var toolForm = new NamedDockContent
            {
                Text = "ToolForm",
                DockAreas = DockAreas.DockLeft | DockAreas.DockRight | DockAreas.DockTop | DockAreas.DockBottom | DockAreas.Float,
                ShowHint = DockState.Float,
                HideOnClose = true,
                Size = new Size(150, 200)
            })
            {
                var localContents = new List<DockContent> { toolForm, contentForm };
                var floatBounds = new Rectangle(-31900, -31900, 150, 200);

                toolForm.Show(dockPanel, floatBounds);
                contentForm.Show(dockPanel);
                Application.DoEvents();

                byte[] floatingXml;
                using (var ms = new MemoryStream())
                {
                    dockPanel.SaveAsXml(ms, System.Text.Encoding.UTF8);
                    floatingXml = ms.ToArray();
                }

                toolForm.DockState = DockState.DockTop;
                Application.DoEvents();

                byte[] dockedXml;
                using (var ms = new MemoryStream())
                {
                    dockPanel.SaveAsXml(ms, System.Text.Encoding.UTF8);
                    dockedXml = ms.ToArray();
                }

                void Reload(byte[] xmlBytes)
                {
                    foreach (var content in localContents)
                        content.DockPanel = null;

                    foreach (var window in dockPanel.FloatWindows.ToList())
                        window.Close();

                    using (var ms = new MemoryStream(xmlBytes))
                    {
                        dockPanel.LoadFromXml(ms, persist => localContents.FirstOrDefault(x => x.Text == persist));
                    }

                    Application.DoEvents();
                }

                Assert.DoesNotThrow(() =>
                {
                    Reload(dockedXml);
                    Reload(floatingXml);
                    Reload(dockedXml);
                });

                Assert.That(toolForm.DockState, Is.EqualTo(DockState.DockTop));
                Assert.That(contentForm.DockState, Is.EqualTo(DockState.Document));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void ClosingHidingAutoHidingAndFloatingActiveContentMaintainsValidActiveContent(int additionalCount)
        {
            using (var host = CreateOffScreenHost(out var dockPanel))
            {
                var observedStates = new List<DockState?>();
                dockPanel.ActiveContentChanged += (s, e) =>
                {
                    IDockContent current = dockPanel.ActiveContent;
                    observedStates.Add(current == null ? (DockState?)null : current.DockHandler.DockState);
                };

                var others = new List<DockContent>();
                try
                {
                    for (int i = 0; i < additionalCount; i++)
                    {
                        var other = new NamedDockContent
                        {
                            Text = "Tool_" + i,
                            DockAreas = DockAreas.DockLeft | DockAreas.Float | DockAreas.Document,
                            HideOnClose = true
                        };
                        other.Show(dockPanel, DockState.DockLeft);
                        others.Add(other);
                    }

                    using (var active = new NamedDockContent
                    {
                        Text = "ActiveTool",
                        DockAreas = DockAreas.DockLeft | DockAreas.Float | DockAreas.Document,
                        HideOnClose = true
                    })
                    {
                        active.Show(dockPanel, DockState.DockLeft);
                        active.Activate();
                        Application.DoEvents();

                        Assert.DoesNotThrow(() =>
                        {
                            // Auto-hide
                            active.DockState = DockState.DockLeftAutoHide;
                            Application.DoEvents();

                            // Restore docked
                            active.DockState = DockState.DockLeft;
                            active.Activate();
                            Application.DoEvents();

                            // Float
                            active.DockState = DockState.Float;
                            Application.DoEvents();

                            // Re-dock and hide
                            active.DockState = DockState.DockLeft;
                            active.Activate();
                            Application.DoEvents();
                            active.Hide();
                            Application.DoEvents();

                            // Show again and close
                            active.Show(dockPanel, DockState.DockLeft);
                            active.Activate();
                            Application.DoEvents();
                            active.Close();
                            Application.DoEvents();
                        });

                        if (additionalCount == 0)
                        {
                            Assert.That(dockPanel.ActiveContent, Is.Null);
                        }
                        else
                        {
                            Assert.That(others[0].Pane.ActiveContent, Is.Not.Null);
                            Assert.That(others[0].Pane.ActiveContent.DockHandler.IsHidden, Is.False);
                        }

                        foreach (var observedState in observedStates)
                        {
                            if (observedState.HasValue)
                            {
                                Assert.That(observedState.Value, Is.Not.EqualTo(DockState.Hidden));
                                Assert.That(observedState.Value, Is.Not.EqualTo(DockState.Unknown));
                            }
                        }
                    }
                }
                finally
                {
                    foreach (var other in others)
                        other.Dispose();
                }
            }
        }
    }
}
