using System;
using System.Drawing;
using System.Windows.Forms;
using AppTabs.Core;

namespace AppTabs.App
{
    internal sealed class SettingsDialog : ShellDialog
    {
        private readonly ThemedSelect preference = new ThemedSelect { Name = "preference" };
        private readonly HotkeyBox hotkey = new HotkeyBox { Name = "hotkeyChoice" };
        private readonly NumericUpDown recentLimit = new NumericUpDown { Name = "recentJoinLimit", Minimum = RecentAppsPolicy.MinimumLimit, Maximum = RecentAppsPolicy.MaximumLimit, BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center };
        private readonly CheckBox borderless = new ThemedCheckBox("分组窗口使用无边框") { Name = "borderlessGrouped" };
        private readonly CheckBox hide = new ThemedCheckBox("隐藏到系统托盘") { Name = "hideToTray" };
        private readonly CheckBox mini = new ThemedCheckBox("Mini 模式（标题栏 / 工具栏 20px）") { Name = "miniMode" };
        private readonly CheckBox toolbarHidden = new ThemedCheckBox("隐藏工具栏") { Name = "toolbarHidden" };
        private readonly Panel general, tabsPage, keys;
        private readonly SidebarButton generalNav, tabsNav, keysNav;
        private readonly Font headingFont = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold);
        private readonly Font sectionFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        public AttachPreference Preference => (AttachPreference)preference.SelectedIndex;
        public string Hotkey => hotkey.Hotkey;
        public Action? BeginHotkeyCapture { get; set; }
        public Action? EndHotkeyCapture { get; set; }
        public bool HideToTray => hide.Checked;
        public int RecentJoinLimit => (int)recentLimit.Value;
        public bool BorderlessGrouped => borderless.Checked;
        public bool MiniMode => mini.Checked;
        public bool ToolbarHidden => toolbarHidden.Checked;

        public SettingsDialog(AppState state, bool services = true) : base(services)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            Text = "设置 — AppTabs"; ClientSize = new Size(800, 640);
            preference.SetItems(new[] { "自动 · 优先嵌入", "分组", "实验性嵌入" });
            preference.SelectedIndex = Enum.IsDefined(typeof(AttachPreference), state.Preference) ? (int)state.Preference : 0;
            hotkey.Hotkey = state.Hotkey ?? "";
            hotkey.CaptureStarted += (_, __) => BeginHotkeyCapture?.Invoke();
            hotkey.CaptureEnded += (_, __) => EndHotkeyCapture?.Invoke();
            hide.Checked = state.HideToTray;
            recentLimit.Value = Math.Max(RecentAppsPolicy.MinimumLimit, Math.Min(RecentAppsPolicy.MaximumLimit, state.RecentJoinLimit));
            borderless.Checked = state.BorderlessGrouped != false;
            mini.Checked = state.MiniMode;
            toolbarHidden.Checked = state.ToolbarHidden;

            var host = new Panel { Name = "settingsPages", Dock = DockStyle.Fill, Padding = new Padding(26, 18, 26, 10), BackColor = Color.White };
            general = new Panel { Name = "generalPage", Dock = DockStyle.Fill, BackColor = Color.White };
            tabsPage = new Panel { Name = "tabsPage", Dock = DockStyle.Fill, BackColor = Color.White };
            keys = new Panel { Name = "hotkeyPage", Dock = DockStyle.Fill, BackColor = Color.White };
            BuildGeneral(general); BuildTabs(tabsPage); BuildKeys(keys);
            host.Controls.Add(general); host.Controls.Add(tabsPage); host.Controls.Add(keys);

            var navigation = new FlowLayoutPanel { Name = "settingsNavigation", Dock = DockStyle.Left, Width = 190,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 18, 12, 12), BackColor = Theme.Surface };
            generalNav = new SidebarButton(UiGlyph.Settings, "常规") { Name = "generalNav", Width = 166 };
            tabsNav = new SidebarButton(UiGlyph.TabBar, "标签栏") { Name = "tabsNav", Width = 166 };
            keysNav = new SidebarButton(UiGlyph.Keyboard, "快捷键") { Name = "hotkeyNav", Width = 166 };
            navigation.Controls.AddRange(new Control[] { generalNav, tabsNav, keysNav });
            generalNav.Click += (_, __) => SelectPage(0); tabsNav.Click += (_, __) => SelectPage(1); keysNav.Click += (_, __) => SelectPage(2);

            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 56, FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false, Padding = new Padding(8), BackColor = Color.White };
            var save = Theme.Button("保存", true); save.Name = "saveSettings"; save.DialogResult = DialogResult.OK;
            var cancel = Theme.Button("取消"); cancel.DialogResult = DialogResult.Cancel;
            footer.Controls.Add(save); footer.Controls.Add(cancel);
            var root = new Panel { Dock = DockStyle.Fill }; root.Controls.Add(host); root.Controls.Add(navigation); root.Controls.Add(footer);
            Controls.Add(root); AcceptButton = save; CancelButton = cancel; SelectPage(0);
        }

        private void BuildGeneral(Panel page)
        {
            var rows = PageRows(); page.Controls.Add(rows);
            AddRow(rows, PageHeader("常规", "只修改本机设置；不会自动接管或启动软件。"), 50);
            AddRow(rows, Section("加入窗口"), 30);
            AddRow(rows, Field("默认挂载模式", preference), 38);
            AddRow(rows, Note("自动优先嵌入，检查不通过时回退分组；仅影响之后加入的窗口。"), 34);
            AddRow(rows, Field("最近应用数量", recentLimit), 38);
            AddRow(rows, Note("“加入”菜单只列出最近加入且仍在运行的匹配窗口。"), 28);
            AddRow(rows, Section("安全行为"), 30);
            AddRow(rows, Note("标签 ×、Ctrl+W 与默认退出都会分离并保留软件；关闭软件必须使用独立操作。\n查询失败会保留恢复记录，不会当作窗口已消失。"), 54);
            AddSpacer(rows);
        }
        private void BuildTabs(Panel page)
        {
            var rows = PageRows(); page.Controls.Add(rows);
            AddRow(rows, PageHeader("标签栏", "调整标题栏、工具栏和分组窗口的显示方式。"), 50);
            AddRow(rows, Section("外观"), 30);
            AddRow(rows, mini, 30);
            AddRow(rows, Note("标题栏与工具栏压缩到 20px，为托管软件留出更多空间。"), 28);
            AddRow(rows, toolbarHidden, 30);
            AddRow(rows, Note("隐藏工具栏后，可用 Ctrl+Shift+B 或应用图标菜单恢复。"), 28);
            AddRow(rows, Section("分组窗口"), 30);
            AddRow(rows, borderless, 30);
            AddRow(rows, Note("关闭后使用软件原生标题栏 / 边框；仅影响之后加入的窗口。"), 34);
            AddSpacer(rows);
        }
        private void BuildKeys(Panel page)
        {
            var rows = PageRows(); page.Controls.Add(rows);
            AddRow(rows, PageHeader("快捷键", "全局呼出与应用内固定快捷键。"), 50);
            AddRow(rows, Section("全局快捷键"), 30);
            AddRow(rows, Note("其他软件前台时呼出 AppTabs；AppTabs 前台时切后台。"), 28);
            AddRow(rows, Field("呼出 / 切后台", hotkey), 38);
            AddRow(rows, Note("点击输入框后按下组合键（Ctrl / Alt / Shift / Win + 字母、数字、F1–F12 或 Space）；Esc 清空，至少需要一个修饰键。"), 40);
            AddRow(rows, hide, 30);
            AddRow(rows, Note("默认不勾选：关闭窗口直接退出并保留软件；全局快捷键切后台时最小化。\n勾选后关闭 / 切后台隐藏到托盘，托盘图标常驻；退出请用托盘或应用图标菜单。"), 52);
            AddRow(rows, Section("应用内快捷键"), 30);
            AddRow(rows, FixedBindings(), 168);
            AddRow(rows, Note("仅宿主或当前标签前台生效；模态对话框期间停用，不支持任意重绑。"), 40);
            AddSpacer(rows);
        }

        private void SelectPage(int index)
        {
            general.Visible = index == 0; tabsPage.Visible = index == 1; keys.Visible = index == 2;
            generalNav.Selected = index == 0; tabsNav.Selected = index == 1; keysNav.Selected = index == 2;
        }
        private Control PageHeader(string title, string note)
        {
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            table.Controls.Add(new Label { Text = title, Font = headingFont, ForeColor = Theme.Ink, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }, 0, 0);
            table.Controls.Add(new Label { Text = note, ForeColor = Theme.Muted, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoEllipsis = true }, 0, 1);
            return table;
        }
        private Control Section(string text) => new Label { Text = text, Font = sectionFont, ForeColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
        private static Label Note(string text) => new Label { Text = text, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false, AutoEllipsis = true };
        private Control Field(string label, Control input)
        {
            var row = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 3, 0, 3) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Ink }, 0, 0);
            var field = new FieldHost(input) { Dock = DockStyle.Fill, Height = Theme.Pixels(DeviceDpi, 32) };
            row.Controls.Add(field, 1, 0); return row;
        }
        private static TableLayoutPanel PageRows() => new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 0, Margin = Padding.Empty };
        private static void AddRow(TableLayoutPanel table, Control control, int height)
        {
            int row = table.RowCount++; table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            control.Dock = DockStyle.Fill; control.Margin = Padding.Empty; table.Controls.Add(control, 0, row);
        }
        private static void AddSpacer(TableLayoutPanel table) { table.RowCount++; table.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); }
        private static Control FixedBindings()
        {
            var table = new TableLayoutPanel { Name = "fixedBindings", ColumnCount = 2, RowCount = 8, BackColor = Theme.Surface, Padding = new Padding(10, 0, 8, 0) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            string[,] bindings = { { "Ctrl + Tab / Ctrl + PageDown", "下一个标签" }, { "Ctrl + Shift + Tab / Ctrl + PageUp", "上一个标签" },
                { "Ctrl + 1 … 9", "跳转第 1 … 9 个标签" }, { "Ctrl + 0", "跳转到最后一个标签" }, { "Ctrl + W", "分离并保留软件" },
                { "Ctrl + P", "搜索标签" }, { "Ctrl + Shift + B", "隐藏 / 显示工具栏" }, { "Ctrl + Shift + M", "Mini 模式" } };
            for (int i = 0; i < 8; i++)
            {
                table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 8));
                for (int j = 0; j < 2; j++) table.Controls.Add(new Label { Text = bindings[i, j], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false }, j, i);
            }
            return table;
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            hotkey.EndCapture();
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { headingFont.Dispose(); sectionFont.Dispose(); }
        }
    }
}
