// The two lab applications, each in its own process: a pure Win32 window (standard USER32 controls) and a WPF window.
// Same controls in both: a Name field, an Option check box, an Items list, a Validate button and a File > Action menu.
// Every event the app receives is appended to a JSON Lines log, the judge of the trial (the app, never the tool, says
// what happened). WM_APP+1 resets every control between trials. Both windows are shown without activation.
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace NexusCompare;

internal sealed class EventLog(string path)
{
    readonly object gate = new();
    readonly long start = Environment.TickCount64;

    public void Write(string name, string value = "")
    {
        var line = JsonSerializer.Serialize(new Dictionary<string, object> { ["ms"] = Environment.TickCount64 - start, ["event"] = name, ["value"] = value });
        lock (gate)
        {
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            using var writer = new StreamWriter(stream);
            writer.WriteLine(line);
        }
    }

    /// <summary>Events written after a byte offset of the log (the judge remembers the offset before each trial).</summary>
    public static List<(string Event, string Value)> ReadFrom(string path, long offset)
    {
        var events = new List<(string, string)>();
        if (!File.Exists(path)) return events;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        stream.Seek(offset, SeekOrigin.Begin);
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0) continue;
            using var document = JsonDocument.Parse(line);
            events.Add((document.RootElement.GetProperty("event").GetString() ?? "", document.RootElement.GetProperty("value").GetString() ?? ""));
        }
        return events;
    }

    public static long Length(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;
}

internal static unsafe class Win32Lab
{
    public const string Title = "Bench Win32";
    public const int NameId = 101, OptionId = 102, ItemsId = 103, ValidateId = 104, ActionId = 200;
    public static readonly string[] Items = ["Alpha", "Bravo", "Charlie"];
    const uint WsOverlappedWindow = 0x00CF0000, WsChild = 0x40000000, WsVisible = 0x10000000, WsBorder = 0x00800000, WsTabStop = 0x00010000, WsVScroll = 0x00200000;
    const uint BsAutoCheckBox = 0x3, BsPushButton = 0x0, LbsNotify = 0x1, EsAutoHScroll = 0x80;
    const uint BmGetCheck = 0xF0, BmSetCheck = 0xF1, LbAddString = 0x180, LbGetCurSel = 0x188, LbSetCurSel = 0x186, WmSetFont = 0x30, WmDestroy = 0x2;
    static EventLog? log;
    static nint main;

    public static int Run(string logPath, int x, int y)
    {
        log = new EventLog(logPath);
        var instance = Native.GetModuleHandle(0);
        fixed (char* name = "NexusCompareWin32Lab")
        {
            var windowClass = new WindowClass { Procedure = &Procedure, Instance = instance, ClassName = name, Background = 16, Cursor = Native.LoadCursor(0, 32512) };
            Native.RegisterClass(windowClass);
        }
        main = Native.CreateWindowEx(0, "NexusCompareWin32Lab", Title, WsOverlappedWindow, x, y, 360, 300, 0, 0, instance, 0);
        var font = Native.GetStockObject(17);
        nint Child(string cls, string? text, uint style, int cx, int cy, int w, int h, int id)
        {
            var hwnd = Native.CreateWindowEx(0, cls, text, WsChild | WsVisible | style, cx, cy, w, h, main, id, instance, 0);
            Native.SendMessage(hwnd, WmSetFont, font, 1);
            return hwnd;
        }
        Child("STATIC", "Name:", 0, 10, 14, 70, 20, 100);
        Child("EDIT", "", WsBorder | WsTabStop | EsAutoHScroll, 90, 10, 220, 24, NameId);
        Child("BUTTON", "Option", WsTabStop | BsAutoCheckBox, 90, 44, 120, 24, OptionId);
        Child("STATIC", "Items:", 0, 10, 80, 70, 20, 105);
        var list = Child("LISTBOX", null, WsBorder | WsTabStop | WsVScroll | LbsNotify, 90, 76, 220, 80, ItemsId);
        foreach (var item in Items)
            fixed (char* text = item) Native.SendMessage(list, LbAddString, 0, (nint)text);
        Child("BUTTON", "Validate", WsTabStop | BsPushButton, 90, 170, 120, 30, ValidateId);
        var menu = Native.CreateMenu();
        var file = Native.CreatePopupMenu();
        Native.AppendMenu(file, 0, ActionId, "Action");
        Native.AppendMenu(menu, 0x10, file, "File");
        Native.SetMenu(main, menu);
        Native.ShowWindow(main, Native.SwShowNoActivate);
        log.Write("ready", main.ToString(System.Globalization.CultureInfo.InvariantCulture));
        while (Native.GetMessage(out var message, 0, 0, 0) > 0)
        {
            Native.TranslateMessage(message);
            Native.DispatchMessage(message);
        }
        return 0;
    }

    [UnmanagedCallersOnly]
    static nint Procedure(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if (message == Native.WmCommand && log is not null)
        {
            int id = (int)(wParam & 0xFFFF), code = (int)((wParam >> 16) & 0xFFFF);
            if (id == NameId && code == 0x300) log.Write("text", Native.ControlText(Native.GetDlgItem(hwnd, NameId)));
            else if (id == OptionId && code == 0) log.Write("check", Native.SendMessage(Native.GetDlgItem(hwnd, OptionId), BmGetCheck, 0, 0) != 0 ? "on" : "off");
            else if (id == ItemsId && code == 1) log.Write("select", SelectedItem(hwnd));
            else if (id == ValidateId && code == 0) log.Write("click", "Validate");
            else if (id == ActionId && code == 0) log.Write("menu", "Action");
            return 0;
        }
        if (message == Native.WmApp + 1 && log is not null)
        {
            Native.SetWindowText(Native.GetDlgItem(hwnd, NameId), "");
            Native.SendMessage(Native.GetDlgItem(hwnd, OptionId), BmSetCheck, 0, 0);
            Native.SendMessage(Native.GetDlgItem(hwnd, ItemsId), LbSetCurSel, -1, 0);
            log.Write("reset");
            return 0;
        }
        if (message == WmDestroy) { Native.PostQuitMessage(0); return 0; }
        return Native.DefWindowProc(hwnd, message, wParam, lParam);
    }

    static string SelectedItem(nint main)
    {
        var index = (int)Native.SendMessage(Native.GetDlgItem(main, ItemsId), LbGetCurSel, 0, 0);
        return index >= 0 && index < Items.Length ? Items[index] : "";
    }

    /// <summary>State read by the judge from another process (standard controls answer cross-process).</summary>
    public static (string Name, bool Option, string Selected) ReadState(nint main) => (
        Native.ControlText(Native.GetDlgItem(main, NameId)),
        Native.SendMessage(Native.GetDlgItem(main, OptionId), BmGetCheck, 0, 0) != 0,
        SelectedItem(main));
}

internal static class WpfLab
{
    public const string Title = "Bench WPF";

    public static int Run(string logPath, int x, int y)
    {
        var log = new EventLog(logPath);
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        // A crash of the lab is written to its log, so a trial that killed the app is visible in the results.
        app.DispatcherUnhandledException += (_, e) => log.Write("crash", e.Exception.ToString());
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Write("crash", e.ExceptionObject.ToString() ?? "");
        var name = new TextBox { Width = 220, Margin = new Thickness(0, 4, 0, 4) };
        System.Windows.Automation.AutomationProperties.SetName(name, "Name");
        var option = new CheckBox { Content = "Option", Margin = new Thickness(0, 6, 0, 6) };
        var items = new ListBox { Width = 220, Height = 80, HorizontalAlignment = HorizontalAlignment.Left };
        System.Windows.Automation.AutomationProperties.SetName(items, "Items");
        foreach (var item in Win32Lab.Items) items.Items.Add(new ListBoxItem { Content = item });
        var validate = new Button { Content = "Validate", Width = 120, Margin = new Thickness(0, 10, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        var action = new MenuItem { Header = "Action" };
        var file = new MenuItem { Header = "File" };
        file.Items.Add(action);
        var menu = new Menu();
        menu.Items.Add(file);
        var form = new StackPanel { Margin = new Thickness(10) };
        form.Children.Add(new Label { Content = "Name:", Target = name });
        form.Children.Add(name);
        form.Children.Add(option);
        form.Children.Add(new Label { Content = "Items:", Target = items });
        form.Children.Add(items);
        form.Children.Add(validate);
        var dock = new DockPanel();
        DockPanel.SetDock(menu, Dock.Top);
        dock.Children.Add(menu);
        dock.Children.Add(form);
        var window = new Window { Title = Title, Width = 360, Height = 360, Left = x, Top = y, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false, Content = dock };
        var resetting = false;
        name.TextChanged += (_, _) => { if (!resetting) log.Write("text", name.Text); };
        option.Checked += (_, _) => { if (!resetting) log.Write("check", "on"); };
        option.Unchecked += (_, _) => { if (!resetting) log.Write("check", "off"); };
        items.SelectionChanged += (_, _) => { if (!resetting) log.Write("select", (items.SelectedItem as ListBoxItem)?.Content?.ToString() ?? ""); };
        validate.Click += (_, _) => log.Write("click", "Validate");
        action.Click += (_, _) => log.Write("menu", "Action");
        // Pen probe (PenProbe.cs): a double click and a context menu on the list, and how the input arrived.
        var rename = new ContextMenu();
        rename.Items.Add(new MenuItem { Header = "Rename" });
        items.ContextMenu = rename;
        items.MouseDoubleClick += (_, _) => log.Write("double", (items.SelectedItem as ListBoxItem)?.Content?.ToString() ?? "");
        items.ContextMenuOpening += (_, _) => log.Write("context", (items.SelectedItem as ListBoxItem)?.Content?.ToString() ?? "");
        items.PreviewStylusDown += (_, _) => log.Write("stylus", "down");
        items.PreviewMouseDown += (_, e) => log.Write("mouse", e.ChangedButton + (e.StylusDevice is null ? "" : " (promoted from stylus)"));
        window.Activated += (_, _) => log.Write("activated");
        window.SourceInitialized += (_, _) =>
        {
            var source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
            source.AddHook((nint hwnd, int message, nint wParam, nint lParam, ref bool handled) =>
            {
                if (message == (int)Native.WmApp + 1)
                {
                    resetting = true;
                    name.Text = "";
                    option.IsChecked = false;
                    items.SelectedIndex = -1;
                    rename.IsOpen = false;
                    resetting = false;
                    log.Write("reset");
                    handled = true;
                }
                // Virtual desktop probe (VirtualDesktopProbe.cs): the lab moves its own window to the desktop whose id
                // the bench wrote next to its log, with the documented API (only a process's own windows).
                if (message == (int)Native.WmApp + 2)
                {
                    var target = Guid.Parse(File.ReadAllText(logPath + ".desktop").Trim());
                    var hr = VirtualDesktops.Move(hwnd, target);
                    log.Write("desktop", $"0x{hr:X8}");
                    handled = true;
                }
                return 0;
            });
        };
        window.ContentRendered += (_, _) => log.Write("ready", new WindowInteropHelper(window).Handle.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return app.Run(window);
    }
}
