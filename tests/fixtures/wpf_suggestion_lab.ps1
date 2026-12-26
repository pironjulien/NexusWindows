# WPF window that behaves like the search box of a modern Windows app (AutoSuggestBox: the Clock app's « Add new
# location », WindowsAgentArena rehearsal of 26/12/2026). Its suggestions are list items under the automation ids of the
# real control: selecting one writes it in the box and leaves the suggestions open, only invoking it chooses it and closes
# them, and "Add" works only once a suggestion was chosen. "Broken" keeps the suggestions open even when invoked;
# "Search" shows them again. An ordinary list "Items", whose items can be invoked too, stands beside.
# Shown off-screen at the bottom of the Z order, never activated. Prints {"ready":true,"top":<hwnd>} then one
# {"event":...} line per effect the application sees.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase, System.Xaml, UIAutomationProvider, UIAutomationTypes
Add-Type -ReferencedAssemblies PresentationFramework, PresentationCore, WindowsBase, System.Xaml, UIAutomationProvider, UIAutomationTypes -TypeDefinition @'
using System;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
namespace Fixture
{
    // A list whose items publish Invoke beside SelectionItem, like a XAML ListView whose items can be clicked.
    public class ClickList : ListBox
    {
        public event Action<string> ItemInvoked;
        internal void Raise(object item) { var handler = ItemInvoked; if (handler != null) handler(Convert.ToString(item)); }
        protected override AutomationPeer OnCreateAutomationPeer() { return new ClickListPeer(this); }
    }
    class ClickListPeer : ListBoxAutomationPeer
    {
        public ClickListPeer(ClickList owner) : base(owner) { }
        protected override ItemAutomationPeer CreateItemAutomationPeer(object item) { return new ClickItemPeer(item, this); }
    }
    class ClickItemPeer : ListBoxItemAutomationPeer, IInvokeProvider
    {
        public ClickItemPeer(object item, SelectorAutomationPeer list) : base(item, list) { }
        public override object GetPattern(PatternInterface pattern) { return pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern); }
        public void Invoke()
        {
            var list = (ClickList)ItemsControlAutomationPeer.Owner;
            list.Dispatcher.BeginInvoke(new Action(delegate { list.Raise(Item); }));
        }
    }
    public class Z
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    }
}
'@
$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:f="clr-namespace:Fixture;assembly=$([Fixture.ClickList].Assembly.FullName)"
        Title="NexusWindows suggestion test" Width="360" Height="460" ShowActivated="False" WindowStartupLocation="Manual">
  <StackPanel Margin="10">
    <TextBox x:Name="Box" AutomationProperties.Name="Enter a location"/>
    <GroupBox x:Name="Popup" AutomationProperties.AutomationId="SuggestionsPopup" Header="Popup">
      <f:ClickList x:Name="Suggestions" AutomationProperties.AutomationId="SuggestionsList" AutomationProperties.Name="Suggestions" Height="80"/>
    </GroupBox>
    <Button x:Name="Add" Content="Add"/>
    <Button x:Name="Search" Content="Search"/>
    <f:ClickList x:Name="Items" AutomationProperties.Name="Items" Height="80"/>
  </StackPanel>
</Window>
"@
$window = [Windows.Markup.XamlReader]::Parse($xaml)
$window.Left = -32000; $window.Top = -32000
$box = $window.FindName('Box'); $popup = $window.FindName('Popup'); $suggestions = $window.FindName('Suggestions'); $items = $window.FindName('Items')
$script:chosen = $null
foreach ($name in 'Munich, Germany', 'Broken') { [void]$suggestions.Items.Add($name) }
foreach ($name in 'Alpha', 'Bravo') { [void]$items.Items.Add($name) }
$suggestions.Add_SelectionChanged({ $box.Text = [string]$suggestions.SelectedItem; [Console]::WriteLine('{"event":"suggestion selected"}') })
$suggestions.Add_ItemInvoked({ param($name)
    [Console]::WriteLine('{"event":"suggestion invoked"}')
    if ($name -eq 'Broken') { return }
    $script:chosen = $name; $box.Text = $name; $popup.Parent.Children.Remove($popup) # gone from the tree, as the real popup window
})
$window.FindName('Add').Add_Click({ [Console]::WriteLine($(if ($script:chosen) { '{"event":"added"}' } else { '{"event":"nothing to add"}' })) })
$panel = $popup.Parent
$window.FindName('Search').Add_Click({ if (-not $popup.Parent) { $script:chosen = $null; $panel.Children.Insert(1, $popup) } })
$items.Add_SelectionChanged({ [Console]::WriteLine('{"event":"item selected"}') })
$items.Add_ItemInvoked({ param($name) [Console]::WriteLine('{"event":"item invoked"}') })
$window.Add_ContentRendered({
    $h = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    [void][Fixture.Z]::SetWindowPos($h, [IntPtr]1, 0, 0, 0, 0, 0x13)  # HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
    [Console]::WriteLine('{"ready":true,"top":' + $h.ToInt64() + '}')
})
[void]$window.ShowDialog()
