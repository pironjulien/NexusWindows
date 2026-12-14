// Where the WindowsAgentArena trials lose the foreground, and whether a direct route keeps it (14/12/2026). Per
// scenario, the bench sets up the app as the WAA tasks do, covers it, applies one technique itself and the observer
// records whether any window came in front; the effect is read back. Diagnostic only: the engine adopts a route only
// when it keeps the foreground and does the same thing.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows.Automation;

namespace NexusCompare;

internal static class FgProbe
{
    [DllImport("user32.dll")] static extern bool PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct ShFileOp { public nint Hwnd; public uint Func; public string From; public string To; public ushort Flags; public bool Aborted; public nint Mappings; public string? Title; }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperationW(ref ShFileOp op);
    [DllImport("user32.dll")] static extern bool SystemParametersInfoW(uint action, uint param, ref uint value, uint flags);

    static AutomationElement? Named(nint hwnd, string name, ControlType? type = null)
    {
        Condition c = new PropertyCondition(AutomationElement.NameProperty, name);
        if (type is not null) c = new AndCondition(c, new PropertyCondition(AutomationElement.ControlTypeProperty, type));
        try { return AutomationElement.FromHandle(hwnd).FindFirst(TreeScope.Descendants, c); }
        catch (ElementNotAvailableException) { return null; }
    }

    static bool Invoke(AutomationElement? e)
    {
        if (e is null) return false;
        if (e.TryGetCurrentPattern(InvokePattern.Pattern, out var p)) { ((InvokePattern)p).Invoke(); return true; }
        return false;
    }

    static void SetCutClipboard(string file)
    {
        var t = new Thread(() =>
        {
            var data = new System.Windows.DataObject();
            data.SetFileDropList([file]);
            data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes(2))); // DROPEFFECT_MOVE
            System.Windows.Clipboard.SetDataObject(data, true);
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join();
    }

    public static JsonObject Run(Scene scene, Observer observer, string work, Action<string> log)
    {
        var rows = new JsonArray();
        var cleanups = new List<Action>();
        void Clean()
        {
            foreach (var h in Native.TopLevelWindows().Where(Native.IsWindowVisible))
                if (Native.ClassName(h) == "CabinetWClass" || Native.ClassName(h) == "#32770" && WaaScene.ProcessIs(h, "explorer")) Native.PostMessage(h, Native.WmClose, 0, 0);
            WaaScene.KillProcesses("notepad");
            Thread.Sleep(700);
            foreach (var a in cleanups) a();
            cleanups.Clear();
        }
        void Trial(string scenario, string technique, Func<nint> setup, Func<nint, string> apply, Func<bool> effect)
        {
            Clean();
            string detail; bool done; Intrusion intrusion;
            try
            {
                var hwnd = setup();
                Native.SetWindowPos(hwnd, 0, 120, 60, 1100, 760, 0x0010 | 0x0004 | 0x0200);
                Thread.Sleep(500);
                Native.BringOwnWindowToFront(scene.UserWindow);
                Native.SetCursorPos(scene.Park.X, scene.Park.Y);
                Thread.Sleep(500);
                observer.Begin(scene.UserWindow, scene.Park);
                detail = apply(hwnd);
                Thread.Sleep(2500);
                intrusion = observer.End();
                done = effect();
            }
            catch (Exception e) when (e is InvalidOperationException or COMException or ElementNotAvailableException or IOException)
            {
                rows.Add(new JsonObject { ["scenario"] = scenario, ["technique"] = technique, ["error"] = e.Message });
                log($"fg probe {scenario}/{technique}: error {e.Message}");
                return;
            }
            rows.Add(new JsonObject
            {
                ["scenario"] = scenario, ["technique"] = technique, ["effect"] = done, ["tookForeground"] = intrusion.TookForeground,
                ["foregroundKept"] = intrusion.ForegroundKept, ["changes"] = new JsonArray([.. intrusion.ForegroundChanges.Select(c => (JsonNode)c)]), ["detail"] = detail,
            });
            log($"fg probe {scenario}/{technique}: effect {done}, foreground {intrusion.TookForeground} ({string.Join(" | ", intrusion.ForegroundChanges)}) {detail}");
        }

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var desktop = Path.Combine(profile, "Desktop"); var documents = Path.Combine(profile, "Documents");
        string Moved() => Path.Combine(documents, "fgprobe.txt");
        nint PasteSetup()
        {
            WaaScene.DeletePath(Moved());
            var file = Path.Combine(desktop, "fgprobe.txt"); File.WriteAllText(file, "x");
            cleanups.Add(() => { WaaScene.DeletePath(file); WaaScene.DeletePath(Moved()); });
            SetCutClipboard(file);
            return WaaScene.OpenExplorer(documents);
        }
        Trial("paste", "uia-invoke-coller", PasteSetup, h => Invoke(Named(h, WaaScene.L("Coller", "Paste"), ControlType.Button)) ? "invoked" : "no button", () => File.Exists(Moved()));
        Trial("paste", "shell-verb-paste", PasteSetup, _ =>
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            dynamic folder = ((dynamic)shell).NameSpace(documents);
            folder.Self.InvokeVerb("paste");
            return "FolderItem.InvokeVerb(paste) in the bench's process";
        }, () => File.Exists(Moved()));

        Trial("paste", "properties", PasteSetup, h =>
        {
            var e = Named(h, WaaScene.L("Coller", "Paste"), ControlType.Button);
            if (e is null) return "no button";
            var c = e.Current;
            var parent = TreeWalker.ControlViewWalker.GetParent(e);
            return $"accel '{c.AcceleratorKey}' access '{c.AccessKey}' help '{c.HelpText}' id '{c.AutomationId}' class '{c.ClassName}' framework '{c.FrameworkId}' parent id '{parent?.Current.AutomationId}' parent class '{parent?.Current.ClassName}'";
        }, () => true);
        Trial("paste", "shfileoperation-no-ui", PasteSetup, _ =>
        {
            var op = new ShFileOp { Func = 1 /* FO_MOVE */, From = Path.Combine(desktop, "fgprobe.txt") + "\0\0", To = documents + "\0\0", Flags = 0x0004 | 0x0010 | 0x0200 | 0x0400 /* SILENT | NOCONFIRMATION | NOCONFIRMMKDIR | NOERRORUI */ };
            var r = SHFileOperationW(ref op);
            return $"SHFileOperation move, result {r}";
        }, () => File.Exists(Moved()));
        nint MenuSetup() => WaaScene.OpenExplorer(documents);
        Trial("navigate", "shell-navigate2-parent", MenuSetup, h =>
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            foreach (dynamic w in ((dynamic)shell).Windows()) { if ((long)w.HWND == h) { w.Navigate2(profile); return "Navigate2(profile)"; } }
            return "window not found";
        }, () => true);
        Trial("navigate", "uia-invoke-up", MenuSetup, h =>
        {
            var e = AutomationElement.FromHandle(h).FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "upButton"));
            return Invoke(e) ? "invoked" : "no up button";
        }, () => true);
        Trial("select", "uia-select-item", () => { File.WriteAllText(Path.Combine(documents, "fgsel.txt"), "x"); cleanups.Add(() => WaaScene.DeletePath(Path.Combine(documents, "fgsel.txt"))); return WaaScene.OpenExplorer(documents); }, h =>
        {
            var e = Named(h, "fgsel.txt", ControlType.ListItem);
            if (e is not null && e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var p)) { ((SelectionItemPattern)p).Select(); return "selected"; }
            return "no item";
        }, () => true);
        Trial("cut", "uia-invoke-couper", () => { File.WriteAllText(Path.Combine(documents, "fgcut.txt"), "x"); cleanups.Add(() => WaaScene.DeletePath(Path.Combine(documents, "fgcut.txt"))); var h = WaaScene.OpenExplorer(documents);
            var e = Named(h, "fgcut.txt", ControlType.ListItem); if (e is not null && e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var p)) ((SelectionItemPattern)p).Select(); return h; },
            h => Invoke(Named(h, WaaScene.L("Couper", "Cut"), ControlType.Button)) ? "invoked" : "no button", () => true);
        Trial("overflow-menu", "uia-invoke", MenuSetup, h => Invoke(Named(h, WaaScene.L("Autres options", "See more"), ControlType.Button)) ? "invoked" : "no button",
            () => Native.TopLevelWindows().Any(w => Native.IsWindowVisible(w) && Native.ClassName(w) == "Microsoft.UI.Content.PopupWindowSiteBridge"));
        Trial("overflow-menu", "uia-expand", MenuSetup, h =>
        {
            var e = Named(h, WaaScene.L("Autres options", "See more"), ControlType.Button);
            if (e is not null && e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var p)) { ((ExpandCollapsePattern)p).Expand(); return "expanded"; }
            return "no ExpandCollapse";
        }, () => Native.TopLevelWindows().Any(w => Native.IsWindowVisible(w) && Native.ClassName(w) == "Microsoft.UI.Content.PopupWindowSiteBridge"));

        string Recycled() => Path.Combine(desktop, "fgrestore.txt");
        nint RestoreSetup()
        {
            WaaScene.EmptyRecycleBin();
            File.WriteAllText(Recycled(), "x"); WaaScene.Recycle(Recycled());
            cleanups.Add(() => { WaaScene.DeletePath(Recycled()); WaaScene.EmptyRecycleBin(); });
            return WaaScene.OpenExplorer("shell:RecycleBinFolder");
        }
        Trial("restore", "shell-verb-undelete", RestoreSetup, _ =>
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            dynamic bin = ((dynamic)shell).NameSpace(10);
            foreach (dynamic item in bin.Items()) { if (((string)item.Name).StartsWith("fgrestore", StringComparison.OrdinalIgnoreCase)) { item.InvokeVerb("undelete"); return "FolderItem.InvokeVerb(undelete)"; } }
            return "item not found";
        }, () => File.Exists(Recycled()));

        var notepadExe = @"C:\Tools\Notepad\notepad.exe";
        nint NotepadSetup()
        {
            using var p = Process.Start(new ProcessStartInfo(notepadExe) { UseShellExecute = false })!;
            var h = WaaScene.WaitWindow(w => Native.ClassName(w) == "Notepad" && Native.ProcessOf(w) == (uint)p.Id, 20000);
            Thread.Sleep(800);
            return h;
        }
        bool SaveAsOpen() => Native.TopLevelWindows().Any(w => Native.IsWindowVisible(w) && Native.ClassName(w) == "#32770" && WaaScene.ProcessIs(w, "notepad"));
        Trial("save-as", "wm-command-save", NotepadSetup, h => { PostMessageW(h, 0x0111, 3, 0); return "WM_COMMAND IDM_SAVE posted"; }, SaveAsOpen);
        Trial("save-as", "wm-command-saveas", NotepadSetup, h => { PostMessageW(h, 0x0111, 4, 0); return "WM_COMMAND IDM_SAVEAS posted"; }, SaveAsOpen);
        Clean();
        var lockTimeout = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "ForegroundLockTimeout", null);
        uint spi = 0; SystemParametersInfoW(0x2000, 0, ref spi, 0); // SPI_GETFOREGROUNDLOCKTIMEOUT
        log($"fg probe: ForegroundLockTimeout registry {lockTimeout}, SPI {spi}");
        return new JsonObject { ["rows"] = rows, ["foregroundLockTimeoutRegistry"] = lockTimeout?.ToString(), ["foregroundLockTimeoutSpi"] = spi };
    }
}
