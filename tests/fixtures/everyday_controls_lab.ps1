# Everyday controls of the background gesture tests (EverydayControlsTests), Windows PowerShell 5.1: a plain Win32 window, a
# WinForms form and a WPF window. Started on a desktop of its own, never the user's. Prints
# {"ready":true,"win32":<hwnd>,"winforms":<hwnd>,"wpf":<hwnd>}, then one line for each thing the application itself is told.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Windows.Forms
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Fixture
{
    public static class Report
    {
        static readonly object gate = new object();
        public static void Line(string text) { lock (gate) { Console.WriteLine(text); Console.Out.Flush(); } }
    }

    public sealed class Win32Lab : NativeWindow
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateWindowExW(int ex, string cls, string title, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, string lparam);
        [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll")] static extern IntPtr CreateMenu();
        [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenuW(IntPtr menu, int flags, IntPtr id, string text);
        [DllImport("user32.dll")] static extern bool SetMenu(IntPtr hwnd, IntPtr menu);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string name);
        [StructLayout(LayoutKind.Sequential)] struct Classes { public int Size, Flags; }
        [DllImport("comctl32.dll")] static extern bool InitCommonControlsEx(ref Classes classes);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct ComboItem { public int Mask; public IntPtr Index; public string Text; public int Max, Image, Selected, Overlay, Indent; public IntPtr Param; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, ref ComboItem item);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct TabItem { public int Mask, State, StateMask; public string Text; public int Max, Image; public IntPtr Param; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, ref TabItem item);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct TreeItem { public IntPtr Parent, After; public int Mask; public IntPtr Item; public int State, StateMask; public string Text; public int Max, Image, Selected, Children; public IntPtr Param; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr hwnd, int msg, IntPtr wparam, ref TreeItem item);
        [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr hwnd, int index, int value);
        [StructLayout(LayoutKind.Sequential)] struct Header { public IntPtr From, Id; public int Code; }

        readonly Dictionary<IntPtr, string> names = new Dictionary<IntPtr, string>();
        int top = 8;
        readonly IntPtr tree;
        IntPtr Child(string name, string cls, string text, int style, int id, int height)
        {
            CreateWindowExW(0, "STATIC", name, 0x50000000, 4, top, 110, 20, Handle, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            var child = CreateWindowExW(0, cls, text, 0x50010000 | style, 120, top, 260, height, Handle, new IntPtr(id), IntPtr.Zero, IntPtr.Zero);
            if (child == IntPtr.Zero) throw new InvalidOperationException(name);
            names[child] = name; top += Math.Min(height, 80) + 6;
            return child;
        }
        public Win32Lab()
        {
            var classes = new Classes { Size = 8, Flags = 0xFFFF }; InitCommonControlsEx(ref classes); LoadLibraryW("msftedit.dll");
            CreateHandle(new CreateParams { Caption = "NexusWindows everyday Win32", X = 0, Y = 0, Width = 420, Height = 600, Style = 0x00CF0000 });
            var simple = Child("Style", "COMBOBOX", "", 0x1 /* CBS_SIMPLE */ | 0x200000, 101, 80);
            foreach (var text in new[] { "Regular", "Italic", "Bold" }) SendMessageW(simple, 0x143 /* CB_ADDSTRING */, IntPtr.Zero, text);
            var pictured = Child("Color", "ComboBoxEx32", "", 0x3 /* CBS_DROPDOWNLIST */, 102, 150);
            foreach (var text in new[] { "Red", "Green", "Turquoise" }) { var item = new ComboItem { Mask = 1, Index = new IntPtr(-1), Text = text }; SendMessageW(pictured, 0x40B /* CBEM_INSERTITEMW */, IntPtr.Zero, ref item); }
            Child("Shared", "BUTTON", "Shared", 6 /* BS_AUTO3STATE */, 103, 24);
            Child("Code", "EDIT", "", 0x800008 /* ES_UPPERCASE */, 104, 24);
            Child("Notes", "EDIT", "", 0x800044 /* MULTILINE, AUTOVSCROLL */ | 0x1000, 105, 60);
            Child("Letter", "RICHEDIT50W", "", 0x800044 | 0x1000, 106, 60);
            var tabs = Child("Views", "SysTabControl32", "", 0x100 /* TCS_BUTTONS */, 107, 30);
            var rank = 0; foreach (var text in new[] { "Day", "Week" }) { var item = new TabItem { Mask = 1, Text = text }; SendMessageW(tabs, 0x133E /* TCM_INSERTITEMW */, new IntPtr(rank++), ref item); }
            tree = Child("Parts", "SysTreeView32", "", 0x27 /* buttons, lines, always showing its selection */, 108, 70);
            SetWindowLongW(tree, -16, 0x50010000 | 0x27 | 0x100 /* TVS_CHECKBOXES, set after creation */);
            foreach (var text in new[] { "Core", "Extras" }) { var item = new TreeItem { After = new IntPtr(-0xFFFE) /* TVI_LAST */, Mask = 1, Text = text }; SendMessageW(tree, 0x1132 /* TVM_INSERTITEMW */, IntPtr.Zero, ref item); }
            var cities = Child("Cities", "LISTBOX", "", 0x1 /* LBS_NOTIFY */ | 0x200000 /* WS_VSCROLL */, 109, 60);
            for (var i = 0; i < 40; i++) SendMessageW(cities, 0x180 /* LB_ADDSTRING */, IntPtr.Zero, "City " + i);
            IntPtr bar = CreateMenu(), file = CreatePopupMenu(), export = CreatePopupMenu();
            AppendMenuW(export, 0, new IntPtr(901), "As text"); AppendMenuW(file, 0, new IntPtr(900), "&Open...\tCtrl+O");
            AppendMenuW(file, 0x10 | 0x1 /* MF_POPUP, MF_GRAYED */, export, "Export"); AppendMenuW(bar, 0x10, file, "&File"); SetMenu(Handle, bar);
            ShowWindow(Handle, 4 /* SW_SHOWNOACTIVATE */);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0111 /* WM_COMMAND */)
            {
                string name; var code = (m.WParam.ToInt64() >> 16) & 0xFFFF;
                if (m.LParam == IntPtr.Zero) Report.Line("menu " + (m.WParam.ToInt64() & 0xFFFF));
                else if (names.TryGetValue(m.LParam, out name) && code == 1 /* CBN_SELCHANGE, LBN_SELCHANGE */) Report.Line("chosen " + name);
            }
            if (m.Msg == 0x004E /* WM_NOTIFY */ && ((Header)Marshal.PtrToStructure(m.LParam, typeof(Header))).Code == -551 /* TCN_SELCHANGE */) Report.Line("tab changed");
            if (m.Msg == 0x004E && m.LParam != IntPtr.Zero && ((Header)Marshal.PtrToStructure(m.LParam, typeof(Header))).Code == -451 /* TVN_SELCHANGEDW */) Report.Line("part selected");
            base.WndProc(ref m);
        }
    }

    public sealed class FormsLab : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        int top = 30;
        T Add<T>(string name, T control, int height) where T : Control
        {
            Controls.Add(new Label { Text = name, Left = 4, Top = top, Width = 110 });
            control.Name = name; control.AccessibleName = name;
            control.Left = 120; control.Top = top; control.Width = 240; control.Height = height; Controls.Add(control); top += height + 6;
            return control;
        }
        public FormsLab()
        {
            Text = "NexusWindows everyday WinForms"; StartPosition = FormStartPosition.Manual; Left = 0; Top = 0; Width = 420; Height = 560;
            var phone = Add("Phone", new MaskedTextBox("00 00 00"), 24); phone.TextChanged += delegate { Report.Line("phone " + phone.Text.Trim()); };
            var all = Add("Everything", new CheckBox { Text = "Everything", ThreeState = true }, 24); all.CheckStateChanged += delegate { Report.Line("everything " + all.CheckState); };
            var size = Add("Size", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 24); size.Items.AddRange(new object[] { "Small", "Large" }); size.SelectedIndexChanged += delegate { Report.Line("size " + size.SelectedItem); };
            var towns = Add("Towns", new ListBox(), 50); for (var i = 0; i < 40; i++) towns.Items.Add("Town " + i); towns.SelectedIndexChanged += delegate { Report.Line("town " + towns.SelectedIndex); };
            Add("Letter", new RichTextBox(), 50);
            // Ordinary fields whose application rewrites them as they change: a till's scan field, capitals, digits only.
            var scan = Add("Scan", new TextBox(), 24); scan.TextChanged += delegate { if (scan.Text.Length >= 5) { Report.Line("added " + scan.Text); scan.Clear(); } };
            var upper = Add("Upper", new TextBox(), 24); upper.TextChanged += delegate { if (upper.Text != upper.Text.ToUpperInvariant()) upper.Text = upper.Text.ToUpperInvariant(); else Report.Line("upper " + upper.Text); };
            var digits = Add("Digits", new TextBox(), 24); digits.TextChanged += delegate { var kept = System.Text.RegularExpressions.Regex.Replace(digits.Text, "[^0-9]", ""); if (kept != digits.Text) digits.Text = kept; else Report.Line("digits " + kept); };
            var day = Add("Day", new MaskedTextBox { Culture = System.Globalization.CultureInfo.InvariantCulture, Mask = "00/00/0000" }, 24); day.TextChanged += delegate { Report.Line("day " + day.Text.Trim()); };
            var amount = Add("Amount", new MaskedTextBox("0000"), 24); amount.TextChanged += delegate { Report.Line("amount " + amount.Text.Trim()); };
            var bar = new MenuStrip(); var file = new ToolStripMenuItem("&File");
            file.DropDownItems.Add("&Open...", null, delegate { Report.Line("open"); }); file.DropDownItems.Add("&Save as...", null, delegate { Report.Line("save as"); }); file.DropDownItems.Add("Save", null, delegate { Report.Line("save"); });
            bar.Items.Add(file); Controls.Add(bar); MainMenuStrip = bar;
        }
    }
}
'@
$win32 = New-Object Fixture.Win32Lab
$forms = New-Object Fixture.FormsLab
$forms.Show()
[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="NexusWindows everyday WPF" Width="300" Height="420" ShowActivated="False" WindowStartupLocation="Manual">
  <StackPanel>
    <DatePicker x:Name="due" AutomationProperties.Name="Due"/>
    <CheckBox x:Name="mixed" IsThreeState="True">Everything</CheckBox>
    <TextBox AcceptsReturn="True" Height="50" AutomationProperties.Name="Notes"/>
    <Calendar x:Name="calendar"/>
  </StackPanel>
</Window>
'@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$window.Left = 0; $window.Top = 0
$window.FindName('due').Add_SelectedDateChanged({ [Fixture.Report]::Line('due ' + $window.FindName('due').SelectedDate.ToString('yyyy-MM-dd')) })
$calendar = $window.FindName('calendar'); $calendar.DisplayDate = [datetime]'2026-12-01'
$calendar.Add_SelectedDatesChanged({ [Fixture.Report]::Line('day ' + $calendar.SelectedDate.ToString('yyyy-MM-dd')) })
$window.FindName('mixed').Add_Click({ [Fixture.Report]::Line('never clicked') })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    [Fixture.Report]::Line('{"ready":true,"win32":' + $win32.Handle.ToInt64() + ',"winforms":' + $forms.Handle.ToInt64() + ',"wpf":' + $h.ToInt64() + '}')
})
[void](New-Object System.Windows.Application).Run($window)
