using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using AppTabs.App;
using AppTabs.Core;

namespace AppTabs.Tests
{
    internal static partial class Program
    {
        private sealed class HostLibraryStore : IAppLibraryStore
        {
            public AppLibrary Value = new AppLibrary();
            public bool FailRead, FailSave;
            public int Saves;
            public AppLibrary Read() { if (FailRead) throw new IOException("bad library"); return Value.Copy(); }
            public void Save(AppLibrary value) { Saves++; if (FailSave) throw new IOException("disk"); Value = value.Copy(); }
        }
        private sealed class HostLauncher : IApplicationLauncher
        {
            public int Calls;
            public void Launch(ApplicationFavorite favorite) { Calls++; }
        }
        private static object? HostCall(MainForm form, string name, params object[] arguments) =>
            typeof(MainForm).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(form, arguments);
        private static void LibraryHostChecks()
        {
            var store = new HostLibraryStore(); var launcher = new HostLauncher(); var api = new FakeApi();
            store.Value.Favorites.Add(new ApplicationFavorite { Name = "Editor", ImagePath = @"C:\sample\Editor.exe" });
            store.Value.Groups.Add(new SavedWindowGroup { Name = "工作", ActiveIndex = 0, Windows = new List<SavedWindow>
                { new SavedWindow { ImagePath = @"C:\sample\Editor.exe", ClassName = "EditorMainWindow", Title = "文档", Mode = HostingMode.Grouped } } });
            var settings = new AppState();
            using (var ui = new MainForm(api, new RecoveryJournal(Path.Combine(testDirectory, "library-host-journal.json")),
                new StateStore(Path.Combine(testDirectory, "library-host-settings.json")), settings, false, store, launcher))
            {
                var hostHandle = ui.Handle;
                Check(ui.Controls.Find("mode", true).Length == 0 && ui.Controls.Find("settings", true).Length == 0, "toolbar removes settings and attach mode controls");
                var appMenu = (System.Windows.Forms.ContextMenuStrip)typeof(MainForm).GetField("appMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)!;
                var appItems = appMenu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().ToArray();
                Check(appItems.Length == 5 && appItems[0].Name == "miniMode" && appItems[0].Text == "Mini 模式" &&
                    !appItems[0].Checked && appItems[1].Name == "toggleToolbar" && appItems[1].Text == "隐藏工具栏" &&
                    !appItems[1].Checked && appItems[2].Text.StartsWith("设置") && appItems[3].Text.StartsWith("关于") &&
                    appItems[4].Text.StartsWith("退出并保留所有软件"),
                    "brand menu leads with mini mode, toolbar toggle, settings, about and explicit exit");
                using (var canceled = new System.Windows.Forms.ContextMenuStrip())
                {
                    canceled.Items.Add("cancelled"); canceled.Opening += (_, e) => e.Cancel = true;
                    HostCall(ui, "ShowChromeMenu", canceled, ui.Controls.Find("brand", true).Single(), null!, false);
                    Check((int)typeof(MainForm).GetField("modalDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)! == 1,
                        "cancelled menu keeps scope until close stack returns");
                    System.Windows.Forms.Application.DoEvents();
                    Check((int)typeof(MainForm).GetField("modalDepth", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)! == 0,
                        "cancelled menu opening releases delayed scope");
                }
                HostCall(ui, "RebuildLibraryMenu");
                var menu = (System.Windows.Forms.ContextMenuStrip)typeof(MainForm).GetField("groupMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)!;
                Check(menu.Items.Cast<System.Windows.Forms.ToolStripItem>().Any(i => i.Text == "Editor" && i.ToolTipText.Contains(@"C:\sample\Editor.exe")),
                    "library menu contains flat favorite launch entries");
                var libraryLabels = menu.Items.OfType<System.Windows.Forms.ToolStripLabel>().Select(i => i.Text).ToArray();
                Check(libraryLabels.SequenceEqual(new[] { "收藏（1）", "标签组（1）", "最近窗口组" }), "library menu uses counted section headings");
                Check(menu.Items.Cast<System.Windows.Forms.ToolStripItem>().Any(i => i.Text == "追加「工作（1标签）」" &&
                    i.ToolTipText.Contains("追加")), "library menu appends groups directly without nested submenus");
                Check(menu.Items.Cast<System.Windows.Forms.ToolStripItem>().Last().Text == "管理收藏与标签组…",
                    "library menu keeps management at the bottom");
                Check(menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().All(item => item.DropDownItems.Count == 0),
                    "library menu is flat without nested favorite or group submenus");
                menu.Size = menu.GetPreferredSize(Size.Empty); menu.CreateControl(); menu.PerformLayout();
                using (var bitmap = new Bitmap(menu.Width, menu.Height))
                {
                    menu.DrawToBitmap(bitmap, new Rectangle(Point.Empty, menu.Size));
                    string output = Path.Combine(ProjectRoot(), "artifacts"); Directory.CreateDirectory(output);
                    bitmap.Save(Path.Combine(output, "app-tabs-library-menu.png"));
                }
                HostCall(ui, "RestoreSnapshot", Array.Empty<SavedWindow>(), 0);
                Check(launcher.Calls == 0 && ui.Controller.Sessions.Count == 0, "reading library, empty restore and constructing menu never launches or attaches");
                HostCall(ui, "LaunchFavorite", store.Value.Favorites[0].Id);
                Check(launcher.Calls == 1 && api.Mutations == 0 && ui.Controller.Sessions.Count == 0, "explicit favorite request uses fake launcher without attaching");
                var candidate = store.Value.Copy(); candidate.Favorites[0].Name = "Changed"; store.FailSave = true;
                Throws(() => HostCall(ui, "CommitLibrary", candidate), "library failed write propagates to host");
                var published = (AppLibrary)typeof(MainForm).GetField("library", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)!;
                Check(published.Favorites[0].Name == "Editor", "failed library commit keeps published copy");
                store.FailSave = false;
                HostCall(ui, "CommitLibrary", candidate); candidate.Favorites[0].Name = "Later edit";
                published = (AppLibrary)typeof(MainForm).GetField("library", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)!;
                Check(published.Favorites[0].Name == "Changed", "committed library owns independent copy");
                var one = ui.Controller.Attach(Identity(801), ui.ContentHandle, HostingMode.Embedded, ui.ContentBounds);
                var two = ui.Controller.Attach(Identity(802), ui.ContentHandle, HostingMode.Embedded, ui.ContentBounds);
                ui.Controller.Activate(two, ui.ContentBounds, false, false);
                typeof(WindowSession).GetProperty("CloseRequestedUtc")!.SetValue(one, DateTime.UtcNow);
                var snapshot = (SavedWindowGroup)HostCall(ui, "CaptureGroup", "filtered")!;
                Check(snapshot.Windows.Count == 1 && snapshot.Windows[0].Title == two.Title && snapshot.ActiveIndex == 0, "snapshot active index uses filtered attached nonclosing list");
                HostCall(ui, "SaveGroup");
                var saved = new StateStore(Path.Combine(testDirectory, "library-host-settings.json")).Read();
                Check(saved.Group.Count == 1 && saved.ActiveIndex == 0 && settings.Group.Count == 0, "legacy snapshot saves candidate without mutating caller state");
                typeof(WindowSession).GetProperty("CloseRequestedUtc")!.SetValue(two, DateTime.UtcNow);
                snapshot = (SavedWindowGroup)HostCall(ui, "CaptureGroup", "empty")!;
                Check(snapshot.Windows.Count == 0 && snapshot.ActiveIndex == 0, "excluded active session produces normalized empty snapshot");
                using (var locked = new FileStream(Path.Combine(testDirectory, "library-host-settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
                    Throws(() => HostCall(ui, "SaveGroup"), "legacy snapshot failed atomic replacement propagates");
                var retained = (AppState)typeof(MainForm).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(ui)!;
                saved = new StateStore(Path.Combine(testDirectory, "library-host-settings.json")).Read();
                Check(retained.Group.Count == 1 && saved.Group.Count == 1, "failed legacy snapshot save preserves published and disk records");
                Check(launcher.Calls == 1, "saving both snapshot types does not launch");
            }
            store = new HostLibraryStore { FailRead = true };
            using (var ui = new MainForm(new FakeApi(), new RecoveryJournal(Path.Combine(testDirectory, "bad-library-host-journal.json")),
                new StateStore(Path.Combine(testDirectory, "bad-library-host-settings.json")), new AppState(), false, store, launcher))
            {
                Throws(() => HostCall(ui, "CommitLibrary", new AppLibrary()), "bad library blocks replacement");
                Check(store.Saves == 0, "bad library cannot be overwritten by empty fallback");
            }
        }
    }
}
