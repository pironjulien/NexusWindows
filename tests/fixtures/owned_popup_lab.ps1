# Owned pop-up of the point click test (19/12/2026: uBlock Origin Lite's menu in Chrome), Windows PowerShell 5.1: a plain
# Win32 window and a borderless pop-up it owns, drawn over it like Chrome's extension menu (WS_POPUP, tool window, never
# activated), and a click-through pop-up it also owns. Shown off-screen, never activated. Prints
# {"ready":true,"main":<hwnd>,"popup":<hwnd>,"ghost":<hwnd>} then one {"event":"up","window":"main"|"popup"|"ghost"} line
# for each left button release a window receives.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -WarningAction SilentlyContinue -ReferencedAssemblies System.Windows.Forms -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Fixture
{
    public sealed class Lab : NativeWindow
    {
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        readonly string name;
        public Lab(string name, CreateParams parameters)
        {
            this.name = name;
            CreateHandle(parameters);
            ShowWindow(Handle, 4 /* SW_SHOWNOACTIVATE */);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0202 /* WM_LBUTTONUP */) { Console.WriteLine("{\"event\":\"up\",\"window\":\"" + name + "\"}"); Console.Out.Flush(); }
            base.WndProc(ref m);
        }
    }
}
'@
$main = [Fixture.Lab]::new('main', [System.Windows.Forms.CreateParams]@{ Caption = 'NexusWindows owned pop-up test'; X = -32000; Y = -32000; Width = 400; Height = 300; Style = 0x00CF0000 })
# A WS_POPUP window whose parent is given at creation is OWNED by it (a top-level window, not a child).
$popup = [Fixture.Lab]::new('popup', [System.Windows.Forms.CreateParams]@{ Caption = ''; X = -31850; Y = -31900; Width = 150; Height = 120; Style = 0x80800000; ExStyle = 0x08000080; Parent = $main.Handle })
# A click-through pop-up (WS_EX_TRANSPARENT, like a tooltip or Chrome's status bubble) over the bottom left of the window:
# what is under it gets the click.
$ghost = [Fixture.Lab]::new('ghost', [System.Windows.Forms.CreateParams]@{ Caption = ''; X = -31995; Y = -31780; Width = 150; Height = 75; Style = 0x80800000; ExStyle = 0x080000A0; Parent = $main.Handle })
[Console]::WriteLine((@{ ready = $true; main = $main.Handle.ToInt64(); popup = $popup.Handle.ToInt64(); ghost = $ghost.Handle.ToInt64() } | ConvertTo-Json -Compress))
[Console]::Out.Flush()
[System.Windows.Forms.Application]::Run()
