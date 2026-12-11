using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AppTabs.Core;

namespace AppTabs.App
{
    /// <summary>Left navigation item: icon + label, rounded selection and accent bar.</summary>
    internal sealed class SidebarButton : Button
    {
        private bool hovered, selected;
        public UiGlyph Glyph { get; }
        public bool Selected { get => selected; set { if (selected != value) { selected = value; Invalidate(); } } }
        public SidebarButton(UiGlyph glyph, string text)
        {
            Glyph = glyph; Text = text; AutoSize = false; Height = 42; Margin = new Padding(0, 2, 0, 2);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; TabStop = true; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent?.BackColor ?? Theme.Surface);
            int radius = Theme.Pixels(DeviceDpi, 8);
            Color fill = selected ? Color.White : hovered ? Theme.Hover : Color.Transparent;
            if (fill != Color.Transparent)
                using (var brush = new SolidBrush(fill))
                using (var path = DialogStyle.Round(new Rectangle(1, 1, Width - 2, Height - 2), radius)) g.FillPath(brush, path);
            if (selected)
                using (var brush = new SolidBrush(Theme.Accent)) g.FillRectangle(brush, 1, Theme.Pixels(DeviceDpi, 10), Theme.Pixels(DeviceDpi, 3), Height - Theme.Pixels(DeviceDpi, 20));
            int icon = Theme.Pixels(DeviceDpi, 18), left = Theme.Pixels(DeviceDpi, 16);
            var color = selected ? Theme.Accent : Theme.Ink;
            ChromeGlyphs.Draw(g, Glyph, new Rectangle(left, (Height - icon) / 2, icon, icon), color);
            int textLeft = left + icon + Theme.Pixels(DeviceDpi, 10);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Math.Max(1, Width - textLeft - Theme.Pixels(DeviceDpi, 8)), Height), color,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -4, -4));
        }
    }

    /// <summary>Settings checkbox with the same rounded 18px box as the rest of the app.</summary>
    internal sealed class ThemedCheckBox : CheckBox
    {
        private bool hovered;
        public ThemedCheckBox(string text)
        {
            Text = text; AutoSize = false; Height = 30; FlatStyle = FlatStyle.Flat; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Parent?.BackColor ?? Color.White);
            int box = Theme.Pixels(DeviceDpi, 18), x = 1, y = (Height - box) / 2;
            var border = !Enabled ? Color.FromArgb(220, 226, 235) : Checked ? Theme.Accent : hovered ? Color.FromArgb(160, 178, 203) : Theme.Line;
            using (var brush = new SolidBrush(Checked ? Theme.Accent : Color.White))
            using (var path = DialogStyle.Round(new Rectangle(x, y, box, box), Theme.Pixels(DeviceDpi, 4)))
            using (var pen = new Pen(border, 1F)) { g.FillPath(brush, path); g.DrawPath(pen, path); }
            if (Checked)
                using (var pen = new Pen(Color.White, Math.Max(1.6F, box / 10F)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(pen, new[] { new PointF(x + box * 0.24F, y + box * 0.52F), new PointF(x + box * 0.44F, y + box * 0.72F), new PointF(x + box * 0.78F, y + box * 0.30F) });
            int textLeft = x + box + Theme.Pixels(DeviceDpi, 9);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Math.Max(1, Width - textLeft - 2), Height),
                Enabled ? Theme.Ink : Theme.Disabled, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(textLeft, 4, Math.Max(1, Width - textLeft - 4), Height - 8));
        }
    }

    /// <summary>Owner-drawn single-select field used inside a <see cref="FieldHost"/>.</summary>
    internal sealed class ThemedSelect : Control
    {
        private readonly List<string> items = new List<string>();
        private ContextMenuStrip? selectMenu;
        private int selectedIndex = -1;
        public event EventHandler? SelectedIndexChanged;
        public int ItemCount => items.Count;
        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                int next = value < 0 || value >= items.Count ? -1 : value;
                if (selectedIndex == next) return;
                selectedIndex = next; Text = next >= 0 ? items[next] : ""; Invalidate(); SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        public void SetItems(IEnumerable<string> values)
        {
            items.Clear(); items.AddRange(values);
            if (selectedIndex >= items.Count) selectedIndex = items.Count - 1;
            Text = selectedIndex >= 0 ? items[selectedIndex] : "";
            Invalidate();
        }
        private string SelectedText => selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : "";
        public ThemedSelect()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable, true);
            TabStop = true; Cursor = Cursors.Hand; BackColor = Color.White; ForeColor = Theme.Ink;
            AccessibleRole = AccessibleRole.ComboBox; Height = Theme.Pixels(DeviceDpi, 22);
        }
        public override Size GetPreferredSize(Size proposedSize) => new Size(120, Theme.Pixels(DeviceDpi, 22));
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            int left = Theme.Pixels(DeviceDpi, 4), right = Theme.Pixels(DeviceDpi, 18);
            TextRenderer.DrawText(e.Graphics, SelectedText, Font, new Rectangle(left, 0, Math.Max(1, Width - left - right), Height), Enabled ? ForeColor : Theme.Disabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            int x = Width - Theme.Pixels(DeviceDpi, 10), y = Height / 2 - Theme.Pixels(DeviceDpi, 2);
            using (var pen = new Pen(Enabled ? Theme.Muted : Theme.Disabled, Math.Max(1, DeviceDpi / 96F)))
            {
                e.Graphics.DrawLine(pen, x - Theme.Pixels(DeviceDpi, 4), y, x, y + Theme.Pixels(DeviceDpi, 4));
                e.Graphics.DrawLine(pen, x, y + Theme.Pixels(DeviceDpi, 4), x + Theme.Pixels(DeviceDpi, 4), y);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            Focus(); ShowMenu();
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { ShowMenu(); e.Handled = true; e.SuppressKeyPress = true; }
        }
        private void ShowMenu()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (selectMenu == null)
                selectMenu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true, ShowItemToolTips = false };
            // Reuse one dropdown. WinForms' modal menu stack still references a menu while its
            // Closed event is running, so disposing a fresh menu there throws ObjectDisposedException.
            foreach (var old in selectMenu.Items.OfType<ToolStripItem>().ToArray()) old.Dispose();
            selectMenu.Items.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                int index = i;
                var item = new ToolStripMenuItem(items[i]) { Checked = index == selectedIndex };
                item.Click += (_, __) => SelectedIndex = index;
                selectMenu.Items.Add(item);
            }
            if (selectMenu.Visible) selectMenu.Close();
            try { selectMenu.Show(this, new Point(0, Height)); }
            catch { /* Keep the shared menu usable if the popup was dismissed while opening. */ }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && selectMenu != null)
            {
                if (selectMenu.Visible) selectMenu.Close();
                selectMenu.Dispose(); selectMenu = null;
            }
            base.Dispose(disposing);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }

    /// <summary>Keyboard capture field for the global hotkey. Click, then press a modifier plus
    /// a letter / digit / F1–F12 / Space; Esc clears. The host unregisters the old hotkey while
    /// this control has focus, so pressing the current combination is captured.</summary>
    internal sealed class HotkeyBox : Control
    {
        private string hotkey = "";
        private bool capturing;
        public event EventHandler? CaptureStarted;
        public event EventHandler? CaptureEnded;
        public string Hotkey
        {
            get => hotkey;
            set { hotkey = value ?? ""; Text = hotkey; Invalidate(); }
        }
        public HotkeyBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable, true);
            TabStop = true; Cursor = Cursors.Hand; BackColor = Color.White; ForeColor = Theme.Ink;
            AccessibleRole = AccessibleRole.Text; AccessibleName = "全局快捷键";
            Height = Theme.Pixels(DeviceDpi, 22);
        }
        public override Size GetPreferredSize(Size proposedSize) => new Size(160, Theme.Pixels(DeviceDpi, 22));
        public void EndCapture()
        {
            if (!capturing) return;
            capturing = false; CaptureEnded?.Invoke(this, EventArgs.Empty); Invalidate();
        }
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            if (capturing) return;
            capturing = true; CaptureStarted?.Invoke(this, EventArgs.Empty); Invalidate();
        }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); EndCapture(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled && e.Button == MouseButtons.Left) Focus(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            bool has = hotkey.Length > 0;
            string text = has ? hotkey : capturing ? "按下组合键…" : "未设置";
            Color color = has ? ForeColor : Theme.Muted;
            int left = Theme.Pixels(DeviceDpi, 4);
            TextRenderer.DrawText(e.Graphics, text, Font, new Rectangle(left, 0, Math.Max(1, Width - left - Theme.Pixels(DeviceDpi, 4)), Height), Enabled ? color : Theme.Disabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (TryCapture(e.KeyData)) { e.Handled = true; e.SuppressKeyPress = true; }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (TryCapture(keyData)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }
        private bool TryCapture(Keys keyData)
        {
            if (!capturing) return false;
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.None) return true;
            if (key == Keys.Escape) { Hotkey = ""; return true; }
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin) return true;
            if (key == Keys.Tab && (keyData & (Keys.Control | Keys.Alt | Keys.Shift)) == 0) return false;
            var modifiers = HotkeyModifiers.None;
            if ((keyData & Keys.Control) != 0) modifiers |= HotkeyModifiers.Control;
            if ((keyData & Keys.Alt) != 0) modifiers |= HotkeyModifiers.Alt;
            if ((keyData & Keys.Shift) != 0) modifiers |= HotkeyModifiers.Shift;
            if (IsWinDown()) modifiers |= HotkeyModifiers.Win;
            var definition = HotkeyDefinition.FromKey((int)key, modifiers);
            if (definition.IsValid) Hotkey = definition.ToString();
            return true;
        }
        private static bool IsWinDown() => (GetAsyncKeyState(0x5B) & 0x8000) != 0 || (GetAsyncKeyState(0x5C) & 0x8000) != 0;
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    }

    /// <summary>1px rounded field frame; hosts a borderless combo / stepper with consistent padding.</summary>
    internal sealed class FieldHost : Panel
    {
        private readonly Control content;
        public FieldHost(Control content)
        {
            this.content = content;
            BackColor = Color.White; Height = Theme.Pixels(DeviceDpi, 32); Padding = new Padding(8, 0, 6, 0);
            content.BackColor = Color.White;
            content.Enter += (_, __) => Invalidate();
            content.Leave += (_, __) => Invalidate();
            Controls.Add(content);
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int preferred = Math.Max(Theme.Pixels(DeviceDpi, 18), content.PreferredSize.Height);
            int height = Math.Min(Math.Max(Theme.Pixels(DeviceDpi, 18), Height - 2), preferred);
            content.Bounds = new Rectangle(Padding.Left, Math.Max(1, (Height - height) / 2), Math.Max(1, Width - Padding.Horizontal), height);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var color = content.Focused ? Theme.Accent : Theme.Line;
            var smoothing = e.Graphics.SmoothingMode; var offset = e.Graphics.PixelOffsetMode;
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; e.Graphics.PixelOffsetMode = PixelOffsetMode.None;
                using (var path = DialogStyle.Round(new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), Theme.Pixels(DeviceDpi, 6)))
                using (var pen = new Pen(color, 1F)) e.Graphics.DrawPath(pen, path);
            }
            finally { e.Graphics.PixelOffsetMode = offset; e.Graphics.SmoothingMode = smoothing; }
        }
    }
}
