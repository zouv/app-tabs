using System;
using AppTabs.Core;

namespace AppTabs.App
{
    public static class SettingsCommit
    {
        // Disk and native hotkey registration cannot form one transaction. Compensate explicitly.
        public static void Save(AppState previous, AppState candidate, Action<AppState> save, Action<string>? applyHotkey, bool hotkeyAvailable = true)
        {
            string previousHotkey = previous.Hotkey ?? "";
            string candidateHotkey = candidate.Hotkey ?? "";
            bool changed = applyHotkey != null &&
                (!string.Equals(previousHotkey, candidateHotkey, StringComparison.Ordinal) || (!hotkeyAvailable && candidateHotkey.Length > 0));
            try
            {
                if (changed) applyHotkey!(candidateHotkey);
                save(candidate);
            }
            catch (Exception error)
            {
                if (changed)
                    try { applyHotkey!(previousHotkey); }
                    catch (Exception rollback)
                    {
                        throw new InvalidOperationException("设置未提交，全局快捷键当前不可用。\n" + error.Message + "\n恢复旧快捷键失败：" + rollback.Message,
                            new AggregateException(error, rollback));
                    }
                throw;
            }
        }
    }
}
