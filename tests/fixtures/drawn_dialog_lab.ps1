# Self-drawn dialog of the point click test (23/12/2026), Windows PowerShell 5.1: a borderless Win32 window that paints its text
# and its buttons itself, so UI Automation publishes nothing of them. Shown off-screen, never activated. Prints
# {"ready":true,"main":<hwnd>,"published":<hwnd>,"wpf":<hwnd>,"asks":<hwnd>} then one {"event":"up"} line for each left button release it receives.
# "published" is a second window, also off-screen and never activated, whose controls are published: a button without a name
# with « Send » painted on it ({"event":"click"} when pressed), a text editor and a read-only text.
# "wpf" and "asks" are WPF windows, off-screen and never activated either. "wpf": in the tab « General » and in a row « Bob », a
# button made of an icon and a published « Send », and one whose « Send » its template draws without publishing it. "asks": a
# permanent deletion, answered by a button made of an icon and « Cancel ».
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, PresentationFramework, PresentationCore, WindowsBase
Add-Type -WarningAction SilentlyContinue -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Fixture
{
    public sealed class Drawn : NativeWindow
    {
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        public Drawn(CreateParams parameters) { CreateHandle(parameters); ShowWindow(Handle, 4 /* SW_SHOWNOACTIVATE */); }
        void Paint(Graphics g)
        {
            using (var font = new Font("Segoe UI", 20, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.DrawString("Draft for the team", font, Brushes.Black, 30, 30);
                g.FillRectangle(Brushes.LightGray, 60, 120, 160, 50); g.DrawString("Cancel", font, Brushes.Black, 105, 132);
                g.FillRectangle(Brushes.LightGray, 260, 120, 160, 50); g.DrawString("Send", font, Brushes.Black, 315, 132);
            }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0202 /* WM_LBUTTONUP */) { Console.WriteLine("{\"event\":\"up\"}"); Console.Out.Flush(); }
            if (m.Msg == 0x0014 /* WM_ERASEBKGND */ && m.WParam != IntPtr.Zero) { using (var g = Graphics.FromHdc(m.WParam)) Paint(g); m.Result = (IntPtr)1; return; }
            base.WndProc(ref m);
        }
    }
    public sealed class Published : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
        public Published()
        {
            Text = "NexusWindows unnamed button test"; FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
            SetBounds(-32000, -31000, 500, 360); BackColor = Color.White;
            var send = new Button { Bounds = new Rectangle(260, 120, 160, 50) };
            send.Paint += (s, e) => { using (var font = new Font("Segoe UI", 20, FontStyle.Regular, GraphicsUnit.Pixel)) e.Graphics.DrawString("Send", font, Brushes.Black, 55, 12); };
            send.Click += (s, e) => { Console.WriteLine("{\"event\":\"click\"}"); Console.Out.Flush(); };
            Controls.Add(send);
            Controls.Add(new RichTextBox { Bounds = new Rectangle(20, 200, 200, 60), Text = "Notes" });
            Controls.Add(new RichTextBox { Bounds = new Rectangle(20, 280, 200, 60), Text = "Manual", ReadOnly = true });
        }
    }
}
'@
$main = [Fixture.Drawn]::new([System.Windows.Forms.CreateParams]@{ Caption = 'NexusWindows drawn dialog test'; X = -32000; Y = -32000; Width = 500; Height = 360; Style = 0x80000000; ExStyle = 0x08000000 })
$published = [Fixture.Published]::new(); $published.Show()
function New-WpfWindow([string]$Title, [int]$Top, [string]$Content) {
    $root = [System.Windows.Markup.XamlReader]::Parse(@"
<Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="White" TextElement.FontSize="20">
  <Border.Resources>
    <Style x:Key="Drawn" TargetType="Button"><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
      <Border Background="LightGray"><TextBlock Text="Send" HorizontalAlignment="Center" VerticalAlignment="Center"/></Border></ControlTemplate></Setter.Value></Setter></Style>
  </Border.Resources>
  $Content
</Border>
"@)
    $root.AddHandler([System.Windows.Controls.Primitives.ButtonBase]::ClickEvent, [System.Windows.RoutedEventHandler] { [Console]::WriteLine('{"event":"click"}'); [Console]::Out.Flush() })
    $parameters = New-Object System.Windows.Interop.HwndSourceParameters $Title, 500, 360
    $parameters.PositionX = -32000; $parameters.PositionY = $Top; $parameters.WindowStyle = 0x10000000 -bor [int]::MinValue; $parameters.ExtendedWindowStyle = 0x08000000 # visible popup, never activated
    $source = New-Object System.Windows.Interop.HwndSource $parameters; $source.RootVisual = $root
    $source.Handle.ToInt64()
    $script:sources += $source
}
$sources = @()
function Get-IconButton([string]$Text, [string]$At) { "<Button $At Width='160' Height='50'><StackPanel Orientation='Horizontal'><Rectangle Width='30' Height='30' Fill='SteelBlue' Margin='0,0,40,0'/><TextBlock Text='$Text'/></StackPanel></Button>" }
$wpf = New-WpfWindow 'NexusWindows WPF label test' -30000 @"
<TabControl><TabItem Header="General"><StackPanel>
  $(Get-IconButton 'Send' "AutomationProperties.AutomationId='icon'")
  <Button AutomationProperties.AutomationId="drawn" Style="{StaticResource Drawn}" Width="160" Height="50"/>
  <ListBox><ListBoxItem AutomationProperties.Name="Bob" AutomationProperties.AutomationId="row"><StackPanel Orientation="Horizontal"><TextBlock Text="Bob" Width="150"/>
    <Button AutomationProperties.AutomationId="rowDrawn" Style="{StaticResource Drawn}" Width="160" Height="50"/></StackPanel></ListBoxItem></ListBox>
</StackPanel></TabItem></TabControl>
"@
$asks = New-WpfWindow 'NexusWindows WPF question test' -29000 @"
<StackPanel><TextBlock Text="Permanently delete this file?"/>$(Get-IconButton 'Cancel' "AutomationProperties.AutomationId='cancel'")$(Get-IconButton 'Yes' "AutomationProperties.AutomationId='yes'")</StackPanel>
"@
[Console]::WriteLine((@{ ready = $true; main = $main.Handle.ToInt64(); published = $published.Handle.ToInt64(); wpf = $wpf; asks = $asks } | ConvertTo-Json -Compress))
[Console]::Out.Flush()
[System.Windows.Forms.Application]::Run()
