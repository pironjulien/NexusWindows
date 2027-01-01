# Two text fields of a WinForms form for the end of a clipboard loan (ClipboardLoanTests), Windows PowerShell 5.1. On
# Ctrl+V, "Takes" receives a fixed text and "Ignores" nothing: the real clipboard, shared by every desktop of the
# session, is never read. Started on a desktop of its own, never the user's. Prints {"ready":true,"top":<hwnd>}.
$ErrorActionPreference = 'Stop'
Add-Type -WarningAction SilentlyContinue -ReferencedAssemblies System.Windows.Forms -TypeDefinition @'
public class PasteField : System.Windows.Forms.TextBox
{
    protected override bool ProcessCmdKey(ref System.Windows.Forms.Message m, System.Windows.Forms.Keys keys)
    {
        if (keys != (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.V)) return base.ProcessCmdKey(ref m, keys);
        if (Name == "Takes") AppendText("lent text");
        return true;
    }
    protected override void WndProc(ref System.Windows.Forms.Message m)
    {
        if (m.Msg == 0x302 /* WM_PASTE */ || m.Msg == 0x102 /* WM_CHAR */ && (long)m.WParam == 0x16) return;
        base.WndProc(ref m);
    }
}
'@
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace Fixture -Name Native -MemberDefinition '[DllImport("user32.dll")] public static extern System.IntPtr SetFocus(System.IntPtr h);'
$form = New-Object Windows.Forms.Form -Property @{ Text = 'NexusWindows pasted text'; Width = 320; Height = 140; StartPosition = 'Manual'; Location = New-Object Drawing.Point 0, 0 }
$top = 10
foreach ($name in 'Takes', 'Ignores') {
    $form.Controls.Add((New-Object PasteField -Property @{ Name = $name; AccessibleName = $name; Left = 10; Top = $top; Width = 200 })); $top += 40
}
$form.Add_Shown({
    [void][Fixture.Native]::SetFocus($form.Controls['Takes'].Handle)
    [Console]::WriteLine('{"ready":true,"top":' + $form.Handle.ToInt64() + '}')
})
[Windows.Forms.Application]::Run($form)
