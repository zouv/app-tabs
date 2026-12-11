using System;
using System.Collections.Generic;
using System.IO;
using AppTabs.App;
using AppTabs.Core;

namespace AppTabs.Tests
{
    internal static partial class Program
    {
        private static void SettingsChecks()
        {
            var previous = new AppState { Hotkey = "Ctrl+Alt+Space", Preference = AttachPreference.Auto };
            var candidate = previous.Copy(); candidate.Hotkey = "Ctrl+Alt+A"; candidate.Preference = AttachPreference.Grouped;
            var events = new List<string>();
            SettingsCommit.Save(previous, candidate, _ => events.Add("save"), choice => events.Add("key" + choice));
            Check(string.Join(",", events) == "keyCtrl+Alt+A,save" && previous.Preference == AttachPreference.Auto, "settings commit publishes only after caller saves");
            events.Clear();
            Throws(() => SettingsCommit.Save(previous, candidate, _ => { events.Add("save"); throw new IOException("disk"); }, choice => events.Add("key" + choice)), "settings disk failure propagates");
            Check(string.Join(",", events) == "keyCtrl+Alt+A,save,keyCtrl+Alt+Space", "settings disk failure restores old hotkey");
            events.Clear();
            Throws(() => SettingsCommit.Save(previous, candidate, _ => events.Add("save"),
                choice => { events.Add("key" + choice); if (choice == "Ctrl+Alt+A") throw new Exception("occupied"); }), "settings new key failure propagates");
            Check(string.Join(",", events) == "keyCtrl+Alt+A,keyCtrl+Alt+Space", "registration failure restores key without saving");
            string message = "";
            try { SettingsCommit.Save(previous, candidate, _ => throw new IOException("disk"), _ => throw new Exception("keys unavailable")); }
            catch (InvalidOperationException error) { message = error.Message; }
            Check(message.Contains("当前不可用") && message.Contains("设置未提交"), "settings rollback failure reports unavailable hotkey honestly");
            candidate.Hotkey = previous.Hotkey; events.Clear();
            SettingsCommit.Save(previous, candidate, _ => events.Add("save"), _ => events.Add("key"));
            Check(string.Join(",", events) == "save", "unchanged hotkey is not unregistered");
            events.Clear();
            SettingsCommit.Save(previous, candidate, _ => events.Add("save"), choice => events.Add("key" + choice), false);
            Check(string.Join(",", events) == "keyCtrl+Alt+Space,save", "unchanged but unavailable hotkey retries registration");
            candidate.Hotkey = ""; previous.Hotkey = ""; events.Clear();
            SettingsCommit.Save(previous, candidate, _ => events.Add("save"), _ => events.Add("key"), false);
            Check(string.Join(",", events) == "save", "disabled hotkey needs no retry registration");
        }
    }
}
