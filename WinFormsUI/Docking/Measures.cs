using System.Windows.Forms;

namespace WeifenLuo.WinFormsUI.Docking
{
    public class Measures
    {
        public int SplitterSize = 4;
        public int AutoHideSplitterSize = 4;
        public int AutoHideTabLineWidth = 6;
        public int DockPadding { get; set; }
        public Padding? DockPaddingEdges { get; set; }
        public int DocumentTabGapTop { get; set; }
        public int DocumentTabGapLeft { get; set; }
        public int DocumentTabGapRight { get; set; }
        public Padding ToolWindowTabStripPadding { get; set; } = Padding.Empty;
    }

    internal static class MeasurePane
    {
        public const int MinSize = 24;
    }
}
