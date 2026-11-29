using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Wpf = System.Windows;

namespace PandaDesk;

internal static class Program
{
    public const string AppName = "Панда за столом";

    [STAThread]
    private static void Main()
    {
        using Mutex instance = new(true, @"Local\PandaDesk.Widget", out bool first);
        if (!first)
        {
            Wpf.MessageBox.Show("Виджет уже запущен. Его меню доступно по значку панды в системном трее.",
                AppName, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            using var input = new InputMonitor();
            input.Start();
            var app = new Wpf.Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.Run(new WidgetWindow(input, WidgetSettings.Load()));
        }
        catch (Win32Exception error)
        {
            Wpf.MessageBox.Show("Windows не смогла запустить отслеживание клавиатуры и мыши.\n\n" + error.Message,
                AppName, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

internal sealed class WidgetWindow : Window
{
    private const int ExtendedStyle = -20;
    private const int Transparent = 0x20;
    private const int NoActivate = 0x08000000;
    private const uint PositionFlags = 0x0010 | 0x0004;
    private const int EdgeGap = 16;
    private static readonly (WidgetCharacter Character, string Label)[] CharacterOptions =
    {
        (WidgetCharacter.RedPanda, "Рыжая панда"),
        (WidgetCharacter.HoodedChibi, "Чиби в оранжевом капюшоне"),
        (WidgetCharacter.PhotoPortrait, "Персонаж по фото"),
        (WidgetCharacter.SnowLeopard, "Снежный барс"),
        (WidgetCharacter.Yorkie, "Йорк с фото"),
    };
    private readonly InputMonitor input;
    private readonly WidgetSettings settings;
    private readonly PandaScene scene;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ContextMenuStrip trayMenu;
    private readonly Drawing.Icon trayIcon;
    private readonly ContextMenu widgetMenu = new();
    private IntPtr handle;
    private bool paused;

    public WidgetWindow(InputMonitor input, WidgetSettings settings)
    {
        this.input = input;
        this.settings = settings;
        Title = Program.AppName;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        scene = new PandaScene(input, settings.Character);
        Content = scene;
        SetSize();

        string executable = System.Reflection.Assembly.GetExecutingAssembly().Location;
        trayIcon = Drawing.Icon.ExtractAssociatedIcon(executable) ?? (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
        trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Opening += (_, args) =>
        {
            FillTrayMenu();
            args.Cancel = false;
        };
        tray = new Forms.NotifyIcon
        {
            Icon = trayIcon,
            Text = Program.AppName,
            ContextMenuStrip = trayMenu,
            Visible = true,
        };
        ContextMenu = widgetMenu;
        FillWidgetMenu();
        widgetMenu.Opened += (_, _) => FillWidgetMenu();
        tray.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                ResetPosition();
        };
        SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(this).Handle;
            ApplyClickThrough();
            Place();
        };
        MouseLeftButtonDown += OnDrag;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
    }

    private void OnDrag(object sender, MouseButtonEventArgs args)
    {
        if (args.LeftButton != MouseButtonState.Pressed || settings.ClickThrough)
            return;
        args.Handled = true;
        DragMove();
        RememberPosition();
        Place();
        settings.Save();
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs args)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (args.Reason == SessionSwitchReason.SessionLock)
                input.Dispose();
            else if (args.Reason == SessionSwitchReason.SessionUnlock && !paused)
                ResumeInput();
        }));
    }

    private void OnDisplaysChanged(object? sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(Place));

    private void ResumeInput()
    {
        try
        {
            input.Start();
        }
        catch (Win32Exception)
        {
            paused = true;
            tray.ShowBalloonTip(4500, Program.AppName, "Windows не восстановила ввод. Возобновите работу в меню виджета.",
                Forms.ToolTipIcon.Warning);
        }
    }

    private void TogglePause()
    {
        paused = !paused;
        if (paused)
            input.Dispose();
        else
            ResumeInput();
    }

    private void ToggleClickThrough()
    {
        settings.ClickThrough = !settings.ClickThrough;
        ApplyClickThrough();
        settings.Save();
        if (settings.ClickThrough)
            tray.ShowBalloonTip(4200, Program.AppName, "Клики проходят сквозь виджет. Настройку можно отключить в меню значка панды.",
                Forms.ToolTipIcon.Info);
    }

    private void ApplyClickThrough()
    {
        int style = GetWindowLong(handle, ExtendedStyle) | NoActivate;
        style = settings.ClickThrough ? style | Transparent : style & ~Transparent;
        SetWindowLong(handle, ExtendedStyle, style);
    }

    private void ResizeWidget(double scale)
    {
        RememberPosition();
        settings.Scale = scale;
        SetSize();
        Place();
        settings.Save();
    }

    private void SelectCharacter(WidgetCharacter character)
    {
        if (settings.Character == character)
            return;

        settings.Character = character;
        scene.ShowCharacter(character);
        settings.Save();
    }

    private void SetSize()
    {
        Width = PandaScene.SceneWidth * settings.Scale;
        Height = PandaScene.SceneHeight * settings.Scale;
    }

    private void ResetPosition()
    {
        settings.ClickThrough = false;
        settings.Horizontal = settings.Vertical = 1;
        settings.Screen = Forms.Screen.PrimaryScreen.DeviceName;
        ApplyClickThrough();
        Place();
        settings.Save();
    }

    private void Place()
    {
        if (handle == IntPtr.Zero)
            return;

        Forms.Screen screen = Forms.Screen.AllScreens.FirstOrDefault(display => display.DeviceName == settings.Screen)
            ?? Forms.Screen.PrimaryScreen;
        Drawing.Rectangle area = screen.WorkingArea;
        if (Forms.Screen.FromHandle(handle).DeviceName != screen.DeviceName)
            SetWindowPos(handle, IntPtr.Zero, area.Left + EdgeGap, area.Top + EdgeGap, 0, 0, PositionFlags | 0x0001);

        double dpi = Math.Max(96u, GetDpiForWindow(handle)) / 96.0;
        int width = (int)Math.Round(Width * dpi);
        int height = (int)Math.Round(Height * dpi);
        int left = area.Left + EdgeGap + (int)Math.Round(FreeSpace(area.Width, width) * settings.Horizontal);
        int top = area.Top + EdgeGap + (int)Math.Round(FreeSpace(area.Height, height) * settings.Vertical);
        SetWindowPos(handle, IntPtr.Zero, left, top, width, height, PositionFlags);
    }

    private void RememberPosition()
    {
        if (!GetWindowRect(handle, out NativeRect window))
            return;
        Forms.Screen screen = Forms.Screen.FromHandle(handle);
        Drawing.Rectangle area = screen.WorkingArea;
        settings.Screen = screen.DeviceName;
        settings.Horizontal = Fraction(window.Left - area.Left - EdgeGap, FreeSpace(area.Width, window.Right - window.Left));
        settings.Vertical = Fraction(window.Top - area.Top - EdgeGap, FreeSpace(area.Height, window.Bottom - window.Top));
    }

    private static int FreeSpace(int available, int desired) => Math.Max(0, available - desired - EdgeGap * 2);
    private static double Fraction(int moved, int available) => available == 0 ? 0 : Limits.Clamp((double)moved / available, 0, 1);

    private void FillWidgetMenu()
    {
        widgetMenu.Items.Clear();
        var characters = new MenuItem { Header = "Персонаж" };
        foreach (var option in CharacterOptions)
            AddWidgetItem(characters, option.Label, () => SelectCharacter(option.Character), settings.Character == option.Character);
        widgetMenu.Items.Add(characters);
        AddWidgetItem(widgetMenu, "Пропускать клики", ToggleClickThrough, settings.ClickThrough);
        AddWidgetItem(widgetMenu, "Пауза", TogglePause, paused);
        var size = new MenuItem { Header = "Размер" };
        AddWidgetItem(size, "Маленький", () => ResizeWidget(0.50), settings.Scale == 0.50);
        AddWidgetItem(size, "Средний", () => ResizeWidget(0.68), settings.Scale == 0.68);
        AddWidgetItem(size, "Большой", () => ResizeWidget(1.00), settings.Scale == 1.00);
        widgetMenu.Items.Add(size);
        AddWidgetItem(widgetMenu, "Вернуть в угол", ResetPosition);
        widgetMenu.Items.Add(new Separator());
        AddWidgetItem(widgetMenu, "Выход", Close);
    }

    private static void AddWidgetItem(ItemsControl parent, string name, Action action, bool? selected = null)
    {
        var item = new MenuItem { Header = name, IsCheckable = selected.HasValue, IsChecked = selected == true };
        item.Click += (_, _) => action();
        parent.Items.Add(item);
    }

    private void FillTrayMenu()
    {
        Forms.ToolStripItem[] previous = trayMenu.Items.Cast<Forms.ToolStripItem>().ToArray();
        trayMenu.Items.Clear();
        foreach (Forms.ToolStripItem item in previous)
            item.Dispose();
        var characters = new Forms.ToolStripMenuItem("Персонаж");
        foreach (var option in CharacterOptions)
            AddTrayItem(characters.DropDownItems, option.Label, () => SelectCharacter(option.Character), settings.Character == option.Character);
        trayMenu.Items.Add(characters);
        AddTrayItem(trayMenu.Items, "Пропускать клики", ToggleClickThrough, settings.ClickThrough);
        AddTrayItem(trayMenu.Items, "Пауза", TogglePause, paused);
        var size = new Forms.ToolStripMenuItem("Размер");
        AddTrayItem(size.DropDownItems, "Маленький", () => ResizeWidget(0.50), settings.Scale == 0.50);
        AddTrayItem(size.DropDownItems, "Средний", () => ResizeWidget(0.68), settings.Scale == 0.68);
        AddTrayItem(size.DropDownItems, "Большой", () => ResizeWidget(1.00), settings.Scale == 1.00);
        trayMenu.Items.Add(size);
        AddTrayItem(trayMenu.Items, "Вернуть в угол", ResetPosition);
        trayMenu.Items.Add(new Forms.ToolStripSeparator());
        AddTrayItem(trayMenu.Items, "Выход", Close);
    }

    private static void AddTrayItem(Forms.ToolStripItemCollection parent, string name, Action action, bool selected = false) =>
        parent.Add(new Forms.ToolStripMenuItem(name, null, (_, _) => action()) { Checked = selected });

    protected override void OnClosed(EventArgs args)
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged;
        tray.Dispose();
        trayMenu.Dispose();
        trayIcon.Dispose();
        base.OnClosed(args);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);
}
