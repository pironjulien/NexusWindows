# WPF window of the speed test (Windows PowerShell 5.1, .NET Framework WPF), the controls of the bench's WPF lab
# (bench/Compare/Lab.cs): a File > Action menu, a Shy > Once menu that closes itself the first time it opens, an "Option" check box and an "Items" list (Alpha, Bravo, Charlie).
# Shown off-screen at the bottom of the Z order, never activated. Prints {"ready":true,"top":<hwnd>} then one
# {"event":...} line per effect the application sees.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
[xml]$xaml = @'
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="NexusWindows speed test" Width="360" Height="360" ShowActivated="False" WindowStartupLocation="Manual">
  <DockPanel>
    <Menu DockPanel.Dock="Top">
      <MenuItem Header="File">
        <MenuItem x:Name="Action" Header="Action"/>
      </MenuItem>
      <MenuItem x:Name="Shy" Header="Shy">
        <MenuItem x:Name="Once" Header="Once"/>
      </MenuItem>
    </Menu>
    <StackPanel Margin="10">
      <CheckBox x:Name="Option" Content="Option" Margin="0,6"/>
      <ListBox x:Name="Items" AutomationProperties.Name="Items" Width="220" Height="80" HorizontalAlignment="Left">
        <ListBoxItem>Alpha</ListBoxItem>
        <ListBoxItem>Bravo</ListBoxItem>
        <ListBoxItem>Charlie</ListBoxItem>
      </ListBox>
    </StackPanel>
  </DockPanel>
</Window>
'@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$window.Left = -32000; $window.Top = -32000
Add-Type -Namespace Fixture -Name Z -MemberDefinition '[DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);'
$window.FindName('Action').Add_Click({ [Console]::WriteLine('{"event":"menu"}') })
# Closes itself the first time it opens, as WPF does when the foreground changes elsewhere.
$script:shy = $true
$window.FindName('Shy').Add_SubmenuOpened({ if ($script:shy) { $script:shy = $false; $window.FindName('Shy').IsSubmenuOpen = $false; [Console]::WriteLine('{"event":"closed itself"}') } })
$window.FindName('Once').Add_Click({ [Console]::WriteLine('{"event":"once"}') })
$window.FindName('Option').Add_Checked({ [Console]::WriteLine('{"event":"check"}') })
$window.FindName('Option').Add_Unchecked({ [Console]::WriteLine('{"event":"uncheck"}') })
$items = $window.FindName('Items')
$items.Add_SelectionChanged({ [Console]::WriteLine('{"event":"select ' + $items.SelectedItem.Content + '"}') })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    [void][Fixture.Z]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13)  # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
    [Console]::WriteLine('{"ready":true,"top":' + $h.ToInt64() + '}')
})
[void]$window.ShowDialog()
