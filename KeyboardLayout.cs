using System;
using System.Collections.Generic;
using System.Windows;
using System.Runtime.InteropServices;

namespace PandaDesk;

internal sealed class KeyboardLayout
{
    public const double Width = 312;
    public const double Height = 88;
    private const double Pitch = 13;
    private const int Extended = 0x100;
    private readonly List<DeskKey> keys = new();
    private readonly List<DeskKey> heldKeys = new();
    private readonly DeskKey?[] byScan = new DeskKey[512];
    private readonly DeskKey print;
    private readonly DeskKey pause;
    private readonly DeskKey other;

    public IReadOnlyList<DeskKey> Keys => keys;
    public DeskKey? LastKey { get; private set; }
    public double LastPress { get; private set; }

    public KeyboardLayout()
    {
        Add(0x01, 0, 0, "Esc");
        for (int i = 0; i < 12; i++)
        {
            int scan = i < 10 ? 0x3B + i : 0x57 + i - 10;
            Add(scan, 1.65 + i + i / 4 * 0.34, 0, "F" + (i + 1));
        }
        print = Add(0x137, 15.55, 0, "Prt");
        Add(0x46, 16.55, 0, "Scr");
        pause = Add(-1, 17.55, 0, "Pau");
        other = Add(-1, 20.15, 0, "•", 2.85);

        Add(0x29, 0, 1, "`");
        string[] numbers = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };
        for (int i = 0; i < numbers.Length; i++)
            Add(0x02 + i, 1 + i, 1, numbers[i]);
        Add(0x0E, 13, 1, "Back", 2);

        Add(0x0F, 0, 2, "Tab", 1.5);
        Row(0x10, 1.5, 2, "QWERTYUIOP[]");
        Add(0x2B, 13.5, 2, "\\", 1.5);

        Add(0x3A, 0, 3, "Caps", 1.75);
        Row(0x1E, 1.75, 3, "ASDFGHJKL;'");
        Add(0x1C, 12.75, 3, "Enter", 2.25);

        Add(0x2A, 0, 4, "Shift", 1.25);
        Add(0x56, 1.25, 4, "\\");
        Row(0x2C, 2.25, 4, "ZXCVBNM,./");
        Add(0x36, 12.25, 4, "Shift", 2.75);

        Add(0x1D, 0, 5, "Ctrl", 1.25);
        Add(0x15B, 1.25, 5, "◆", 1.25);
        Add(0x38, 2.5, 5, "Alt", 1.25);
        Add(0x39, 3.75, 5, "", 6.25);
        Add(0x138, 10, 5, "Alt", 1.25);
        Add(0x15C, 11.25, 5, "◆", 1.25);
        Add(0x15D, 12.5, 5, "≡", 1.25);
        Add(0x11D, 13.75, 5, "Ctrl", 1.25);

        Add(0x152, 15.55, 1, "Ins");
        Add(0x147, 16.55, 1, "Hom");
        Add(0x149, 17.55, 1, "Pg↑");
        Add(0x153, 15.55, 2, "Del");
        Add(0x14F, 16.55, 2, "End");
        Add(0x151, 17.55, 2, "Pg↓");
        Add(0x148, 16.55, 4, "↑");
        Add(0x14B, 15.55, 5, "←");
        Add(0x150, 16.55, 5, "↓");
        Add(0x14D, 17.55, 5, "→");

        Add(0x45, 19, 1, "Num");
        byScan[0x145] = byScan[0x45];
        Add(0x135, 20, 1, "/");
        Add(0x37, 21, 1, "*");
        Add(0x4A, 22, 1, "-");
        Row(0x47, 19, 2, "789");
        Add(0x4E, 22, 2, "+", height: 2);
        Row(0x4B, 19, 3, "456");
        Row(0x4F, 19, 4, "123");
        Add(0x11C, 22, 4, "↵", height: 2);
        Add(0x52, 19, 5, "0", 2);
        Add(0x53, 21, 5, ".");
    }

    public void Update(uint scan, bool extended, uint virtualKey, bool down, double now)
    {
        if (virtualKey == 0xFF)
            return;

        if (scan == 0)
        {
            uint mapped = MapVirtualKey(virtualKey, 4);
            extended = (mapped & 0xFF00) == 0xE000;
            scan = mapped & 0xFF;
        }

        int index = (int)(scan & 0xFF) | (extended ? Extended : 0);
        DeskKey key = virtualKey switch
        {
            0x13 => pause,
            0x2C => print,
            _ => byScan[index] ?? other
        };

        if (down)
        {
            LastKey = key;
            LastPress = now;
            heldKeys.Remove(key);
            heldKeys.Add(key);
        }
        else
            heldKeys.Remove(key);

        key.Pulse.Set(down, now);
    }

    public DeskKey? KeyToWatch(double now)
    {
        if (LastKey is { } last && (last.Pulse.Down || now - LastPress < 0.32 || last.Pulse.Until > now))
            return last;

        return heldKeys.Count == 0 ? null : heldKeys[heldKeys.Count - 1];
    }

    public void Clear()
    {
        foreach (DeskKey key in keys)
            key.Pulse.Clear();
        LastKey = null;
        LastPress = 0;
        heldKeys.Clear();
    }

    private void Row(int firstScan, double column, double row, string labels)
    {
        for (int i = 0; i < labels.Length; i++)
            Add(firstScan + i, column + i, row, labels[i].ToString());
    }

    private DeskKey Add(int scan, double column, double row, string label, double width = 1, double height = 1)
    {
        double rowOffset = row >= 1 ? 1 : 0;
        var bounds = new Rect(6.5 + column * Pitch, 4.5 + row * Pitch + rowOffset, width * Pitch - 2, height * Pitch - 2);
        var key = new DeskKey(bounds, label);
        keys.Add(key);
        if (scan >= 0)
            byScan[scan] = key;
        return key;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint MapVirtualKey(uint code, uint mapType);
}

internal sealed class DeskKey
{
    public Rect Bounds { get; }
    public string Label { get; }
    public Pulse Pulse { get; } = new();

    public DeskKey(Rect bounds, string label)
    {
        Bounds = bounds;
        Label = label;
    }
}
