using System;
using System.Collections.Generic;
using System.Linq;

namespace AppTabs.Core
{
    [Flags]
    public enum HotkeyModifiers
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8
    }

    /// <summary>Persisted global hotkey (for example <c>Ctrl+Alt+Space</c>).
    /// Parsing and formatting share one definition so the capture field and
    /// RegisterHotKey always agree on modifiers and the virtual key.</summary>
    public sealed class HotkeyDefinition
    {
        private HotkeyDefinition(int virtualKey, HotkeyModifiers modifiers, string keyName)
        {
            VirtualKey = virtualKey; Modifiers = modifiers; KeyName = keyName;
        }
        public static HotkeyDefinition None { get; } = new HotkeyDefinition(0, HotkeyModifiers.None, "");
        public int VirtualKey { get; }
        public HotkeyModifiers Modifiers { get; }
        public string KeyName { get; }
        public bool IsValid => VirtualKey != 0 && KeyName.Length > 0 && Modifiers != HotkeyModifiers.None;

        public override string ToString()
        {
            if (!IsValid) return "";
            var parts = new List<string>(5);
            if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
            if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
            if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
            if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
            parts.Add(KeyName);
            return string.Join("+", parts);
        }

        public static HotkeyDefinition Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return None;
            var tokens = text!.Split('+')
                .Select(token => token.Trim())
                .Where(token => token.Length > 0)
                .ToArray();
            if (tokens.Length < 2) return None;
            var modifiers = HotkeyModifiers.None;
            for (int index = 0; index < tokens.Length - 1; index++)
            {
                switch (tokens[index].ToLowerInvariant())
                {
                    case "ctrl": case "control": modifiers |= HotkeyModifiers.Control; break;
                    case "alt": modifiers |= HotkeyModifiers.Alt; break;
                    case "shift": modifiers |= HotkeyModifiers.Shift; break;
                    case "win": case "windows": modifiers |= HotkeyModifiers.Win; break;
                    default: return None;
                }
            }
            return FromKey(ResolveVirtualKey(tokens[tokens.Length - 1]), modifiers);
        }

        public static HotkeyDefinition FromKey(int virtualKey, HotkeyModifiers modifiers) =>
            new HotkeyDefinition(virtualKey, modifiers, NameByVirtualKey.TryGetValue(virtualKey, out var name) ? name : "");

        private static int ResolveVirtualKey(string keyName) =>
            VirtualKeyByName.TryGetValue(keyName, out int key) ? key : 0;

        private static readonly Dictionary<string, int> VirtualKeyByName = BuildVirtualKeyMap();
        private static readonly Dictionary<int, string> NameByVirtualKey =
            VirtualKeyByName.ToDictionary(pair => pair.Value, pair => pair.Key);
        private static Dictionary<string, int> BuildVirtualKeyMap()
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (char ch = 'A'; ch <= 'Z'; ch++) map[ch.ToString()] = ch;
            for (char ch = '0'; ch <= '9'; ch++) map[ch.ToString()] = ch;
            for (int index = 1; index <= 12; index++) map["F" + index] = 0x70 + index - 1;
            map["Space"] = 0x20;
            return map;
        }
    }
}
