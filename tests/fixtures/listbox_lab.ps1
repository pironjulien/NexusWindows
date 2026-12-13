# ListBox windows of the list selection and scroll tests (#14), Windows PowerShell 5.1: a classic Win32 LISTBOX in a
# plain Win32 window, a WinForms ListBox and a virtualized WPF ListBox, 60 items "Item 0" to "Item 59" each. Shown
# off-screen at the bottom of the Z order, never activated. Prints
# {"ready":true,"win32":<hwnd>,"winforms":<hwnd>,"wpf":<hwnd>} then one {"event":"<kind>-select","selected":<index>} line
# for each selection change the application itself is told about (LBN_SELCHANGE, SelectedIndexChanged, SelectionChanged).
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Windows.Forms
Add-Type -ReferencedAssemblies System.Windows.Forms -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Fixture
{
    public static class Report
    {
        static readonly object gate = new object();
        public static void Line(string text) { lock (gate) { Console.WriteLine(text); Console.Out.Flush(); } }
        public static void Selected(string kind, int index) { Line("{\"event\":\"" + kind + "-select\",\"selected\":" + index + "}"); }
    }

    // Plain Win32 window owning a classic LISTBOX (LBS_NOTIFY): LBN_SELCHANGE reaches its window procedure.
    public sealed class Win32Lab : NativeWindow
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateWindowExW(int ex, string cls, string title, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, string lparam);
        [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        public IntPtr List;
        public Win32Lab()
        {
            var parameters = new CreateParams { Caption = "NexusWindows Win32 ListBox test", X = -32000, Y = -32000, Width = 300, Height = 300,
                Style = 0x00CF0000 /* WS_OVERLAPPEDWINDOW */ };
            CreateHandle(parameters);
            List = CreateWindowExW(0x200, "LISTBOX", "", 0x50000000 | 0x00200000 | 0x00800000 | 0x1 /* CHILD, VISIBLE, VSCROLL, BORDER, LBS_NOTIFY */,
                10, 10, 260, 200, Handle, new IntPtr(101), IntPtr.Zero, IntPtr.Zero);
            for (var i = 0; i < 60; i++) SendMessageW(List, 0x0180 /* LB_ADDSTRING */, IntPtr.Zero, "Item " + i);
            ShowWindow(Handle, 4 /* SW_SHOWNOACTIVATE */);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0111 /* WM_COMMAND */ && m.LParam == List && ((m.WParam.ToInt64() >> 16) & 0xFFFF) == 1 /* LBN_SELCHANGE */)
                Report.Selected("win32", SendMessageW(List, 0x0188 /* LB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero).ToInt32());
            base.WndProc(ref m);
        }
    }

    public sealed class FormsLab : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        public FormsLab()
        {
            Text = "NexusWindows WinForms ListBox test"; StartPosition = FormStartPosition.Manual; Left = -32000; Top = -32000; Width = 300; Height = 300;
            var list = new ListBox { Name = "formsList", Left = 10, Top = 10, Width = 260, Height = 200 };
            for (var i = 0; i < 60; i++) list.Items.Add("Item " + i);
            list.SelectedIndexChanged += delegate { Report.Selected("winforms", list.SelectedIndex); };
            Controls.Add(list);
        }
    }
}
'@
Add-Type -Namespace Fixture -Name Z -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);'
function Send-Bottom([IntPtr]$handle) { [void][Fixture.Z]::SetWindowPos($handle, [IntPtr]1, 0, 0, 0, 0, 0x13) } # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE

$win32 = New-Object Fixture.Win32Lab
$forms = New-Object Fixture.FormsLab
$forms.Show()
[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="NexusWindows WPF ListBox test" Width="300" Height="300" ShowActivated="False" WindowStartupLocation="Manual">
  <ListBox x:Name="wpfList" AutomationProperties.AutomationId="wpfList" Height="200" VirtualizingStackPanel.IsVirtualizing="True"/>
</Window>
'@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$window.Left = -32000; $window.Top = -32000
$list = $window.FindName('wpfList')
0..59 | ForEach-Object { [void]$list.Items.Add((New-Object System.Windows.Controls.ListBoxItem -Property @{ Content = "Item $_" })) }
$list.Add_SelectionChanged({ [Fixture.Report]::Selected('wpf', $list.SelectedIndex) })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    Send-Bottom $h; Send-Bottom $win32.Handle; Send-Bottom $forms.Handle
    [Fixture.Report]::Line('{"ready":true,"win32":' + $win32.Handle.ToInt64() + ',"winforms":' + $forms.Handle.ToInt64() + ',"wpf":' + $h.ToInt64() + '}')
})
[void](New-Object System.Windows.Application).Run($window)
