using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace PandaDesk;

internal sealed class InputMonitor : IDisposable
{
    private const int KeyboardHook = 13;
    private const int MouseHook = 14;
    private readonly HookCallback keyboardCallback;
    private readonly HookCallback mouseCallback;
    private IntPtr keyboardHandle;
    private IntPtr mouseHandle;
    private Point previousPointer;

    public static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    public KeyboardLayout Keyboard { get; } = new();
    public Pulse Left { get; } = new();
    public Pulse Middle { get; } = new();
    public Pulse Right { get; } = new();
    public Point Pointer { get; private set; }
    public Vector Movement { get; private set; }
    public Vector Scroll { get; private set; }
    public double ScrollUntil { get; private set; }
    public bool Running => keyboardHandle != IntPtr.Zero;

    public InputMonitor()
    {
        keyboardCallback = ReadKeyboard;
        mouseCallback = ReadMouse;
        SyncPointer();
    }

    public void Start()
    {
        if (Running)
            return;

        SyncPointer();
        IntPtr module = GetModuleHandle(null);
        keyboardHandle = SetWindowsHookEx(KeyboardHook, keyboardCallback, module, 0);
        if (keyboardHandle == IntPtr.Zero)
            throw new Win32Exception();

        mouseHandle = SetWindowsHookEx(MouseHook, mouseCallback, module, 0);
        if (mouseHandle == IntPtr.Zero)
        {
            var error = new Win32Exception();
            Dispose();
            throw error;
        }
    }

    public void Dispose()
    {
        if (keyboardHandle != IntPtr.Zero)
            UnhookWindowsHookEx(keyboardHandle);
        if (mouseHandle != IntPtr.Zero)
            UnhookWindowsHookEx(mouseHandle);

        keyboardHandle = mouseHandle = IntPtr.Zero;
        Keyboard.Clear();
        Left.Clear();
        Middle.Clear();
        Right.Clear();
        Movement = Scroll = default;
        ScrollUntil = 0;
    }

    public Vector TakeMovement()
    {
        Vector movement = Movement;
        Movement = default;
        return movement;
    }

    private void SyncPointer()
    {
        if (GetCursorPos(out NativePoint point))
            Pointer = previousPointer = new Point(point.X, point.Y);
    }

    private IntPtr ReadKeyboard(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0)
        {
            int kind = message.ToInt32();
            bool down = kind == 0x0100 || kind == 0x0104;
            bool up = kind == 0x0101 || kind == 0x0105;
            if (down || up)
            {
                var key = Marshal.PtrToStructure<NativeKey>(data);
                Keyboard.Update(key.ScanCode, (key.Flags & 1) != 0, key.VirtualKey, down, Now);
            }
        }

        return CallNextHookEx(IntPtr.Zero, code, message, data);
    }

    private IntPtr ReadMouse(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0)
        {
            var mouse = Marshal.PtrToStructure<NativeMouse>(data);
            Pointer = new Point(mouse.Point.X, mouse.Point.Y);
            Movement += Pointer - previousPointer;
            previousPointer = Pointer;

            double now = Now;
            switch (message.ToInt32())
            {
                case 0x0201: Left.Set(true, now); break;
                case 0x0202: Left.Set(false, now); break;
                case 0x0204: Right.Set(true, now); break;
                case 0x0205: Right.Set(false, now); break;
                case 0x0207: Middle.Set(true, now); break;
                case 0x0208: Middle.Set(false, now); break;
                case 0x020A:
                    Scroll = new Vector(0, Math.Sign(unchecked((short)(mouse.MouseData >> 16))));
                    ScrollUntil = now + 0.20;
                    break;
                case 0x020E:
                    Scroll = new Vector(Math.Sign(unchecked((short)(mouse.MouseData >> 16))), 0);
                    ScrollUntil = now + 0.20;
                    break;
            }
        }

        return CallNextHookEx(IntPtr.Zero, code, message, data);
    }

    private delegate IntPtr HookCallback(int code, IntPtr message, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeKey
    {
        public uint VirtualKey, ScanCode, Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMouse
    {
        public NativePoint Point;
        public uint MouseData, Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? module);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int id, HookCallback callback, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr handle, int code, IntPtr message, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);
}

internal sealed class Pulse
{
    public bool Down { get; private set; }
    public double Until { get; private set; }

    public void Set(bool down, double now)
    {
        Down = down;
        Until = now + (down ? 0.20 : 0.15);
    }

    public double Brightness(double now) => Down ? 1 : Limits.Clamp((Until - now) / 0.12, 0, 1);

    public void Clear()
    {
        Down = false;
        Until = 0;
    }
}

internal static class Limits
{
    public static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));
}
