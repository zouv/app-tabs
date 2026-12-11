using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AppTabs.Core;

namespace AppTabs.App
{
    public sealed partial class MainForm
    {
        private readonly IAppLibraryStore libraryStore;
        private readonly IApplicationLauncher applicationLauncher;
        private AppLibrary library = new AppLibrary();
        private string libraryError = "";

        private void ReadLibrary()
        {
            try { library = libraryStore.Read(); library.Validate(); }
            catch (Exception error) { libraryError = "标签组 / 收藏读取失败，原文件保留且禁止覆盖：" + error.Message; }
        }
        private void CommitLibrary(AppLibrary candidate)
        {
            if (libraryError.Length != 0) throw new InvalidOperationException(libraryError);
            candidate.Validate(); libraryStore.Save(candidate); library = candidate.Copy();
        }
        private SavedWindow ToSavedWindow(WindowSession session) => new SavedWindow
        {
            ImagePath = session.Identity.ImagePath, ClassName = session.Identity.ClassName,
            Title = session.Title, CustomTitle = session.CustomTitle, Mode = session.Snapshot.Mode
        };
        private IReadOnlyList<SavedWindow> SnapshotOpenWindows() => controller.Sessions
            .Where(session => session.State == SessionState.Attached && session.CloseRequestedUtc == null)
            .Select(ToSavedWindow).ToArray();
        private SavedWindowGroup CaptureGroup(string name)
        {
            var sessions = controller.Sessions.Where(s => s.State == SessionState.Attached && s.CloseRequestedUtc == null).ToArray();
            return new SavedWindowGroup
            {
                Name = name, ActiveIndex = Math.Max(0, Array.IndexOf(sessions, controller.Active)),
                Windows = sessions.Select(ToSavedWindow).ToList()
            };
        }
        private void RestoreSnapshot(IReadOnlyList<SavedWindow> savedWindows, int activeIndex)
        {
            if (modalDepth != 0 || exiting || savedWindows.Count == 0) return;
            var candidates = NativeWindowApi.DiscoverWindows(controller.Sessions.Select(s => s.Identity.Handle)).ToList();
            var errors = new List<string>(); WindowSession? active = null;
            for (int index = 0; index < savedWindows.Count; index++)
            {
                var saved = savedWindows[index];
                var identity = GroupMatching.Match(saved, candidates);
                if (identity == null) { errors.Add(saved.Title + "：没有唯一匹配的已打开窗口，请使用“加入窗口”。"); continue; }
                // Never reuse a candidate after a failed attach with an unresolved recovery record.
                candidates.Remove(identity);
                try
                {
                    var session = JoinWindow(identity, saved.Mode == HostingMode.Grouped ? AttachPreference.Grouped : AttachPreference.Auto);
                    if (saved.CustomTitle != null) controller.RenameTab(session, saved.CustomTitle);
                    if (index == activeIndex) active = session;
                }
                catch (Exception error) { errors.Add(saved.Title + "：" + error.Message); }
            }
            if (active != null) Select(active); RefreshUi();
            if (errors.Count > 0) ShowErrors(string.Join("\n", errors));
            else SetStatus("窗口组已恢复；仅加入已有窗口，未启动软件。");
        }
        private static string MenuText(string text)
        {
            string single = text.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
            var positions = StringInfo.ParseCombiningCharacters(single);
            if (positions.Length > 32) single = single.Substring(0, positions[31]) + "…";
            return single.Replace("&", "&&");
        }
        private void RebuildLibraryMenu()
        {
            // Keep the legacy menu items owned by MainForm; dispose only generated entries.
            groupMenu.Items.Remove(saveGroup); groupMenu.Items.Remove(restoreGroup);
            foreach (ToolStripItem item in groupMenu.Items.Cast<ToolStripItem>().ToArray()) item.Dispose();
            groupMenu.Items.Clear();
            bool writable = libraryError.Length == 0;
            var active = controller.Active;
            var favoriteCurrent = groupMenu.Items.Add("收藏当前应用…", null, (_, __) => Queue(FavoriteActiveApplication));
            favoriteCurrent.Enabled = writable && active != null && active.State == SessionState.Attached && active.CloseRequestedUtc == null;
            favoriteCurrent.ToolTipText = "将当前标签的应用路径保存到收藏；不会启动或接管窗口。";
            var favoriteOther = groupMenu.Items.Add("收藏其他应用…", null, (_, __) => Queue(AddFavorite));
            favoriteOther.Enabled = writable;
            favoriteOther.ToolTipText = "选择本地 .exe 保存到收藏；不会立即启动。";
            var saveNamed = groupMenu.Items.Add("保存当前标签组…", null, (_, __) => Queue(SaveNamedGroup));
            saveNamed.Enabled = writable && controller.Sessions.Any(s => s.State == SessionState.Attached && s.CloseRequestedUtc == null);
            saveNamed.ToolTipText = "为当前标签集合命名，保存窗口身份、顺序与标签名称；不会覆盖最近窗口组。";
            groupMenu.Items.Add(new ToolStripSeparator());

            groupMenu.Items.Add(new ToolStripLabel("收藏（" + library.Favorites.Count + "）") { ForeColor = Theme.Muted });
            if (library.Favorites.Count == 0)
                groupMenu.Items.Add(new ToolStripMenuItem("暂无收藏应用") { Enabled = false });
            foreach (var favorite in library.Favorites)
            {
                string id = favorite.Id;
                var item = new ToolStripMenuItem(MenuText(favorite.Name))
                {
                    ToolTipText = favorite.Name + "\n" + favorite.ImagePath,
                    Enabled = writable
                };
                item.Click += (_, __) => Queue(() => LaunchFavorite(id));
                groupMenu.Items.Add(item);
            }
            groupMenu.Items.Add(new ToolStripSeparator());

            groupMenu.Items.Add(new ToolStripLabel("标签组（" + library.Groups.Count + "）") { ForeColor = Theme.Muted });
            if (library.Groups.Count == 0)
                groupMenu.Items.Add(new ToolStripMenuItem("暂无标签组") { Enabled = false });
            foreach (var group in library.Groups)
            {
                string id = group.Id;
                bool canAppend = group.Windows.Count > 0 && controller.Sessions.Count + group.Windows.Count <= 100;
                var item = new ToolStripMenuItem("追加「" + MenuText(group.Name) + "（" + group.Windows.Count + "标签）」")
                {
                    ToolTipText = "追加打开标签组：" + group.Name + "\n将 " + group.Windows.Count + " 个保存的窗口追加为标签，不替换当前标签。",
                    Enabled = writable && canAppend
                };
                item.Click += (_, __) => Queue(() => OpenNamedGroup(id));
                groupMenu.Items.Add(item);
            }
            groupMenu.Items.Add(new ToolStripSeparator());

            groupMenu.Items.Add(new ToolStripLabel("最近窗口组") { ForeColor = Theme.Muted });
            saveGroup.Text = "保存当前窗口组…";
            saveGroup.ToolTipText = "保存当前标签快照到设置中的单窗口组；与命名标签组互不影响。";
            saveGroup.Enabled = controller.Sessions.Count > 0;
            restoreGroup.Text = state.Group.Count > 0 ? "追加最近窗口组（" + state.Group.Count + "窗口）" : "恢复最近窗口组";
            restoreGroup.ToolTipText = "将最近窗口组的快照追加为标签；只匹配已打开窗口，不启动软件。";
            restoreGroup.Enabled = state.Group.Count > 0;
            groupMenu.Items.Add(saveGroup); groupMenu.Items.Add(restoreGroup);
            groupMenu.Items.Add(new ToolStripSeparator());

            var manage = groupMenu.Items.Add("管理收藏与标签组…", null, (_, __) => Queue(ManageLibrary));
            manage.Enabled = writable;
            manage.ToolTipText = "集中启动 / 重命名 / 删除收藏，编辑标签组窗口与别名；不会关闭已打开的标签。";
            if (!writable) groupMenu.Items.Add(new ToolStripLabel("应用库不可写：请备份并修复 library.json 后重启") { ForeColor = Theme.Muted });
        }
        private void SaveNamedGroup()
        {
            using (var dialog = new TextDialog("保存当前标签组", "保存当前窗口快照；打开时只匹配已打开窗口。", "我的标签组", services))
            {
                if (RunModal(() => dialog.ShowDialog(this)) != DialogResult.OK) return;
                string name = TabManagementPolicy.NormalizeTitle(dialog.Value);
                var candidate = library.Copy();
                var existing = candidate.Groups.FirstOrDefault(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
                if (existing != null && RunModal(() => MessageBox.Show(this, "覆盖标签组“" + existing.Name + "”？", "保存当前标签组",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Question)) != DialogResult.OK) return;
                var group = CaptureGroup(name);
                if (group.Windows.Count == 0) throw new InvalidOperationException("没有可保存的已附着窗口。");
                if (existing != null) { group.Id = existing.Id; candidate.Groups[candidate.Groups.IndexOf(existing)] = group; }
                else candidate.Groups.Add(group);
                CommitLibrary(candidate); SetStatus("标签组已保存：" + name);
            }
        }
        private void FavoriteActiveApplication()
        {
            var active = controller.Active;
            if (active == null || active.State != SessionState.Attached || active.CloseRequestedUtc != null)
            { SetStatus("当前没有可收藏的活动标签。"); return; }
            string path = active.Identity.ImagePath;
            try { ApplicationFavorite.ValidateImagePath(path); }
            catch (Exception error) { throw new InvalidOperationException("当前标签的应用路径不能收藏：" + error.Message); }
            string suggested = string.IsNullOrWhiteSpace(active.DisplayTitle) ? Path.GetFileNameWithoutExtension(path) : active.DisplayTitle;
            using (var dialog = new TextDialog("收藏当前应用", "名称（最多 120 字符）", suggested, services))
            {
                if (RunModal(() => dialog.ShowDialog(this)) != DialogResult.OK) return;
                string name = TabManagementPolicy.NormalizeTitle(dialog.Value);
                var candidate = library.Copy();
                var existing = candidate.Favorites.FirstOrDefault(f => string.Equals(f.ImagePath, path, StringComparison.OrdinalIgnoreCase));
                if (existing != null) existing.Name = name;
                else candidate.Favorites.Add(new ApplicationFavorite { Name = name, ImagePath = path });
                CommitLibrary(candidate); SetStatus("已收藏：" + name);
            }
        }
        private void AddFavorite()
        {
            using (var picker = new OpenFileDialog { Title = "收藏其他应用", Filter = "应用程序 (*.exe)|*.exe", CheckFileExists = true, Multiselect = false })
            {
                if (RunModal(() => picker.ShowDialog(this)) != DialogResult.OK) return;
                using (var dialog = new TextDialog("收藏应用", "仅明确点击收藏时启动，不会自动挂载。", Path.GetFileNameWithoutExtension(picker.FileName), services))
                {
                    if (RunModal(() => dialog.ShowDialog(this)) != DialogResult.OK) return;
                    string name = TabManagementPolicy.NormalizeTitle(dialog.Value);
                    var candidate = library.Copy();
                    var existing = candidate.Favorites.FirstOrDefault(f => string.Equals(f.ImagePath, picker.FileName, StringComparison.OrdinalIgnoreCase));
                    if (existing != null) existing.Name = name;
                    else candidate.Favorites.Add(new ApplicationFavorite { Name = name, ImagePath = picker.FileName });
                    CommitLibrary(candidate); SetStatus("应用已收藏；点击收藏后启动。");
                }
            }
        }
        private void ManageLibrary()
        {
            if (libraryError.Length != 0) throw new InvalidOperationException(libraryError);
            using (var dialog = new LibraryManagerDialog(library, services, CommitLibrary, SnapshotOpenWindows()))
            {
                if (RunModal(() => dialog.ShowDialog(this)) != DialogResult.OK || dialog.Result == null) return;
                if (dialog.RequestedFavoriteId != null) LaunchFavorite(dialog.RequestedFavoriteId);
                else if (dialog.RequestedGroupId != null) OpenNamedGroup(dialog.RequestedGroupId);
                else SetStatus("收藏与标签组已保存。");
            }
        }
        private void OpenNamedGroup(string id)
        {
            var group = library.Groups.Single(g => g.Id == id);
            RestoreSnapshot(group.Windows, group.ActiveIndex);
        }
        private void LaunchFavorite(string id)
        {
            if (modalDepth != 0 || exiting) return;
            applicationLauncher.Launch(library.Favorites.Single(f => f.Id == id).Copy());
            SetStatus("已发送应用启动请求；未自动挂载，请使用“加入窗口”。");
        }
    }
}
