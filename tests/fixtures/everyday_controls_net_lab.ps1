# WinForms controls of the .NET runtime (PowerShell 7) for EverydayControlsTests: their providers and messages are not those
# of .NET Framework (everyday_controls_lab.ps1). Started on a desktop of its own, never the user's. Prints
# {"ready":true,"net":<hwnd>}, then one line for each thing the application itself is told.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
function Write-Told([string]$Text) { [Console]::Out.WriteLine($Text); [Console]::Out.Flush() }
$form = [Windows.Forms.Form]@{ Text = 'NexusWindows everyday .NET WinForms'; StartPosition = 'Manual'; Left = 0; Top = 0; Width = 420; Height = 320 }
$tree = [Windows.Forms.TreeView]@{ Name = 'Parts'; AccessibleName = 'Parts'; CheckBoxes = $true; HideSelection = $false; Left = 120; Top = 8; Width = 240; Height = 100 }
foreach ($text in 'Core', 'Extras') { [void]$tree.Nodes.Add($text) }
$tree.Add_AfterCheck({ param($s, $e) Write-Told "box $($e.Node.Text) $($e.Node.Checked)" })
$phone = [Windows.Forms.MaskedTextBox]@{ Mask = '00 00 00'; Name = 'Phone'; AccessibleName = 'Phone'; Left = 120; Top = 120; Width = 240 }
$phone.Add_TextChanged({ Write-Told "phone $($phone.Text.Trim())" })
$scan = [Windows.Forms.TextBox]@{ Name = 'Scan'; AccessibleName = 'Scan'; Left = 120; Top = 150; Width = 240 }
$scan.Add_TextChanged({ if ($scan.Text.Length -ge 5) { Write-Told "added $($scan.Text)"; $scan.Clear() } })
$form.Controls.AddRange(@($tree, $phone, $scan))
$form.Add_Shown({
    # From here on: the tree selects its first item by itself when it is shown.
    $tree.Add_AfterSelect({ param($s, $e) Write-Told "part $($e.Node.Text)" })
    Write-Told ('{"ready":true,"net":' + $form.Handle.ToInt64() + '}')
})
[Windows.Forms.Application]::Run($form)
