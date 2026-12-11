using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AppTabs.Core;

namespace AppTabs.App
{
    /// <summary>Managing favorites and named groups. Edits stay in a private copy; the host
    /// only receives a validated snapshot after Save/Open, and this dialog never launches,
    /// attaches or closes any software.</summary>
    public sealed class LibraryManagerDialog : ShellDialog
    {
        private AppLibrary working;
        private AppLibrary? result;
        private readonly Action<AppLibrary>? commitLibrary;
        private readonly List<SavedWindow> openWindows;
        public Exception? LastCommitError { get; private set; }
        public bool Dirty { get; private set; }
        public AppLibrary? Result => result?.Copy();
        public string? RequestedFavoriteId { get; private set; }
        public string? RequestedGroupId { get; private set; }

        private readonly TabControl pages;
        private readonly ListView favorites = new ListView();
        private readonly ListView groups = new ListView();
        private readonly ListView groupTabs = new ListView();
        private readonly Label status = new Label { AutoEllipsis = true, ForeColor = Theme.Muted };
        private readonly Button openFavorite = Theme.Button("启动应用", true);
        private readonly Button renameFavorite = Theme.Button("重命名…");
        private readonly Button removeFavorite = Theme.Button("删除收藏");
        private readonly Button addFavorite = Theme.Button("添加应用…");
        private readonly Button openGroup = Theme.Button("追加打开", true);
        private readonly Button renameGroup = Theme.Button("重命名…");
        private readonly Button removeGroup = Theme.Button("删除标签组");
        private readonly Button addGroupTab = Theme.Button("添加当前标签…");
        private readonly Button editGroupTab = Theme.Button("编辑别名…");
        private const int GroupTabDeleteColumn = 2;
        private int deleteHoverIndex = -1;

        public LibraryManagerDialog(AppLibrary library, bool services = true, Action<AppLibrary>? commit = null,
            IReadOnlyList<SavedWindow>? openWindows = null) : base(services)
        {
            if (library == null) throw new ArgumentNullException(nameof(library));
            library.Validate(); working = library.Copy(); commitLibrary = commit;
            this.openWindows = (openWindows ?? Array.Empty<SavedWindow>()).Select(window => window.Copy()).ToList();
            Text = "管理收藏与标签组 — AppTabs";
            ClientSize = new Size(940, 548); MinimumSize = new Size(680, 460);

            openFavorite.Name = "openFavorite"; renameFavorite.Name = "renameFavorite"; removeFavorite.Name = "removeFavorite";
            addFavorite.Name = "addFavorite"; openGroup.Name = "openGroup"; renameGroup.Name = "renameGroup";
            removeGroup.Name = "removeGroup"; addGroupTab.Name = "addGroupTab"; editGroupTab.Name = "editGroupTab";
            status.Name = "status";
            pages = new TabControl { Dock = DockStyle.Fill };
            pages.TabPages.Add(BuildFavoritesPage());
            pages.TabPages.Add(BuildGroupsPage());

            var outer = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 10), ColumnCount = 1, RowCount = 3, BackColor = Color.White };
            outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            status.Dock = DockStyle.Fill;
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White };
            var save = Theme.Button("保存", true); save.Name = "save";
            var cancel = Theme.Button("取消"); cancel.Name = "cancel"; cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancel); buttons.Controls.Add(save);
            outer.Controls.Add(pages, 0, 0); outer.Controls.Add(status, 0, 1); outer.Controls.Add(buttons, 0, 2);
            Controls.Add(outer);
            AcceptButton = save; CancelButton = cancel;

            openFavorite.Click += (_, __) => OpenSelectedFavorite();
            renameFavorite.Click += (_, __) => RenameSelectedFavorite();
            removeFavorite.Click += (_, __) => RemoveSelectedFavorite();
            addFavorite.Click += (_, __) => AddFavorite();
            openGroup.Click += (_, __) => OpenSelectedGroup();
            renameGroup.Click += (_, __) => RenameSelectedGroup();
            removeGroup.Click += (_, __) => RemoveSelectedGroup();
            addGroupTab.Click += (_, __) => ShowAddGroupWindowMenu();
            editGroupTab.Click += (_, __) => RenameSelectedGroupTab();
            favorites.SelectedIndexChanged += (_, __) => UpdateFavoriteButtons();
            groups.SelectedIndexChanged += (_, __) => { UpdateGroupButtons(); RefreshGroupTabs(); };
            groupTabs.SelectedIndexChanged += (_, __) => UpdateGroupTabButtons();
            pages.SelectedIndexChanged += (_, __) => { UpdateGroupButtons(); UpdateStatus(); };
            save.Click += (_, __) => Commit(null, null);
            favorites.DoubleClick += (_, __) => OpenSelectedFavorite();
            groups.DoubleClick += (_, __) => OpenSelectedGroup();
            groupTabs.MouseDoubleClick += (_, e) => { if (DeleteColumnIndexAt(e.Location) < 0) RenameSelectedGroupTab(); };
            groupTabs.MouseMove += (_, e) => UpdateDeleteHover(e.Location);
            groupTabs.MouseLeave += (_, __) => UpdateDeleteHover(new Point(-1, -1));
            groupTabs.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left && e.Clicks == 1) { int index = DeleteColumnIndexAt(e.Location); if (index >= 0) RemoveGroupTabAt(index); } };
            groupTabs.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Delete || groupTabs.SelectedIndices.Count == 0) return;
                RemoveGroupTabAt(groupTabs.SelectedIndices[0]); e.Handled = true; e.SuppressKeyPress = true;
            };

            RefreshFavorites(); RefreshGroups(); RefreshGroupTabs(); SelectPage(false);
        }

        private TabPage BuildFavoritesPage()
        {
            var page = new TabPage("应用收藏") { Padding = new Padding(12, 10, 12, 10), BackColor = Color.White };
            ConfigureList(favorites, "应用收藏");
            favorites.Name = "favorites";
            favorites.Columns.Add("名称", 220);
            favorites.Columns.Add("程序路径", 560);
            EnableReorder(favorites, MoveFavorite);
            var actions = ActionRow(openFavorite, renameFavorite, removeFavorite, addFavorite);
            var note = new Label
            {
                Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted, AutoEllipsis = true,
                Text = "双击条目或点击“启动应用”可启动程序；拖动可调整收藏菜单顺序；如有修改，会一并保存。"
            };
            page.Controls.Add(favorites); page.Controls.Add(actions); page.Controls.Add(note);
            return page;
        }

        private TabPage BuildGroupsPage()
        {
            var page = new TabPage("标签组") { Padding = new Padding(12, 10, 12, 10), BackColor = Color.White };
            ConfigureList(groups, "标签组");
            groups.Name = "groups";
            groups.Columns.Add("名称", 180);
            groups.Columns.Add("窗口数", 80);
            EnableReorder(groups, MoveGroup);
            ConfigureList(groupTabs, "标签组内容");
            groupTabs.Name = "groupTabs";
            groupTabs.Columns.Add("别名", 150);
            groupTabs.Columns.Add("窗口标题", 310);
            groupTabs.Columns.Add("", 36);
            groupTabs.OwnerDraw = true;
            groupTabs.DrawColumnHeader += (_, e) => e.DrawDefault = true;
            groupTabs.DrawSubItem += DrawGroupTabSubItem;
            EnableReorder(groupTabs, MoveGroupTab);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.White };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.Controls.Add(SplitPane(groups, ActionRow(openGroup, renameGroup, removeGroup)), 0, 0);
            body.Controls.Add(SplitPane(groupTabs, ActionRow(addGroupTab, editGroupTab)), 1, 0);
            var note = new Label
            {
                Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted, AutoEllipsis = true,
                Text = "左侧选择标签组并拖动排序；右侧可添加当前标签、编辑别名、拖动排序，行尾 × 删除组内窗口。双击组名追加打开。"
            };
            page.Controls.Add(body); page.Controls.Add(note);
            return page;
        }

        private static FlowLayoutPanel ActionRow(params Control[] controls)
        {
            var row = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.White };
            row.Controls.AddRange(controls); return row;
        }
        private static Panel SplitPane(Control list, Control actions)
        {
            var pane = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            pane.Controls.Add(list); pane.Controls.Add(actions); return pane;
        }
        private static void ConfigureList(ListView list, string accessibleName)
        {
            list.Dock = DockStyle.Fill; list.View = View.Details; list.FullRowSelect = true; list.MultiSelect = false;
            list.BorderStyle = BorderStyle.FixedSingle; list.ShowItemToolTips = true; list.HideSelection = false;
            list.AccessibleName = accessibleName;
        }
        private void SelectPage(bool groupsPage)
        {
            pages.SelectedIndex = groupsPage ? 1 : 0;
            UpdateGroupButtons(); UpdateStatus();
        }

        private ApplicationFavorite? SelectedFavorite() =>
            favorites.SelectedItems.Count == 0 ? null : favorites.SelectedItems[0].Tag as ApplicationFavorite;
        private SavedWindowGroup? SelectedGroup() =>
            groups.SelectedItems.Count == 0 ? null : groups.SelectedItems[0].Tag as SavedWindowGroup;
        private SavedWindow? SelectedGroupTab() =>
            groupTabs.SelectedItems.Count == 0 ? null : groupTabs.SelectedItems[0].Tag as SavedWindow;

        private void RefreshFavorites(string? selectId = null)
        {
            favorites.BeginUpdate();
            try
            {
                favorites.Items.Clear();
                foreach (var favorite in working.Favorites)
                {
                    var item = new ListViewItem(favorite.Name) { Tag = favorite, ToolTipText = favorite.ImagePath };
                    item.SubItems.Add(favorite.ImagePath);
                    favorites.Items.Add(item);
                    if (favorite.Id == selectId) item.Selected = true;
                }
            }
            finally { favorites.EndUpdate(); }
            UpdateFavoriteButtons();
        }
        private void RefreshGroups(string? selectId = null)
        {
            groups.BeginUpdate();
            try
            {
                groups.Items.Clear();
                foreach (var group in working.Groups)
                {
                    var item = new ListViewItem(group.Name) { Tag = group, ToolTipText = group.Name + " · " + group.Windows.Count + " 个窗口" };
                    item.SubItems.Add(group.Windows.Count + " 个窗口");
                    groups.Items.Add(item);
                    if (group.Id == selectId) item.Selected = true;
                }
            }
            finally { groups.EndUpdate(); }
            UpdateGroupButtons();
        }
        private void RefreshGroupTabs(SavedWindow? select = null)
        {
            var group = SelectedGroup();
            deleteHoverIndex = -1; groupTabs.Cursor = Cursors.Default;
            groupTabs.BeginUpdate();
            try
            {
                groupTabs.Items.Clear();
                if (group != null)
                    for (int i = 0; i < group.Windows.Count; i++)
                    {
                        var saved = group.Windows[i];
                        var item = new ListViewItem(string.IsNullOrWhiteSpace(saved.CustomTitle) ? "（默认标题）" : saved.CustomTitle)
                        { Tag = saved, ToolTipText = saved.ImagePath + "\n" + saved.Title };
                        item.SubItems.Add(saved.Title);
                        item.SubItems.Add(""); // delete glyph column
                        if (i == group.ActiveIndex) item.ForeColor = Theme.Accent;
                        groupTabs.Items.Add(item);
                        if (ReferenceEquals(saved, select)) item.Selected = true;
                    }
            }
            finally { groupTabs.EndUpdate(); }
            UpdateGroupTabButtons();
        }
        private void UpdateFavoriteButtons()
        {
            bool selected = SelectedFavorite() != null;
            openFavorite.Enabled = renameFavorite.Enabled = removeFavorite.Enabled = selected;
            addFavorite.Enabled = working.Favorites.Count < AppLibrary.MaxFavorites;
        }
        private void UpdateGroupButtons()
        {
            bool selected = SelectedGroup() != null;
            openGroup.Enabled = renameGroup.Enabled = removeGroup.Enabled = selected;
        }
        private void UpdateGroupTabButtons()
        {
            var group = SelectedGroup();
            bool selected = SelectedGroupTab() != null;
            editGroupTab.Enabled = selected;
            addGroupTab.Enabled = group != null && openWindows.Count > 0 && group.Windows.Count < AppLibrary.MaxWindowsPerGroup;
        }
        private void UpdateStatus() =>
            status.Text = Dirty ? "有未保存的修改；保存或打开条目会保存修改，取消则放弃。" : "双击条目可打开；保存或打开时提交修改，取消则放弃。";
        private void MarkDirty() { Dirty = true; UpdateStatus(); }

        private void OpenSelectedFavorite()
        {
            var favorite = SelectedFavorite(); if (favorite == null) return;
            Commit(favorite.Id, null);
        }
        private void OpenSelectedGroup()
        {
            var group = SelectedGroup(); if (group == null) return;
            Commit(null, group.Id);
        }

        private void RenameSelectedFavorite()
        {
            var favorite = SelectedFavorite(); if (favorite == null) return;
            string? name = AskName("重命名收藏", favorite.Name); if (name == null) return;
            EditLibrary(copy => copy.Favorites.Single(item => item.Id == favorite.Id).Name = name, favorite.Id);
        }
        private void RenameSelectedGroup()
        {
            var group = SelectedGroup(); if (group == null) return;
            string? name = AskName("重命名标签组", group.Name); if (name == null) return;
            EditLibrary(copy => copy.Groups.Single(item => item.Id == group.Id).Name = name, groupId: group.Id);
        }
        private void RenameSelectedGroupTab()
        {
            var saved = SelectedGroupTab(); var group = SelectedGroup();
            if (saved == null || group == null) return;
            int index = group.Windows.IndexOf(saved);
            if (index < 0) return;
            string current = string.IsNullOrWhiteSpace(saved.CustomTitle) ? saved.Title : saved.CustomTitle!;
            using (var dialog = new TextDialog("编辑标签别名", "别名只影响标签显示；留空使用窗口标题。", current, Services))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string alias = dialog.Value.Trim();
                EditSelectedGroup(target => target.Windows[index].CustomTitle =
                    alias.Length == 0 ? null : TabManagementPolicy.NormalizeTitle(alias));
                var updated = SelectedGroup();
                if (updated != null && index < updated.Windows.Count) RefreshGroupTabs(updated.Windows[index]);
            }
        }

        private void RemoveSelectedFavorite()
        {
            var favorite = SelectedFavorite(); if (favorite == null) return;
            if (MessageBox.Show(this, "仅删除收藏记录，不会关闭或删除软件。确定删除？", "删除收藏", MessageBoxButtons.OKCancel,
                MessageBoxIcon.Question) != DialogResult.OK) return;
            EditLibrary(copy => copy.Favorites.RemoveAll(item => item.Id == favorite.Id));
        }
        private void RemoveSelectedGroup()
        {
            var group = SelectedGroup(); if (group == null) return;
            if (MessageBox.Show(this, "仅删除标签组记录，不会关闭已打开的标签。确定删除？", "删除标签组", MessageBoxButtons.OKCancel,
                MessageBoxIcon.Question) != DialogResult.OK) return;
            EditLibrary(copy => copy.Groups.RemoveAll(item => item.Id == group.Id));
        }

        private void AddFavorite()
        {
            if (working.Favorites.Count >= AppLibrary.MaxFavorites) { status.Text = "最多收藏 100 个应用。"; return; }
            string? path = PickExecutable(null); if (path == null) return;
            string? name = AskName("收藏应用", Path.GetFileNameWithoutExtension(path)); if (name == null) return;
            var favorite = new ApplicationFavorite { Name = name, ImagePath = path };
            try
            {
                var copy = working.Copy();
                var existing = copy.Favorites.FirstOrDefault(item => string.Equals(item.ImagePath, path, StringComparison.OrdinalIgnoreCase));
                if (existing != null) { existing.Name = name; favorite = existing; }
                else copy.Favorites.Add(favorite);
                copy.Validate(); working = copy; MarkDirty(); RefreshFavorites(favorite.Id);
            }
            catch (InvalidDataException error) { ShowError(error); }
        }
        private void EditLibrary(Action<AppLibrary> edit, string? favoriteId = null, string? groupId = null)
        {
            try
            {
                var copy = working.Copy(); edit(copy); copy.Validate();
                working = copy; MarkDirty();
                RefreshFavorites(favoriteId); RefreshGroups(groupId); RefreshGroupTabs();
            }
            catch (InvalidDataException error) { ShowError(error); }
        }
        private void EditSelectedGroup(Action<SavedWindowGroup> edit)
        {
            var group = SelectedGroup(); if (group == null) return;
            EditLibrary(copy => edit(copy.Groups.Single(item => item.Id == group.Id)), groupId: group.Id);
        }

        private void ShowAddGroupWindowMenu()
        {
            var group = SelectedGroup(); if (group == null) return;
            var candidates = openWindows.Where(window => !group.Windows.Any(item => SameWindow(item, window))).ToArray();
            var menu = new ContextMenuStrip { ShowImageMargin = false, ShowItemToolTips = true };
            if (candidates.Length == 0)
                menu.Items.Add(new ToolStripMenuItem("当前标签都已加入") { Enabled = false });
            else
            {
                var all = menu.Items.Add("添加所有当前标签（" + candidates.Length + "）", null, (_, __) => AddGroupWindows(candidates));
                all.ToolTipText = "将尚未加入此标签组的当前标签窗口全部追加到组内。";
                menu.Items.Add(new ToolStripSeparator());
                foreach (var candidate in candidates)
                {
                    var added = candidate;
                    string app = Path.GetFileNameWithoutExtension(candidate.ImagePath);
                    var item = new ToolStripMenuItem(MenuText(app + " · " + candidate.Title))
                    { ToolTipText = candidate.Title + "\n" + candidate.ImagePath };
                    item.Click += (_, __) => AddGroupWindows(new[] { added });
                    menu.Items.Add(item);
                }
            }
            menu.Closed += (_, __) => menu.Dispose();
            try { menu.Show(addGroupTab, new Point(0, addGroupTab.Height)); }
            catch { menu.Dispose(); throw; }
        }
        private void AddGroupWindows(IEnumerable<SavedWindow> windows)
        {
            var group = SelectedGroup(); if (group == null) return;
            int added = 0; SavedWindow? last = null;
            foreach (var window in windows)
            {
                if (group.Windows.Count >= AppLibrary.MaxWindowsPerGroup) break;
                if (group.Windows.Any(item => SameWindow(item, window))) continue;
                var saved = window.Copy(); group.Windows.Add(saved); added++; last = saved;
            }
            if (added == 0) { status.Text = "这些窗口都已在标签组中。"; return; }
            MarkDirty(); RefreshGroups(group.Id); RefreshGroupTabs(last);
        }
        private static bool SameWindow(SavedWindow first, SavedWindow second) =>
            string.Equals(first.ImagePath, second.ImagePath, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(first.ClassName, second.ClassName, StringComparison.Ordinal) &&
            string.Equals(first.Title, second.Title, StringComparison.Ordinal);

        private void MoveFavorite(int from, int to)
        {
            if (from < 0 || from >= working.Favorites.Count || to < 0 || to >= working.Favorites.Count || from == to) return;
            var favorite = working.Favorites[from];
            working.Favorites.RemoveAt(from); working.Favorites.Insert(to, favorite);
            MarkDirty(); RefreshFavorites(favorite.Id);
        }
        private void MoveGroup(int from, int to)
        {
            if (from < 0 || from >= working.Groups.Count || to < 0 || to >= working.Groups.Count || from == to) return;
            var group = working.Groups[from];
            working.Groups.RemoveAt(from); working.Groups.Insert(to, group);
            MarkDirty(); RefreshGroups(group.Id);
        }
        private void MoveGroupTab(int from, int to)
        {
            var group = SelectedGroup();
            if (group == null || from < 0 || from >= group.Windows.Count || to < 0 || to >= group.Windows.Count || from == to) return;
            var saved = group.Windows[from];
            group.Windows.RemoveAt(from); group.Windows.Insert(to, saved);
            int active = group.ActiveIndex;
            if (active == from) active = to;
            else if (from < active && to >= active) active--;
            else if (from > active && to <= active) active++;
            group.ActiveIndex = active;
            MarkDirty(); RefreshGroupTabs(saved);
        }
        private void RemoveGroupTabAt(int index)
        {
            var group = SelectedGroup();
            if (group == null || index < 0 || index >= group.Windows.Count) return;
            if (group.Windows.Count <= 1) { status.Text = "标签组至少保留 1 个窗口。"; return; }
            group.Windows.RemoveAt(index);
            if (group.ActiveIndex > index) group.ActiveIndex--;
            else if (group.ActiveIndex == index) group.ActiveIndex = Math.Min(index, group.Windows.Count - 1);
            MarkDirty(); RefreshGroups(group.Id); RefreshGroupTabs();
        }

        private int DeleteColumnIndexAt(Point location)
        {
            var hit = groupTabs.HitTest(location);
            if (hit.Item == null || hit.SubItem == null) return -1;
            return hit.Item.SubItems.IndexOf(hit.SubItem) == GroupTabDeleteColumn ? hit.Item.Index : -1;
        }
        private void UpdateDeleteHover(Point location)
        {
            int hover = location.X < 0 ? -1 : DeleteColumnIndexAt(location);
            if (hover == deleteHoverIndex) return;
            int previous = deleteHoverIndex; deleteHoverIndex = hover;
            if (previous >= 0 && previous < groupTabs.Items.Count) groupTabs.Invalidate(groupTabs.Items[previous].Bounds);
            if (hover >= 0 && hover < groupTabs.Items.Count) groupTabs.Invalidate(groupTabs.Items[hover].Bounds);
            groupTabs.Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
        }
        private void DrawGroupTabSubItem(object? sender, DrawListViewSubItemEventArgs e)
        {
            if (e.ColumnIndex != GroupTabDeleteColumn) { e.DrawDefault = true; return; }
            using (var brush = new SolidBrush(e.Item.Selected ? SystemColors.Highlight : groupTabs.BackColor))
                e.Graphics.FillRectangle(brush, e.Bounds);
            int size = Theme.Pixels(DeviceDpi, 16);
            var glyph = new Rectangle(e.Bounds.X + (e.Bounds.Width - size) / 2, e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size);
            ChromeGlyphs.Draw(e.Graphics, UiGlyph.Close, glyph,
                e.ItemIndex == deleteHoverIndex ? Theme.Danger : e.Item.Selected ? SystemColors.HighlightText : Theme.Muted);
        }

        private static void EnableReorder(ListView list, Action<int, int> move)
        {
            int source = -1;
            list.AllowDrop = true;
            list.ItemDrag += (_, e) =>
            {
                if (!(e.Item is ListViewItem dragged)) return;
                source = dragged.Index;
                try { list.DoDragDrop(dragged, DragDropEffects.Move); }
                finally { source = -1; list.InsertionMark.Index = -1; }
            };
            list.DragOver += (_, e) =>
            {
                if (source < 0 || !e.Data.GetDataPresent(typeof(ListViewItem))) { e.Effect = DragDropEffects.None; return; }
                e.Effect = DragDropEffects.Move;
                int target = DropTargetIndex(list, list.PointToClient(new Point(e.X, e.Y)));
                list.InsertionMark.AppearsAfterItem = target >= list.Items.Count;
                list.InsertionMark.Index = target >= list.Items.Count ? list.Items.Count - 1 : target;
            };
            list.DragLeave += (_, __) => list.InsertionMark.Index = -1;
            list.DragDrop += (_, e) =>
            {
                int from = source; source = -1; list.InsertionMark.Index = -1;
                if (from < 0) return;
                int target = DropTargetIndex(list, list.PointToClient(new Point(e.X, e.Y)));
                if (target > from) target--;
                if (target != from) move(from, target);
            };
        }
        private static int DropTargetIndex(ListView list, Point location)
        {
            var hit = list.HitTest(location);
            if (hit.Item == null)
                return list.Items.Count > 0 && location.Y >= list.Items[0].Bounds.Top ? list.Items.Count : 0;
            var bounds = hit.Item.Bounds;
            return hit.Item.Index + (location.Y > bounds.Top + bounds.Height / 2 ? 1 : 0);
        }

        private string? PickExecutable(string? previous)
        {
            using (var picker = new OpenFileDialog { Title = "选择本地程序", Filter = "Windows 程序 (*.exe)|*.exe", CheckFileExists = true,
                CheckPathExists = true, Multiselect = false, RestoreDirectory = true, DereferenceLinks = true })
            {
                if (previous != null && File.Exists(previous)) picker.FileName = previous;
                if (picker.ShowDialog(this) != DialogResult.OK) return null;
                try { ApplicationFavorite.ValidateImagePath(picker.FileName); return picker.FileName; }
                catch (InvalidDataException error) { ShowError(error); return null; }
            }
        }
        private string? AskName(string title, string value)
        {
            using (var dialog = new TextDialog(title, "名称（最多 120 字符）", value, Services))
                return dialog.ShowDialog(this) == DialogResult.OK ? TabManagementPolicy.NormalizeTitle(dialog.Value) : null;
        }
        private static string MenuText(string text)
        {
            string single = text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            var positions = StringInfo.ParseCombiningCharacters(single);
            if (positions.Length > 32) single = single.Substring(0, positions[31]) + "…";
            return single.Replace("&", "&&");
        }

        private void Commit(string? favoriteId, string? groupId)
        {
            if (!TryCommit(favoriteId, groupId) && Services) ShowError(LastCommitError!);
        }
        public bool TryCommit(string? favoriteId = null, string? groupId = null)
        {
            LastCommitError = null;
            AppLibrary accepted;
            try
            {
                working.Validate();
                if ((favoriteId != null && groupId != null) ||
                    (favoriteId != null && !working.Favorites.Any(item => item.Id == favoriteId)) ||
                    (groupId != null && !working.Groups.Any(item => item.Id == groupId)))
                    throw new InvalidDataException("请求打开的库条目不存在或请求冲突。");
                accepted = working.Copy();
                commitLibrary?.Invoke(accepted.Copy());
            }
            catch (Exception error)
            {
                LastCommitError = error;
                return false;
            }
            result = accepted; RequestedFavoriteId = favoriteId; RequestedGroupId = groupId;
            DialogResult = DialogResult.OK; Close();
            return true;
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK)
            {
                result = null; RequestedFavoriteId = null; RequestedGroupId = null;
            }
            base.OnFormClosing(e);
        }
        private void ShowError(Exception error) => MessageBox.Show(this, error.Message, "无法保存修改", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
