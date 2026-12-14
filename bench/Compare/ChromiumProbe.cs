// Chromium: native UI Automation tree versus OCR (14/12/2026). A page with known content (headings, paragraphs, a
// form, a table, a long list) is opened in Edge by the bench, covered by the user's window. Per round:
//   - UIA: NexusWindows' look (its normal route for Chromium), recall of the known strings in what it returns, and
//     whether the form controls come with their role and state;
//   - OCR: the window's pixels (PrintWindow, as the engine captures a covered window) read by Windows' own OCR, the
//     route NexusWindows uses when a tree is too thin; recall of the same strings.
// The route changes only if a measured gain shows.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusCompare;

internal static partial class ChromiumProbe
{
    static readonly string[] Known =
    [
        "Quarterly operations report", "Northern warehouse", "Shipments delayed by fog", "Invoice 4471-B", "Customer satisfaction",
        "Overtime approved for Friday", "Pallet scanner firmware", "Contact the regional manager", "Return label printed",
        "Budget line 17", "Holiday rota draft", "Forklift inspection due", "Delivery window 08:00-10:00", "Spare parts catalogue",
        "Temperature log", "Safety briefing", "Loading bay 3", "Courier name", "Tracking number", "Urgent",
        "Submit report", "Reset form", "Unit price", "Quantity", "Line total",
    ];
    static readonly string[] Items = [.. Enumerable.Range(1, 120).Select(i => $"Archive entry {i:000}")];

    public static string Page() => $$"""
        <!doctype html><html lang="en"><head><meta charset="utf-8"><title>Bench Chromium</title>
        <style>body{font-family:Segoe UI;font-size:13px;margin:16px} td,th{border:1px solid #999;padding:2px 6px}</style></head><body>
        <h1>{{Known[0]}}</h1><h2>{{Known[1]}}</h2>
        <p>{{Known[2]}}. {{Known[3]}} was sent. {{Known[4]}} is stable. {{Known[5]}}.</p>
        <p style="font-size:11px;color:#555">{{Known[6]}} - {{Known[7]}} - {{Known[8]}}</p>
        <ul><li>{{Known[9]}}</li><li>{{Known[10]}}</li><li>{{Known[11]}}</li><li>{{Known[12]}}</li></ul>
        <p>{{Known[13]}}, {{Known[14]}}, {{Known[15]}}, {{Known[16]}}.</p>
        <form><label>{{Known[17]}} <input name="courier" value=""></label> <label>{{Known[18]}} <input name="tracking" value="ZX-0042"></label>
        <label><input type="checkbox" checked> {{Known[19]}}</label> <button type="button">{{Known[20]}}</button> <button type="reset">{{Known[21]}}</button></form>
        <table><tr><th>{{Known[22]}}</th><th>{{Known[23]}}</th><th>{{Known[24]}}</th></tr><tr><td>4.20</td><td>12</td><td>50.40</td></tr></table>
        <ol>{{string.Concat(Items.Select(i => "<li>" + i + "</li>"))}}</ol>
        </body></html>
        """;

    public static async Task<JsonObject> RunAsync(Scene scene, Observer observer, McpClient nexus, string folder, int rounds, Action<string> log)
    {
        var result = new JsonObject();
        var page = Path.Combine(folder, "chromium.html");
        File.WriteAllText(page, Page());
        var edge = new[] { @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe" }.FirstOrDefault(File.Exists);
        if (edge == null) { result["error"] = "Edge is not installed here"; return result; }
        result["browser"] = FileVersionInfo.GetVersionInfo(edge).ProductVersion;
        var modes = new JsonObject();
        // Two ways the page's window may have been opened: by the user (here the bench, Edge as it starts by itself)
        // and by NexusWindows' launch (which starts a Chromium application with its accessibility forced).
        foreach (var mode in new[] { "opened-by-user", "launch" })
        {
            foreach (var p in Process.GetProcessesByName("msedge")) { try { p.Kill(true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { } }
            await Task.Delay(1500);
            if (mode == "launch")
            {
                var launched = await nexus.CallAsync("launch", new JsonObject { ["app"] = edge, ["args"] = "\"" + page + "\"" }, 120);
                log("chromium launch: " + BenchTool.Clip(launched.Text, 300));
            }
            else Process.Start(new ProcessStartInfo(edge) { ArgumentList = { "--no-first-run", "--no-default-browser-check", "--new-window", new Uri(page).AbsoluteUri }, UseShellExecute = false });
            nint window = 0;
            for (var i = 0; i < 100 && window == 0; i++) { await Task.Delay(300); window = Native.TopLevelWindows().FirstOrDefault(h => Native.IsWindowVisible(h) && Native.WindowText(h).StartsWith("Bench Chromium", StringComparison.Ordinal)); }
            if (window == 0) { modes[mode] = new JsonObject { ["error"] = "the Edge window did not open: " + string.Join(" | ", Native.TopLevelWindows().Where(Native.IsWindowVisible).Select(Native.Describe).Take(8)) }; continue; }
            log("chromium " + mode + ": " + Native.Describe(window));
            await Task.Delay(3000);
            modes[mode] = new JsonObject { ["trials"] = await TrialsAsync(scene, observer, nexus, window, folder, rounds, log) };
        }
        foreach (var p in Process.GetProcessesByName("msedge")) { try { p.Kill(true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { } }
        result["known"] = Known.Length; result["listItems"] = Items.Length;
        result["modes"] = modes;
        return result;
    }

    static async Task<JsonArray> TrialsAsync(Scene scene, Observer observer, McpClient nexus, nint window, string folder, int rounds, Action<string> log)
    {
        var trials = new JsonArray();
        for (var round = 1; round <= rounds; round++)
        {
            Native.BringOwnWindowToFront(scene.UserWindow);
            Native.SetCursorPos(scene.Park.X, scene.Park.Y);
            var trial = new JsonObject { ["round"] = round, ["covered"] = !Native.IsIconic(window) };
            observer.Begin(scene.UserWindow, scene.Park);
            var clock = Stopwatch.StartNew();
            log("chromium: look text");
            var look = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window, ["show"] = "text" }, 60);
            trial["uiaMs"] = clock.ElapsedMilliseconds;
            log("chromium: look elements");
            var full = await nexus.CallAsync("look", new JsonObject { ["window"] = (long)window, ["show"] = "elements" }, 60);
            var intrusion = observer.End();
            var uiaText = look.Text + "\n" + full.Text;
            trial["uiaKnown"] = Known.Count(k => uiaText.Contains(k, StringComparison.Ordinal));
            trial["uiaListItems"] = Items.Count(k => uiaText.Contains(k, StringComparison.Ordinal));
            trial["uiaFormControls"] = new JsonObject
            {
                ["edit"] = full.Text.Contains("edit \"" + Known[17], StringComparison.Ordinal),
                ["checkboxChecked"] = full.Text.Contains("checkbox \"" + Known[19] + "\" checked=true", StringComparison.Ordinal),
                ["button"] = full.Text.Contains("button \"" + Known[20], StringComparison.Ordinal),
            };
            trial["uiaTookAnything"] = intrusion.Any;
            clock.Restart();
            log("chromium: capture");
            var captured = Task.Run(() => Capture(window));
            var (pixels, width, height) = await captured.WaitAsync(TimeSpan.FromSeconds(20)).ContinueWith(t => t.IsCompletedSuccessfully ? t.Result : ([], 0, 0));
            log("chromium: ocr");
            var ocrText = "";
            // Windows' OCR (Windows.Media.Ocr, the engine's own) in a separate PowerShell, on the captured pixels saved as
            // a bitmap: awaited inside this STA bench process, its completion never came back (two runs, 14/12/2026).
            if (pixels.Length > 0) ocrText = Ocr(pixels, width, height, folder);
            trial["ocrMs"] = clock.ElapsedMilliseconds;
            trial["ocrKnown"] = Known.Count(k => Normalize(ocrText).Contains(Normalize(k), StringComparison.Ordinal));
            trial["ocrListItems"] = Items.Count(k => Normalize(ocrText).Contains(Normalize(k), StringComparison.Ordinal));
            trial["uiaSample"] = BenchTool.Clip(look.Text, 1500);
            trial["elementsSample"] = BenchTool.Clip(full.Text, 1500);
            trial["ocrSample"] = BenchTool.Clip(ocrText, 600);
            trial["captureDeviation"] = Deviation(window);
            trials.Add(trial);
            log($"chromium round {round}: uia {trial["uiaKnown"]}/{Known.Length} known, {trial["uiaListItems"]}/{Items.Length} items in {trial["uiaMs"]} ms; ocr {trial["ocrKnown"]}/{Known.Length}, {trial["ocrListItems"]} items in {trial["ocrMs"]} ms");
        }
        return trials;
    }

    static string Normalize(string text) => string.Join(' ', text.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));

    [LibraryImport("user32.dll")] private static partial nint GetDC(nint hwnd);
    [LibraryImport("user32.dll")] private static partial int ReleaseDC(nint hwnd, nint dc);
    [LibraryImport("user32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool PrintWindow(nint hwnd, nint dc, uint flags);
    [LibraryImport("gdi32.dll")] private static partial nint CreateCompatibleDC(nint dc);
    [LibraryImport("gdi32.dll")] private static partial nint CreateCompatibleBitmap(nint dc, int w, int h);
    [LibraryImport("gdi32.dll")] private static partial nint SelectObject(nint dc, nint o);
    [LibraryImport("gdi32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool DeleteObject(nint o);
    [LibraryImport("gdi32.dll")][return: MarshalAs(UnmanagedType.Bool)] private static partial bool DeleteDC(nint dc);
    [LibraryImport("gdi32.dll")] private static unsafe partial int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte* bits, BitmapInfo* info, uint usage);
    [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, XPels, YPels, Used, Important; public int Colors; }

    static string Ocr(byte[] pixels, int width, int height, string folder)
    {
        var bmp = Path.Combine(folder, "chromium-capture.bmp");
        using (var file = new BinaryWriter(File.Create(bmp)))
        {
            file.Write((ushort)0x4D42); file.Write(54 + pixels.Length); file.Write(0); file.Write(54);
            file.Write(40); file.Write(width); file.Write(-height); file.Write((ushort)1); file.Write((ushort)32); file.Write(0); file.Write(pixels.Length); file.Write(0); file.Write(0); file.Write(0); file.Write(0);
            file.Write(pixels);
        }
        var script = Path.Combine(folder, "ocr.ps1");
        File.WriteAllText(script, """
            param($Path)
            Add-Type -AssemblyName System.Runtime.WindowsRuntime
            $as = [System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select -First 1
            function Wait($op, $t) { $task = $as.MakeGenericMethod($t).Invoke($null, @($op)); $task.Wait(); $task.Result }
            [void][Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]; [void][Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]; [void][Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics,ContentType=WindowsRuntime]
            $f = Wait ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Path)) ([Windows.Storage.StorageFile])
            $s = Wait ($f.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
            $d = Wait ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($s)) ([Windows.Graphics.Imaging.BitmapDecoder])
            $b = Wait ($d.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
            $e = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages(); if (-not $e) { $l = [Windows.Media.Ocr.OcrEngine]::AvailableRecognizerLanguages | Select -First 1; if ($l) { $e = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage($l) } }; if (-not $e) { 'NO-OCR-LANGUAGE'; exit 3 }
            $r = Wait ($e.RecognizeAsync($b)) ([Windows.Media.Ocr.OcrResult])
            [Console]::OutputEncoding = [Text.Encoding]::UTF8; $r.Text
            """);
        using var process = Process.Start(new ProcessStartInfo("powershell.exe") { ArgumentList = { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, bmp }, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8 })!;
        var text = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(60000)) { process.Kill(true); return ""; }
        return text.Result;
    }

    // Standard deviation of the luminance of a window's PrintWindow image: about 0 for a black or empty capture.
    public static double Deviation(nint window)
    {
        var (pixels, w, h) = Capture(window);
        if (pixels.Length == 0) return -1;
        double sum = 0, sq = 0; var n = 0;
        for (var y = 0; y < h; y += Math.Max(1, h / 64))
            for (var x = 0; x < w; x += Math.Max(1, w / 64))
            {
                var i = (y * w + x) * 4; var l = 0.114 * pixels[i] + 0.587 * pixels[i + 1] + 0.299 * pixels[i + 2];
                sum += l; sq += l * l; n++;
            }
        var mean = sum / n; return Math.Round(Math.Sqrt(Math.Max(0, sq / n - mean * mean)), 2);
    }
    // The window's pixels while covered: PrintWindow with PW_RENDERFULLCONTENT, as the engine's own capture does first.
    static unsafe (byte[] Pixels, int Width, int Height) Capture(nint window)
    {
        Native.GetWindowRect(window, out var rect);
        int w = rect.Width, h = rect.Height;
        var screen = GetDC(0); var dc = CreateCompatibleDC(screen); var bitmap = CreateCompatibleBitmap(screen, w, h); var old = SelectObject(dc, bitmap);
        try
        {
            if (!PrintWindow(window, dc, 2)) return ([], 0, 0);
            var info = new BitmapInfo { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
            var pixels = new byte[w * h * 4];
            fixed (byte* p = pixels) _ = GetDIBits(dc, bitmap, 0, (uint)h, p, &info, 0);
            return (pixels, w, h);
        }
        finally { SelectObject(dc, old); DeleteObject(bitmap); DeleteDC(dc); _ = ReleaseDC(0, screen); }
    }
}
