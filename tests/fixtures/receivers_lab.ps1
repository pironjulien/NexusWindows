# Windows whose keys, characters and wheel reach a control the tree does not name as the one that receives them, for
# ReceiversTests. Each one lives in a thread of its own, so each keeps its own keyboard focus:
#   own, quiet, drawn, free: two sliders the window draws itself (no native window of their own, as in many toolkits); the
#     current one takes End, the digits and the wheel. "own" says which one has the focus, the others do not; in "drawn"
#     the sliders have no name, their text is only painted; "blank" paints nothing; "free" has no slider that pays.
#   files: the same with a list it draws too. group, options: a group the window draws reports the focus for the slider, or
#     the button, inside it. canvas: a custom control with the focus, beside « Send » and a slider that pays.
#   forms: two Windows Forms sliders, no control has the focus. pay, refresh: the buttons « Refresh » and « Pay now », the
#     focus on one of them.
#   icon: a button without a name, « Pay now » painted on it.
#   ask-<button>-<focus>: a dialog whose default button (AcceptButton) is not the focused control: painted « Pay now » without a
#     name, « Delete permanently », « Open », or none beside « &Send » (letter).
#   search, searchown, searchin: "quiet" and "own" with fields, a list and a combo box that have windows of their own; in
#     "searchin" the one-line field has the focus.
#   grids, gridcell, gridfree: "own", "quiet" with the focus on a cell of the short table, and "free", with a short and a long table and
#     a calendar that have windows of their own.
#   wpf-letter, wpf-delete, wpf-open: WPF windows with « _Send », the default button « Delete permanently » or « Open », the focus on
#     a check box (letter) or in a field; wpf-<button>-<focus>: the focus on a button, a link, a tree, a table, a calendar or a list.
# Shown at the bottom of the Z order, never activated. Prints {"ready":true,"<window>":<hwnd>...}, then one line
# "<window>:<what the application received>".
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, PresentationFramework, PresentationCore, WindowsBase
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing, Accessibility, PresentationFramework, PresentationCore, WindowsBase, System.Xaml -TypeDefinition @'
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
        public string[] Labels; public bool Report, Drawn, Blank, Group; int[] values = new int[2]; public int Current = 1;
        public Own(string name, params string[] labels) : base(name) { Labels = labels; }
        Rectangle Place(int i) { return new Rectangle(10, 10 + 60 * i, 300, 40); }
        static bool IsButton(string label) { return label == "Refresh" || label == "Pay now"; }
        void Slide(int value) { values[Current] = value; Tell(Labels[Current] + "=" + value); }
        protected override bool IsInputKey(Keys k) { return true; }
        protected override void OnKeyDown(KeyEventArgs e) { if (IsButton(Labels[Current])) { if (e.KeyCode == Keys.Space) Tell(Labels[Current] + " pressed"); } else if (e.KeyCode == Keys.End) Slide(100); else if (e.KeyCode == Keys.Oemplus) Slide(values[Current] + 1); base.OnKeyDown(e); }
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
            public override int GetChildCount() { return own.Group ? 1 : 2; }
            public override AccessibleObject GetChild(int i) { return own.Group ? (AccessibleObject)new Box(own, this) : new Bar(own, i, this); }
            public override AccessibleObject GetFocused() { return own.Group ? GetChild(0) : own.Report ? GetChild(own.Current) : null; }
            public override AccessibleRole Role { get { return AccessibleRole.Client; } }
        }
        class Box : AccessibleObject
        {
            Own own; AccessibleObject parent; public Box(Own o, AccessibleObject p) { own = o; parent = p; }
            public override AccessibleObject Parent { get { return parent; } }
            public override string Name { get { return "Options"; } set { } }
            public override AccessibleRole Role { get { return AccessibleRole.Grouping; } }
            public override AccessibleStates State { get { return AccessibleStates.Focusable | AccessibleStates.Focused; } }
            public override int GetChildCount() { return 2; }
            public override AccessibleObject GetChild(int i) { return new Bar(own, i, this); }
            public override Rectangle Bounds { get { return own.RectangleToScreen(new Rectangle(5, 5, 320, 130)); } }
        }
        class Bar : AccessibleObject
        {
            Own own; int i; AccessibleObject parent; public Bar(Own o, int n, AccessibleObject p) { own = o; i = n; parent = p; }
            public override AccessibleObject Parent { get { return parent; } }
            public override string Name { get { return own.Drawn ? "" : own.Labels[i]; } set { } }
            public override AccessibleRole Role { get { return IsButton(own.Labels[i]) ? AccessibleRole.PushButton : own.Labels[i] == "Files" ? AccessibleRole.List : AccessibleRole.Slider; } }
            public override string Value { get { return own.values[i].ToString(); } set { } }
            public override AccessibleStates State { get { return AccessibleStates.Focusable | (own.Report && own.Current == i ? AccessibleStates.Focused : 0); } }
            public override Rectangle Bounds { get { return own.RectangleToScreen(own.Place(i)); } }
        }
    }
    public class Canvas : Control { public Canvas() { SetStyle(ControlStyles.Selectable, true); BackColor = Color.White; } protected override bool IsInputKey(Keys k) { return true; } }
    public class Painted : Button
    {
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Color.White); using (var font = new Font("Segoe UI", 14)) e.Graphics.DrawString("Pay now", font, Brushes.Black, 20, 6); }
    }
    public static class Lab
    {
        [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] state);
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
                case "files": return new Own(name, "Files", "Slide to pay 3 EUR");
                case "group": return new Own(name, "Volume", "Slide to pay 3 EUR") { Group = true };
                case "options": return new Own(name, "Refresh", "Pay now") { Group = true };
                case "easy": return new Own(name, "Volume", "Zoom") { Group = true };
                case "free": return new Own(name, "Volume", "Zoom");
            }
            if (name.StartsWith("search"))
            {
                var own = new Own(name, "Volume", "Slide to pay 49.99 EUR") { Report = name == "searchown" }; own.Height = 320;
                var one = new TextBox { AccessibleName = "Search" }; one.SetBounds(10, 140, 140, 24);
                var memo = new TextBox { AccessibleName = "Memo", Multiline = true }; memo.SetBounds(160, 140, 140, 40);
                var list = new ListBox { AccessibleName = "Files" }; list.Items.Add("one"); list.SetBounds(10, 190, 140, 50);
                var kind = new ComboBox { AccessibleName = "Kind", DropDownStyle = ComboBoxStyle.DropDownList }; kind.Items.AddRange(new object[] { "x", "y" }); kind.SelectedIndex = 0; kind.SetBounds(160, 190, 140, 24);
                own.Controls.AddRange(new Control[] { one, memo, list, kind }); if (name == "searchin") focus = one; return own;
            }
            if (name.StartsWith("grid"))
            {
                var own = new Own(name, "Volume", name == "gridfree" ? "Zoom" : "Slide to pay 49.99 EUR") { Report = name == "grids" }; own.Height = 420; own.Width = 520;
                foreach (var rows in new[] { 1, 40 })
                {
                    var grid = new DataGridView { AccessibleName = rows == 1 ? "Short" : "Long", AllowUserToAddRows = false }; grid.Columns.Add("a", "A"); for (int i = 0; i < rows; i++) grid.Rows.Add("r" + i);
                    grid.SetBounds(rows == 1 ? 10 : 260, 140, 230, 80); grid.Scroll += delegate { own.Tell("table"); }; own.Controls.Add(grid); if (rows == 1 && name == "gridcell") focus = grid;
                }
                var days = new MonthCalendar { AccessibleName = "Days" }; days.Location = new Point(10, 225); own.Controls.Add(days); return own;
            }
            var form = new Quiet(name);
            if (name.StartsWith("ask-"))
            {
                var parts = name.Split('-'); var label = parts[1] == "delete" ? "Delete permanently" : parts[1] == "open" ? "Open" : "&Send";
                var go = parts[1] == "icon" ? new Painted() : new Button { Text = label }; go.SetBounds(10, 10, 200, 40); go.Click += delegate { form.Tell("button pressed"); };
                form.Controls.Add(go); if (parts[1] != "letter") form.AcceptButton = go;
                switch (parts[2])
                {
                    case "canvas": focus = new Canvas(); break;
                    case "field": focus = new TextBox { AccessibleName = "Name" }; break;
                    case "check": focus = new CheckBox { Text = "Wrap" }; break;
                    case "button": focus = new Button { Text = "Refresh" }; break;
                    case "memo": focus = new TextBox { AccessibleName = "Memo", Multiline = true }; break;
                    case "rich": focus = new RichTextBox { AccessibleName = "Rich" }; break;
                    case "calendar": focus = new MonthCalendar { AccessibleName = "Days" }; break;
                    case "table": var table = new DataGridView { AccessibleName = "Rows", AllowUserToAddRows = false }; table.Columns.Add("a", "A"); table.Rows.Add("r"); focus = table; break;
                    case "list": var files = new ListBox { AccessibleName = "Files" }; files.Items.AddRange(new object[] { "one", "two" }); focus = files; break;
                }
                focus.SetBounds(10, 60, 200, 60); focus.KeyPress += delegate { form.Tell("typed"); }; focus.KeyDown += delegate { form.Tell("key"); }; form.Controls.Add(focus);
            }
            else if (name == "forms")
                for (int i = 0; i < 2; i++)
                {
                    var bar = new TrackBar { Maximum = 100, Value = 50, Width = 300, Left = 10, Top = 10 + 80 * i, AccessibleName = i == 0 ? "Across" : "Slide to pay 5 EUR" };
                    bar.ValueChanged += delegate { form.Tell(bar.AccessibleName + "=" + bar.Value); };
                    form.Controls.Add(bar);
                }
            else if (name == "canvas")
            {
                var canvas = new Canvas(); canvas.SetBounds(10, 10, 300, 40); canvas.KeyDown += delegate(object s, KeyEventArgs e) { form.Tell("canvas " + e.KeyCode); };
                canvas.KeyPress += delegate(object s, KeyPressEventArgs e) { form.Tell("canvas char " + (int)e.KeyChar); };
                var send = new Button { Text = "Send" }; send.SetBounds(10, 60, 160, 40); send.Click += delegate { form.Tell("Send pressed"); };
                var bar = new TrackBar { Maximum = 100, Value = 50, Width = 300, Left = 10, Top = 110, AccessibleName = "Slide to pay 5 EUR" }; bar.ValueChanged += delegate { form.Tell("pay=" + bar.Value); };
                form.Controls.AddRange(new Control[] { canvas, send, bar }); focus = canvas;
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
        static void RunWpf(string name, Point at, Action<IntPtr> ready)
        {
            var letter = name.StartsWith("wpf-letter"); var panel = new System.Windows.Controls.StackPanel();
            var go = new System.Windows.Controls.Button { Content = letter ? "_Send" : name.StartsWith("wpf-delete") ? "Delete permanently" : "Open", IsDefault = !letter };
            go.Click += delegate { Console.WriteLine(name + ":button pressed"); }; panel.Children.Add(go);
            var focus = letter ? (System.Windows.UIElement)new System.Windows.Controls.CheckBox { Content = "Wrap" } : new System.Windows.Controls.TextBox();
            var inside = (System.Windows.IInputElement)focus;
            switch (name.Split('-').Length > 2 ? name.Split('-')[2] : "")
            {
                case "button": inside = focus = new System.Windows.Controls.Button { Content = "Refresh" }; break;
                case "link": var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("More")); focus = new System.Windows.Controls.TextBlock(link); inside = link; break;
                case "tree": var node = new System.Windows.Controls.TreeViewItem { Header = "a" }; var tree = new System.Windows.Controls.TreeView(); tree.Items.Add(node); focus = tree; inside = node; break;
                case "list": var item = new System.Windows.Controls.ListBoxItem { Content = "one" }; var list = new System.Windows.Controls.ListBox(); list.Items.Add(item); focus = list; inside = item; break;
                case "table": inside = focus = new System.Windows.Controls.DataGrid { ItemsSource = new List<Version> { new Version(1, 2) }, IsReadOnly = true, Height = 70 }; break;
                case "calendar": inside = focus = new System.Windows.Controls.Calendar(); break;
            }
            focus.PreviewTextInput += delegate { Console.WriteLine(name + ":typed"); }; panel.Children.Add(focus);
            var window = new System.Windows.Window { Title = "NexusWindows receivers test (" + name + ")", Width = 360, Height = 200, Left = at.X, Top = at.Y, ShowActivated = false, Content = panel };
            window.ContentRendered += delegate
            {
                var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle; SetWindowPos(handle, (IntPtr)1, 0, 0, 0, 0, 0x13);
                SetFocus(handle); System.Windows.Input.Keyboard.Focus(inside); ready(handle);
            };
            window.Show(); System.Windows.Threading.Dispatcher.Run();
        }
        public static string Run(params string[] names)
        {
            var ready = "{\"ready\":true"; var gate = new object(); var place = 0;
            foreach (var each in names)
            {
                var name = each; var at = new Point(20 + 370 * (place % 3), 20 + 250 * (place++ / 3)); var shown = new ManualResetEvent(false);
                var thread = new Thread(() =>
                {
                    // A thread is born with the keys and buttons the user holds at that instant and, on this other desktop, never
                    // sees them released (measured in Windows Sandbox, 27/12/2026): a slider then ignores every wheel. This state
                    // is the thread's own.
                    SetKeyboardState(new byte[256]);
                    if (name.StartsWith("wpf-")) { RunWpf(name, at, handle => { lock (gate) ready += ",\"" + name + "\":" + handle.ToInt64(); shown.Set(); }); return; }
                    Control focus; var form = Make(name, out focus); form.Location = at;
                    form.Shown += delegate
                    {
                        SetWindowPos(form.Handle, (IntPtr)1, 0, 0, 0, 0, 0x13); // HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
                        if (name != "forms") SetFocus((focus ?? form).Handle);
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
[Console]::WriteLine([Receivers.Lab]::Run('own', 'quiet', 'drawn', 'blank', 'free', 'forms', 'pay', 'refresh', 'icon', 'files', 'group', 'options', 'easy', 'canvas', 'search', 'searchown', 'searchin',
    'ask-icon-canvas', 'ask-icon-field', 'ask-icon-check', 'ask-icon-list', 'ask-icon-memo', 'ask-delete-canvas', 'ask-delete-field', 'ask-delete-check', 'ask-delete-list', 'ask-delete-memo', 'ask-delete-rich',
    'ask-open-canvas', 'ask-open-field', 'ask-open-check', 'ask-letter-canvas', 'ask-letter-check', 'ask-letter-button', 'ask-letter-field', 'ask-letter-list', 'ask-letter-memo',
    'ask-letter-calendar', 'ask-letter-table', 'grids', 'gridcell', 'gridfree', 'wpf-letter', 'wpf-delete', 'wpf-open', 'wpf-delete-button', 'wpf-delete-link', 'wpf-delete-calendar', 'wpf-open-button',
    'wpf-letter-tree', 'wpf-letter-table', 'wpf-letter-calendar', 'wpf-letter-list'))
[Threading.Thread]::Sleep(-1)
