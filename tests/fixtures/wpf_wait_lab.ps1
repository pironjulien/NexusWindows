# WPF window whose "Start" button removes itself when clicked; "Done" takes its place 1.5 s later. Shown off-screen at the
# bottom of the Z order, never activated. Prints {"ready":true,"top":<hwnd>} then {"event":"done"}.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="NexusWindows wait test" Width="360" Height="260" ShowActivated="False" WindowStartupLocation="Manual">
  <GroupBox Header="Job" AutomationProperties.Name="Job" Margin="10">
    <StackPanel x:Name="Steps">
      <Button x:Name="Start" Content="Start" Margin="0,3"/>
      <Button Content="Other" Margin="0,3"/>
    </StackPanel>
  </GroupBox>
</Window>
'@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$window.Left = -32000; $window.Top = -32000
Add-Type -Namespace Fixture -Name Z -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);'
$steps = $window.FindName('Steps')
$timer = New-Object Windows.Threading.DispatcherTimer
$timer.Interval = [TimeSpan]::FromMilliseconds(1500)
$timer.Add_Tick({ $timer.Stop(); [void]$steps.Children.Add([Windows.Controls.Button]@{ Content = 'Done' }); [Console]::WriteLine('{"event":"done"}') })
$window.FindName('Start').Add_Click({ $steps.Children.Remove($window.FindName('Start')); $timer.Start() })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    [void][Fixture.Z]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13)  # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
    [Console]::WriteLine('{"ready":true,"top":' + $h.ToInt64() + '}')
})
[void]$window.ShowDialog()
