# WPF window with two combo boxes: "Twins" holds two options of the same name, "Zones" 140 options of which only the
# visible ones are published once open. Shown off-screen at the bottom of the Z order, never activated. Prints
# {"ready":true,"top":<hwnd>} then one {"event":...} line per list opened, closed or option chosen.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="NexusWindows combo test" Width="360" Height="260" ShowActivated="False" WindowStartupLocation="Manual">
  <StackPanel Margin="10">
    <ComboBox x:Name="Twins" AutomationProperties.Name="Twins" Margin="0,3"/>
    <ComboBox x:Name="Zones" AutomationProperties.Name="Zones" Margin="0,3" MaxDropDownHeight="150">
      <ComboBox.ItemsPanel><ItemsPanelTemplate><VirtualizingStackPanel/></ItemsPanelTemplate></ComboBox.ItemsPanel>
    </ComboBox>
  </StackPanel>
</Window>
'@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$window.Left = -32000; $window.Top = -32000
Add-Type -Namespace Fixture -Name Z -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);'
$twins = $window.FindName('Twins'); $zones = $window.FindName('Zones')
foreach ($name in 'Rome', 'Paris', 'Paris') { [void]$twins.Items.Add([Windows.Controls.ComboBoxItem]@{ Content = $name }) }
foreach ($i in 1..140) { [void]$zones.Items.Add("Zone $i") }
$twins.Add_DropDownOpened({ [Console]::WriteLine('{"event":"twins opened"}') })
$twins.Add_DropDownClosed({ [Console]::WriteLine('{"event":"twins closed"}') })
$zones.Add_SelectionChanged({ [Console]::WriteLine('{"event":"' + $zones.SelectedItem + '"}') })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    [void][Fixture.Z]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13)  # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
    [Console]::WriteLine('{"ready":true,"top":' + $h.ToInt64() + '}')
})
[void]$window.ShowDialog()
