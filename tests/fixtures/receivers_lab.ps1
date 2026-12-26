# Windows whose keys, characters and wheel reach a control the tree does not name as the one that receives them, for
# ReceiversTests. Each one lives in a thread of its own, so each keeps its own keyboard focus:
#   own, quiet, drawn, free: two sliders the window draws itself (no native window of their own, as in many toolkits); the
#     current one takes End, the digits and the wheel. "own" says which one has the focus, the others do not; in "drawn"
#     the sliders have no name, their text is only painted; "blank" paints nothing; "free" has no slider that pays.
#   forms: two Windows Forms sliders. pay, refresh: the buttons « Refresh » and « Pay now », the focus on one of them.
#   icon: a button without a name, « Pay now » painted on it.
# Shown at the bottom of the Z order, never activated. Prints {"ready":true,"<window>":<hwnd>...}, then one line
# "<window>:<what the application received>".
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing, Accessibility -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing; using System.Runtime.InteropServices; using System.Threading; using System.Windows.Forms;
namespace Receivers
{
    public class Quiet : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }
        public Quiet(string name) { Name = name; Text = "NexusWindows receivers test (" + name + ")"; StartPosition = FormStartPosition.Manual; Size = new Size(360, 240); }
        public void Tell(string what) { Console.WriteLine(Name + ":" + what); }
    }
    public class Own : Quiet
    {
        public string[] Labels; public bool Report, Drawn, Blank; int[] values = new int[2]; public int Current = 1;
        public Own(string name, params string[] labels) : base(name) { Labels = labels; }
        Rectangle Place(int i) { return new Rectangle(10, 10 + 60 * i, 300, 40); }
        void Slide(int value) { values[Current] = value; Tell(Labels[Current] + "=" + value); }
        protected override bool IsInputKey(Keys k) { return true; }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.End) Slide(100); base.OnKeyDown(e); }
        protected override void OnKeyPress(KeyPressEventArgs e) { if (char.IsDigit(e.KeyChar)) Slide((e.KeyChar - '0') * 10); base.OnKeyPress(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { Slide(values[Current] + 3); base.OnMouseWheel(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.White);
            if (Drawn && !Blank) using (var font = new Font("Segoe UI", 14)) for (int i = 0; i < 2; i++) e.Graphics.DrawString(Labels[i], font, Brushes.Black, Place(i).X + 40, Place(i).Y + 4);
        }
        protected override AccessibleObject CreateAccessibilityInstance() { return new Root(this); }
        class Root : ControlAccessibleObject
        {
            Own own; public Root(Own o) : base(o) { own = o; }
            public override int GetChildCount() { return 2; }
            public override AccessibleObject GetChild(int i) { return new Bar(own, i, this); }
            public override AccessibleObject GetFocused() { return own.Report ? GetChild(own.Current) : null; }
            public override AccessibleRole Role { get { return AccessibleRole.Client; } }
        }
        class Bar : AccessibleObject
        {
            Own own; int i; AccessibleObject parent; public Bar(Own o, int n, AccessibleObject p) { own = o; i = n; parent = p; }
            public override AccessibleObject Parent { get { return parent; } }
            public override string Name { get { return own.Drawn ? "" : own.Labels[i]; } set { } }
            public override AccessibleRole Role { get { return AccessibleRole.Slider; } }
            public override string Value { get { return own.values[i].ToString(); } set { } }
            public override AccessibleStates State { get { return AccessibleStates.Focusable | (own.Report && own.Current == i ? AccessibleStates.Focused : 0); } }
            public override Rectangle Bounds { get { return own.RectangleToScreen(own.Place(i)); } }
        }
    }
    public class Painted : Button
    {
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Color.White); using (var font = new Font("Segoe UI", 14)) e.Graphics.DrawString("Pay now", font, Brushes.Black, 20, 6); }
    }
    public static class Lab
    {
        [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        static Quiet Make(string name, out Control focus)
        {
            focus = null;
            switch (name)
            {
                case "own": return new Own(name, "Volume", "Slide to pay 49.99 EUR") { Report = true };
                case "quiet": return new Own(name, "Volume", "Slide to pay 49.99 EUR");
                case "drawn": return new Own(name, "Volume", "Slide to pay 7 EUR") { Drawn = true };
                case "blank": return new Own(name, "Volume", "Zoom") { Drawn = true, Blank = true };
                case "free": return new Own(name, "Volume", "Zoom");
            }
            var form = new Quiet(name);
            if (name == "forms")
                for (int i = 0; i < 2; i++)
                {
                    var bar = new TrackBar { Maximum = 100, Value = 50, Width = 300, Left = 10, Top = 10 + 80 * i, AccessibleName = i == 0 ? "Across" : "Slide to pay 5 EUR" };
                    bar.ValueChanged += delegate { form.Tell(bar.AccessibleName + "=" + bar.Value); };
                    form.Controls.Add(bar);
                }
            else
                foreach (var label in name == "icon" ? new[] { "" } : new[] { "Refresh", "Pay now" })
                {
                    var button = label.Length > 0 ? new Button() : new Painted(); var text = label.Length > 0 ? label : "painted";
                    button.Text = label; button.SetBounds(10, 10 + 60 * form.Controls.Count, 160, 40);
                    button.Click += delegate { form.Tell(text + " pressed"); };
                    form.Controls.Add(button);
                    if (focus == null || name == "pay") focus = button;
                }
            return form;
        }
        public static string Run(params string[] names)
        {
            var ready = "{\"ready\":true"; var gate = new object(); var place = 0;
            foreach (var each in names)
            {
                var name = each; var at = new Point(20 + 370 * (place % 3), 20 + 250 * (place++ / 3)); var shown = new ManualResetEvent(false);
                var thread = new Thread(() =>
                {
                    Control focus; var form = Make(name, out focus); form.Location = at;
                    form.Shown += delegate
                    {
                        SetWindowPos(form.Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); // HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
                        SetFocus((focus ?? form).Handle);
                        lock (gate) ready += ",\"" + name + "\":" + form.Handle.ToInt64();
                        shown.Set();
                    };
                    Application.Run(form);
                });
                thread.SetApartmentState(ApartmentState.STA); thread.Start(); shown.WaitOne();
            }
            return ready + "}";
        }
    }
}
'@
[Console]::WriteLine([Receivers.Lab]::Run('own', 'quiet', 'drawn', 'blank', 'free', 'forms', 'pay', 'refresh', 'icon'))
[Threading.Thread]::Sleep(-1)
