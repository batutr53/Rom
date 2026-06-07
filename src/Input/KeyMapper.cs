using BabeMacro.Input.Native;

namespace BabeMacro.Input;

internal static class KeyMapper
{
    private static readonly Dictionary<string, int> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cancel"] = 0x03,
        ["Space"] = 0x20,
        ["Enter"] = 0x0D,
        ["Return"] = 0x0D,
        ["Tab"] = 0x09,
        ["Escape"] = 0x1B,
        ["Esc"] = 0x1B,
        ["Shift"] = 0x10,
        ["Control"] = 0x11,
        ["Ctrl"] = 0x11,
        ["Alt"] = 0x12,
        ["Backspace"] = 0x08,
        ["Delete"] = 0x2E,
        ["Insert"] = 0x2D,
        ["Home"] = 0x24,
        ["End"] = 0x23,
        ["PageUp"] = 0x21,
        ["PageDown"] = 0x22,
        ["PgDn"] = 0x22,
        ["Left"] = 0x25,
        ["Up"] = 0x26,
        ["Right"] = 0x27,
        ["Down"] = 0x28,
        ["PrintScreen"] = 0x2C,
        ["PrtSc"] = 0x2C,
        ["Snapshot"] = 0x2C,
        ["ScrollLock"] = 0x91,
        ["Pause"] = 0x13,
        ["CapsLock"] = 0x14,
        ["NumLock"] = 0x90,
        ["Numpad0"] = 0x60,
        ["Numpad1"] = 0x61,
        ["Numpad2"] = 0x62,
        ["Numpad3"] = 0x63,
        ["Numpad4"] = 0x64,
        ["Numpad5"] = 0x65,
        ["Numpad6"] = 0x66,
        ["Numpad7"] = 0x67,
        ["Numpad8"] = 0x68,
        ["Numpad9"] = 0x69,
        ["Num0"] = 0x60,
        ["Num1"] = 0x61,
        ["Num2"] = 0x62,
        ["Num3"] = 0x63,
        ["Num4"] = 0x64,
        ["Num5"] = 0x65,
        ["Num6"] = 0x66,
        ["Num7"] = 0x67,
        ["Num8"] = 0x68,
        ["Num9"] = 0x69,
        ["Multiply"] = 0x6A,
        ["Add"] = 0x6B,
        ["Separator"] = 0x6C,
        ["Subtract"] = 0x6D,
        ["Decimal"] = 0x6E,
        ["Divide"] = 0x6F,
        ["Oem1"] = 0xBA,
        ["OemPlus"] = 0xBB,
        ["OemComma"] = 0xBC,
        ["OemMinus"] = 0xBD,
        ["OemPeriod"] = 0xBE,
        ["Oem2"] = 0xBF,
        ["Oem3"] = 0xC0,
        ["Oem4"] = 0xDB,
        ["Oem5"] = 0xDC,
        ["Oem6"] = 0xDD,
        ["Oem7"] = 0xDE,
        [";"] = 0xBA,
        ["="] = 0xBB,
        [","] = 0xBC,
        ["-"] = 0xBD,
        ["."] = 0xBE,
        ["/"] = 0xBF,
        ["`"] = 0xC0,
        ["["] = 0xDB,
        ["\\"] = 0xDC,
        ["]"] = 0xDD,
        ["'"] = 0xDE
    };

    public static bool TryMap(string key, out int virtualKey)
    {
        virtualKey = 0;
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var normalized = key.Trim();
        if (normalized.Length == 1)
        {
            var ch = char.ToUpperInvariant(normalized[0]);
            if (ch is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                virtualKey = ch;
                return true;
            }
        }

        if (normalized.StartsWith("F", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(normalized[1..], out var functionIndex)
            && functionIndex is >= 1 and <= 24)
        {
            virtualKey = 0x70 + functionIndex - 1;
            return true;
        }

        if (NamedKeys.TryGetValue(normalized, out virtualKey))
        {
            return true;
        }

        if (normalized.Length == 1)
        {
            var mapped = NativeMethods.VkKeyScan(normalized[0]);
            if (mapped != -1)
            {
                virtualKey = mapped & 0xFF;
                return virtualKey > 0;
            }
        }

        return false;
    }
}
