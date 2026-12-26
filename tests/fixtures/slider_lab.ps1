# Two windows of sliders, for setValue (SliderTests): a Windows Forms one (horizontal, vertical, right to left) and a WPF one,
# whose names, bounds and automation peers are those the engine must tell apart: "Locked" says it is read-only, "Fixed"
# publishes no position, "Zoom" publishes a text beside its number, "Slide to pay" would pay. "Drawn" is a Windows Forms
# slider without a name, whose text is only painted on it. The buttons « Focus ... » give a slider the keyboard focus.
# Shown at the bottom of the Z order, never activated. Prints {"ready":true,"forms":<hwnd>,"wpf":<hwnd>}, then one line
# "<slider>=<value>" for every value the application itself receives.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, PresentationFramework, PresentationCore, WindowsBase, System.Xaml, UIAutomationProvider, UIAutomationTypes
Add-Type -ReferencedAssemblies PresentationFramework, PresentationCore, WindowsBase, System.Xaml, UIAutomationProvider, UIAutomationTypes, System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
namespace Fixture
{
    public class LabSlider : Slider
    {
        public string Case { get; set; }
        protected override AutomationPeer OnCreateAutomationPeer() { return new LabPeer(this); }
    }
    class LabPeer : SliderAutomationPeer, IRangeValueProvider, IValueProvider
    {
        readonly LabSlider slider;
        public LabPeer(LabSlider owner) : base(owner) { slider = owner; }
        public override object GetPattern(PatternInterface pattern)
        {
            if (pattern == PatternInterface.RangeValue) return slider.Case == "fixed" ? null : this;
            if (pattern == PatternInterface.Value) return slider.Case == "text" ? this : null;
            return base.GetPattern(pattern);
        }
        bool IRangeValueProvider.IsReadOnly { get { return slider.Case == "locked"; } }
        double IRangeValueProvider.Value { get { return slider.Value; } }
        double IRangeValueProvider.Minimum { get { return slider.Minimum; } }
        double IRangeValueProvider.Maximum { get { return slider.Maximum; } }
        double IRangeValueProvider.SmallChange { get { return slider.SmallChange; } }
        double IRangeValueProvider.LargeChange { get { return slider.LargeChange; } }
        void IRangeValueProvider.SetValue(double value) { slider.Value = value; }
        bool IValueProvider.IsReadOnly { get { return true; } }
        string IValueProvider.Value { get { return slider.Value + " percent"; } }
        void IValueProvider.SetValue(string value) { throw new InvalidOperationException(); }
    }
    public class DrawnBar : System.Windows.Forms.TrackBar
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ValidateRect(IntPtr h, IntPtr rect);
        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg == 0x0014) { m.Result = (IntPtr)1; return; } // WM_ERASEBKGND: painted in one go, never seen without its text
            if (m.Msg != 0x000F && m.Msg != 0x0318) { base.WndProc(ref m); return; } // WM_PAINT, WM_PRINTCLIENT
            using (var picture = new System.Drawing.Bitmap(ClientSize.Width, ClientSize.Height))
            using (var canvas = System.Drawing.Graphics.FromImage(picture))
            using (var font = new System.Drawing.Font("Segoe UI", 14))
            {
                canvas.Clear(System.Drawing.Color.White);
                canvas.DrawString("Slide to pay 7 EUR", font, System.Drawing.Brushes.Black, 60, 8);
                using (var graphics = m.Msg == 0x0318 ? System.Drawing.Graphics.FromHdc(m.WParam) : System.Drawing.Graphics.FromHwnd(Handle)) graphics.DrawImageUnscaled(picture, 0, 0);
            }
            if (m.Msg == 0x000F) ValidateRect(Handle, IntPtr.Zero);
        }
    }
    public class QuietForm : System.Windows.Forms.Form { protected override bool ShowWithoutActivation { get { return true; } } }
    public class Z { [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags); }
}
'@
$form = New-Object Fixture.QuietForm -Property @{ Text = 'NexusWindows slider test (forms)'; Width = 420; Height = 420; StartPosition = 'Manual'; Location = New-Object Drawing.Point 40, 40 }
$place = 0
foreach ($case in @{ Name = 'Across'; Orientation = 'Horizontal' }, @{ Name = 'Upright'; Orientation = 'Vertical'; Minimum = 0 }, @{ Name = 'Offset'; Orientation = 'Vertical'; Minimum = 10; Maximum = 60 }, @{ Name = 'Backwards'; Orientation = 'Horizontal'; RightToLeft = 'Yes' }) {
    $bar = New-Object Windows.Forms.TrackBar -Property @{ Maximum = 100 }
    foreach ($key in $case.Keys) { $bar.$key = $case[$key] }
    $bar.AccessibleName = $case.Name; $bar.Location = New-Object Drawing.Point (10 + 100 * $place++), 10
    if ($case.Orientation -eq 'Vertical') { $bar.Height = 200 } else { $bar.Width = 90 }
    $bar.Add_ValueChanged({ [Console]::WriteLine($this.Name + '=' + $this.Value) })
    $form.Controls.Add($bar)
}
$place = 0
foreach ($case in @('Slide to pay 5 EUR', 'Pay'), @('', 'Drawn')) {
    $bar = if ($case[0]) { New-Object Windows.Forms.TrackBar } else { New-Object Fixture.DrawnBar }
    $bar.Maximum = 100; $bar.Name = $case[1]; $bar.AccessibleName = $case[0]; $bar.Width = 280
    $bar.Location = New-Object Drawing.Point 10, (220 + 60 * $place++)
    $bar.Add_ValueChanged({ [Console]::WriteLine($this.Name + '=' + $this.Value) })
    $form.Controls.Add($bar)
}
$place = 0
foreach ($name in 'Pay', 'Drawn', 'Across') {
    $button = New-Object Windows.Forms.Button -Property @{ Text = "Focus $name"; Tag = $name; Width = 95; Location = New-Object Drawing.Point 300, (220 + 40 * $place++) }
    $button.Add_Click({ [void]$form.Controls[$this.Tag].Focus() })
    $form.Controls.Add($button)
}
$window = New-Object Windows.Window -Property @{ Title = 'NexusWindows slider test (wpf)'; Width = 360; Height = 360; Left = 500; Top = 40; ShowActivated = $false; WindowStartupLocation = 'Manual' }
$panel = New-Object Windows.Controls.StackPanel
$window.Content = $panel
foreach ($case in @('Volume', ''), @('Slide to pay 49.99 EUR', ''), @('Locked', 'locked'), @('Fixed', 'fixed'), @('Zoom', 'text')) {
    $slider = New-Object Fixture.LabSlider -Property @{ Maximum = 100; Case = $case[1]; Tag = $case[0] }
    [Windows.Automation.AutomationProperties]::SetName($slider, $case[0])
    $slider.Add_ValueChanged({ param($from) [Console]::WriteLine($from.Tag + '=' + $from.Value.ToString([Globalization.CultureInfo]::InvariantCulture)) })
    [void]$panel.Children.Add($slider)
}
$window.Add_ContentRendered({
    $form.Show()
    $top = (New-Object Windows.Interop.WindowInteropHelper $window).Handle
    foreach ($h in $top, $form.Handle) { [void][Fixture.Z]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13) } # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
    [Console]::WriteLine('{"ready":true,"forms":' + $form.Handle.ToInt64() + ',"wpf":' + $top.ToInt64() + '}')
})
[void]$window.ShowDialog()
