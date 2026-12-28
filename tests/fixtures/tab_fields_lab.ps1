# Two text fields of a WinForms form, the first one holding the keyboard focus, for the texts that follow a Tab
# (EverydayControlsTests), Windows PowerShell 5.1. Started on a desktop of its own, never the user's. Prints
# {"ready":true,"form":<hwnd>}, then "<field>=<text>" for each change.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Fixture -Name Native -MemberDefinition '[DllImport("user32.dll")] public static extern System.IntPtr SetFocus(System.IntPtr h);'
$form = New-Object Windows.Forms.Form -Property @{ Text = 'NexusWindows tab fields'; Width = 320; Height = 140; StartPosition = 'Manual'; Location = New-Object Drawing.Point 0, 0 }
$top = 10
foreach ($name in 'First', 'Last') {
    $field = New-Object Windows.Forms.TextBox -Property @{ Name = $name; AccessibleName = $name; Left = 10; Top = $top; Width = 200 }
    $field.Add_TextChanged({ [Console]::WriteLine($this.Name + '=' + $this.Text) })
    $form.Controls.Add($field); $top += 40
}
$form.Add_Shown({
    [void][Fixture.Native]::SetFocus($form.Controls['First'].Handle)
    [Console]::WriteLine('{"ready":true,"form":' + $form.Handle.ToInt64() + '}')
})
[Windows.Forms.Application]::Run($form)
