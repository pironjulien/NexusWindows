// A drag in the background on Paint's drawing canvas (WindowsAgentArena's VM, Paint 11.2302, 26/12/2026: refused until then
// although the canvas follows posted moves), and what else kept a Paint task from ending: a split button published as a
// radio button, lit but not chosen; the keypad's keys; a slider that no step could set. The drag and the slider run on real
// windows of this test host, started under Paint's name on a desktop of its own: nothing shows on the user's.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

public unsafe partial class CanvasDragTests
{
    const string ChildVariable = "NEXUS_TEST_CANVAS_DRAG";

    [Fact]
    public void A_drag_draws_on_paints_canvas_and_a_classic_slider_tells_its_parent()
    {
        var answer = OtherDesktop.Run(typeof(CanvasDragTests), nameof(Child_on_the_other_desktop), ChildVariable, processName: "mspaint");
        var log = answer.ToJsonString();
        var drawn = answer["drag"]!;
        Assert.True((string?)drawn["effect"] == "applied", log);
        Assert.EndsWith(Pointer.DragReadBack, (string)drawn["mechanism"]!);
        Assert.Equal(1, (int)drawn["downs"]!);
        Assert.Equal(1, (int)drawn["ups"]!);
        Assert.True((int)drawn["heldMoves"]! >= 8, log);
        Assert.Equal("none", (string?)answer["deaf"]!["effect"]); // a canvas that draws nothing is never announced as drawn
        Assert.Equal(1, (int)answer["deaf"]!["ups"]!); // the button is released all the same
        // What blinks by itself, a caret or a selection's outline, is no drawing; a stroke among it still is.
        foreach (var blinking in answer["blinking"]!.AsArray()) Assert.True((string?)blinking!["effect"] == "none", log);
        Assert.True((string?)answer["drawnWhileBlinking"]!["effect"] == "applied", log);
        // The real mouse's moves wait behind posted messages, like a timer's: none may come while the button is held. One may
        // still slip in when this process is held up in the middle of its posts; with a pause between them, all three did.
        Assert.True(answer["uninterrupted"]!.AsArray().Count(drag => (int)drag!["between"]! == 0) >= 2, log);
        // A line pulled to another place and back is drawn along the drag too: never a clean success.
        Assert.True((string?)answer["strayed"]!["effect"] == "sent", log);
        Assert.EndsWith(Pointer.DragStrayed, (string)answer["strayed"]!["mechanism"]!);
        // A hollow shape moved by its empty inside changes nothing along the drag: said moved, never « did not change ».
        Assert.True((string?)answer["nudged"]!["effect"] == "applied", log);
        Assert.EndsWith(Pointer.DragMoved, (string)answer["nudged"]!["mechanism"]!);
        // And what changes elsewhere without being such a move is said to have changed.
        Assert.True((string?)answer["elsewhereOnTheCanvas"]!["effect"] == "sent", log);
        Assert.EndsWith(Pointer.DragPartly, (string)answer["elsewhereOnTheCanvas"]!["mechanism"]!);
        Assert.Contains("Paint's drawing canvas is not under both points", (string)answer["outside"]!["error"]!);
        Assert.Equal(0, (int)answer["outside"]!["downs"]!);
        Assert.Equal("applied", (string?)answer["slider"]!["effect"]);
        Assert.Equal(37, (int)answer["slider"]!["position"]!);
        Assert.Equal([4, 8], answer["slider"]!["told"]!.AsArray().Select(n => (int)n!)); // TB_THUMBPOSITION, TB_ENDTRACK
        Assert.Contains("from 10 to 60", (string)answer["sliderOutside"]!["error"]!);
        Assert.Equal(37, (int)answer["sliderOutside"]!["position"]!);
        // Paint's ribbon: refused before anything is sent, with the advice that fits the click.
        Assert.Contains("aim at the element itself", (string)answer["ribbon"]!["error"]!);
        Assert.Contains("right or double click", (string)answer["ribbonRight"]!["error"]!);
        Assert.Contains("right or double click", (string)answer["ribbonDouble"]!["error"]!);
        foreach (var click in new[] { "ribbon", "ribbonRight", "ribbonDouble" }) Assert.Equal(0, (int)answer[click]!["downs"]!);
        // The same surface in another application was not measured: posted, as before.
        Assert.Equal("sent", (string?)answer["elsewhere"]!["effect"]);
        Assert.Equal(1, (int)answer["elsewhere"]!["downs"]!);
    }

    [Theory]
    [InlineData("Afx:00007FF63FA30000:8", "MSPaintView", true)]
    [InlineData("Afx:00007FF63FA30000:8", "MSPaintApp", false)]
    [InlineData("Microsoft.UI.Content.DesktopChildSiteBridge", "MSPaintApp", false)] // Paint 11.2609: ignores posted input
    [InlineData("Windows.UI.Composition.DesktopWindowContentBridge", "MSPaintApp", false)] // the ribbon
    public void Only_paints_own_canvas_takes_a_posted_drag(string window, string parent, bool canvas) => Assert.Equal(canvas, Pointer.IsDrawingCanvas(window, parent));

    [Theory]
    [InlineData("Windows.UI.Composition.DesktopWindowContentBridge", true)]
    [InlineData("Microsoft.UI.Content.DesktopChildSiteBridge", true)]
    [InlineData("Afx:00007FF63FA30000:8", false)]
    [InlineData("Chrome_RenderWidgetHostHWND", false)]
    [InlineData("DirectUIHWND", false)]
    public void A_xaml_surface_in_a_classic_window_ignores_posted_clicks(string window, bool ignored) => Assert.Equal(ignored, Pointer.XamlSurface(window));

    // A window captured once half repainted while it is at rest (28/12/2026, under load) had its whole shape set aside as
    // moving by itself: moved as asked, it was said « not all along the drag ». What blinks or marches still is.
    [Fact]
    public void A_single_half_repainted_reading_before_the_drag_is_no_movement()
    {
        static byte[] Row(params int[] lit) { var pixels = new byte[40]; foreach (var i in lit) pixels[i * 4] = 255; return pixels; }
        static (string Moving, bool Doubtful, byte[] Last) Read(int every, params byte[][] readings)
        {
            var still = new Pointer.StillReading(readings[0], 0, 265);
            for (var i = 1; i < readings.Length; i++) still.Add(readings[i], i * every);
            return (string.Concat(still.Moving.Select(moves => moves ? '1' : '0')), still.Doubtful, still.Last);
        }
        const string none = "0000000000", shape = "0011100000";
        byte[] whole = Row(2, 3, 4), torn = Row();
        Assert.Equal((none, false, whole), Read(90, whole, whole, torn, whole, whole));
        Assert.True(Read(90, whole, whole, torn).Doubtful); // the last one read: one more says which it is
        Assert.Equal((shape, false, torn), Read(90, whole, whole, torn, torn)); // it stayed
        Assert.Equal((shape, false, whole), Read(90, whole, torn, whole, torn, whole)); // it came back: it blinks
        Assert.Equal(shape, Read(200, whole, whole, torn, whole).Moving); // as long as a blink may last
        Assert.Equal("0111000000", Read(90, Row(1), Row(2), Row(3)).Moving); // it marches
        // A shape repainted badly once beside a caret: only the caret moves by itself.
        byte[] Caret(byte[] picture) { var with = (byte[])picture.Clone(); with[9 * 4] = 255; return with; }
        Assert.Equal("0000000001", Read(90, whole, Caret(whole), Caret(whole), Caret(torn), Caret(whole), whole).Moving);
    }

    // Changed pixels prove a drag only when they reach over it, and only where nothing moved by itself before it.
    [Fact]
    public void The_canvas_proves_a_drag_only_where_it_changed_along_it()
    {
        const int width = 100, height = 80;
        (byte[] Pixels, Win32.Rect Area) Picture(params (int X, int Y)[] marks)
        {
            var pixels = new byte[width * height * 4];
            foreach (var (x, y) in marks) pixels[(y * width + x) * 4] = 255;
            return (pixels, new Win32.Rect { Left = 500, Top = 300, Right = 500 + width, Bottom = 300 + height });
        }
        var blank = Picture();
        (bool, bool) Along((byte[] Pixels, Win32.Rect Area) still, (byte[] Pixels, Win32.Rect Area) before, (byte[] Pixels, Win32.Rect Area) after, int x, int y, int toX, int toY)
        {
            var moving = new bool[width * height];
            Pointer.MarkMoving(moving, still.Pixels, before.Pixels);
            return Pointer.DrawnAlong(moving, before, after, x, y, toX, toY);
        }
        var line = Picture([.. Enumerable.Range(0, 41).Select(i => (10 + i, 10 + i))]);
        Assert.Equal((true, true), Along(blank, blank, line, 510, 310, 550, 350));
        Assert.Equal((true, true), Along(blank, blank, line, 550, 350, 510, 310)); // the other way
        Assert.Equal((false, false), Along(blank, blank, blank, 510, 310, 550, 350));
        Assert.Equal((true, false), Along(blank, blank, Picture((10, 10), (11, 11)), 510, 310, 550, 350)); // a dot
        Assert.Equal((false, false), Along(blank, blank, Picture((90, 70)), 510, 310, 550, 350)); // elsewhere
        Assert.Equal((false, false), Along(line, blank, line, 510, 310, 550, 350)); // blinking before the drag
        // A window read half repainted, back as it was at the next read, is no drawing; one that stays is.
        Assert.Equal((false, false), Pointer.DrawnAlong(Pointer.Unsteady(new bool[width * height], line, blank), blank, blank, 510, 310, 550, 350));
        Assert.Equal((true, true), Pointer.DrawnAlong(Pointer.Unsteady(new bool[width * height], line, line), blank, line, 510, 310, 550, 350));
        var moved = blank; moved.Area.Left++;
        Assert.Equal((false, false), Along(blank, blank, moved, 510, 310, 550, 350));
    }

    // A freehand stroke is compared with the line asked; what follows no line (shapes, selections) or is wide is not astray.
    [Fact]
    public void A_stroke_that_left_its_path_is_told_from_a_shape_a_selection_and_a_thick_brush()
    {
        const int width = 400, height = 300, x = 60, y = 60, toX = 260, toY = 160;
        var frame = new Win32.Rect { Left = 500, Top = 300, Right = 500 + width, Bottom = 300 + height };
        var sheet = new Win32.Rect { Left = 510, Top = 320, Right = 880, Bottom = 590 };
        byte[] Blank() => [.. Enumerable.Repeat((byte)255, width * height * 4)];
        void Dot(byte[] picture, double column, double row, double thick, byte colour)
        {
            for (var j = (int)(row - thick); j <= row + thick; j++)
                for (var i = (int)(column - thick); i <= column + thick; i++)
                    if (i >= 0 && j >= 0 && i < width && j < height && (i - column) * (i - column) + (j - row) * (j - row) <= thick * thick) Array.Fill(picture, colour, (j * width + i) * 4, 3);
        }
        byte[] Lines(byte[] picture, double thick, byte colour, params (int X, int Y)[] points)
        {
            foreach (var (from, to) in points.Zip(points.Skip(1)))
                for (int i = 0, steps = Math.Max(1, 2 * Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y))); i <= steps; i++)
                    Dot(picture, from.X + (to.X - from.X) * (double)i / steps, from.Y + (to.Y - from.Y) * (double)i / steps, thick, colour);
            return picture;
        }
        byte[] Filled(int left, int top, int right, int bottom) { var picture = Blank(); for (var row = top; row <= bottom; row++) Array.Fill(picture, (byte)0, (row * width + left) * 4, (right - left + 1) * 4); return picture; }
        byte[] Ellipse(double thick, int to) { var picture = Blank(); for (var angle = 0.0; angle < 2 * Math.PI; angle += 0.004) Dot(picture, (x + toX) / 2 + Math.Cos(angle) * (toX - x) / 2, (y + to) / 2.0 + Math.Sin(angle) * (to - y) / 2, thick, 0); return picture; }
        bool Strayed(byte[] before, byte[] after, int endY = toY) =>
            Pointer.Strayed(new bool[width * height], (before, frame), (after, frame), sheet, 500 + x, 300 + y, 500 + toX, 300 + endY);

        // The trial of 27/12/2026: right after its start the line goes to the pointer, at the canvas's edge, and comes back.
        foreach (var thick in new[] { 0.5, 1.5, 4, 12 })
        {
            Assert.False(Strayed(Blank(), Lines(Blank(), thick, 0, (x, y), (toX, toY))), $"clean, {thick}");
            Assert.True(Strayed(Blank(), Lines(Blank(), thick, 0, (x, y), (76, 68), (379, 50), (84, 72), (toX, toY))), $"to the edge, {thick}");
            Assert.True(Strayed(Blank(), Lines(Blank(), thick, 0, (x, y), (160, 110), (90, 250), (164, 112), (toX, toY))), $"below, {thick}");
        }
        Assert.True(Strayed(Blank(), Lines(Blank(), 1.5, 0, (x, y), (160, 110), (200, 84), (164, 112), (toX, toY)))); // within the rectangle of the drag
        Assert.True(Strayed(Blank(), Lines(Blank(), 1.5, 0, (x, y), (toX, toY), (340, 200)))); // past its end
        // Over a line already there, of the same colour; and an eraser.
        var half = Lines(Blank(), 1.5, 0, (x, y), (160, 110));
        Assert.False(Strayed(half, Lines((byte[])half.Clone(), 1.5, 0, (x, y), (toX, toY))));
        Assert.True(Strayed(half, Lines((byte[])half.Clone(), 1.5, 0, (x, y), (200, 130), (379, 50), (204, 132), (toX, toY))));
        Assert.True(Strayed(Filled(20, 30, 390, 280), Lines(Filled(20, 30, 390, 280), 4, 255, (x, y), (160, 110), (90, 250), (164, 112), (toX, toY))));
        // Shapes and selections, outlined or filled, large or flat, a right triangle whose long side is the line included.
        foreach (var endY in new[] { toY, y + 60, y + 30, y + 17, y + 8, y })
        {
            foreach (var thick in new[] { 0.5, 2.5, 4 })
            {
                Assert.False(Strayed(Blank(), Lines(Blank(), thick, 0, (x, y), (toX, y), (toX, endY), (x, endY), (x, y)), endY), $"rectangle to {endY}, {thick}");
                Assert.False(Strayed(Blank(), Lines(Blank(), thick, 0, (x, y), (x, endY), (toX, endY), (x, y)), endY), $"triangle to {endY}, {thick}");
                Assert.False(Strayed(Blank(), Ellipse(thick, endY), endY), $"ellipse to {endY}, {thick}");
            }
            Assert.False(Strayed(Blank(), Filled(x, y, toX, endY), endY), $"filled to {endY}");
        }
        // The tip of the brush, shown under the real pointer, is no line, near the stroke or far from it; a longer mark is.
        foreach (var thick in new[] { 1.5, 4 })
        {
            Assert.False(Strayed(Lines(Blank(), thick, 0, (340, 220)), Lines(Lines(Blank(), thick, 0, (x, y), (toX, toY)), thick, 0, (120, 230))), $"tip, {thick}");
            Assert.False(Strayed(Blank(), Lines(Lines(Blank(), thick, 0, (x, y), (toX, toY)), thick, 0, (150, 130 + (int)(2 * thick)))), $"tip beside, {thick}");
            Assert.True(Strayed(Blank(), Lines(Lines(Blank(), thick, 0, (x, y), (toX, toY)), thick, 0, (120, 230), (160, 230))), $"line apart, {thick}");
        }
        // Drawn beside a shape still selected, or from its corner: its frame (white and grey dashes, one point thick, along its
        // outline or around it) and its handles leave.
        foreach (var outside in new[] { 0, 6 })
        {
            var shape = Lines(Blank(), 2, 0, (x, y), (x, 200), (220, 200), (220, y), (x, y));
            var framed = (byte[])shape.Clone();
            for (var at = -outside; at <= 160 + outside; at++)
            {
                var (dash, down) = ((byte)(at / 4 % 2 == 0 ? 255 : 80), Math.Min(y + at, 200 + outside));
                foreach (var (column, row) in new[] { (x + at, y - outside), (x + at, 200 + outside), (x - outside, down), (220 + outside, down) }) Dot(framed, column, row, 0, dash);
            }
            foreach (var column in new[] { x - outside, 140, 220 + outside })
                foreach (var row in new[] { y - outside, 130, 200 + outside })
                    if ((column, row) != (140, 130)) { Dot(framed, column, row, 3, 80); Dot(framed, column, row, 2, 255); }
            Assert.False(Strayed(framed, Lines((byte[])shape.Clone(), 1.5, 0, (x, y), (toX, toY))), $"from the corner, {outside}");
            foreach (var thick in new[] { 0.5, 2 })
                Assert.False(Pointer.Strayed(new bool[width * height], (framed, frame), (Lines((byte[])shape.Clone(), thick, 0, (x, 230), (toX, 230), (toX, 250), (x, 250), (x, 230)), frame), sheet, 500 + x, 530, 500 + toX, 550), $"flat shape below, {outside}, {thick}");
            Assert.True(Strayed(framed, Lines((byte[])shape.Clone(), 1.5, 0, (x, y), (160, 110), (90, 250), (164, 112), (toX, toY))), $"astray, {outside}");
        }
        // The airbrush: specks along the line, and a few where it was pulled to.
        byte[] Specks(byte[] picture, int column, int row) { foreach (var (across, down) in new[] { (-3, 1), (0, -2), (2, 3), (4, -1), (-1, 4) }) Dot(picture, column + across, row + down, 0, 60); return picture; }
        var sprayed = Blank();
        for (var at = 0; at <= 20; at++) Specks(sprayed, x + (toX - x) * at / 20, y + (toY - y) * at / 20);
        Assert.False(Strayed(Blank(), sprayed));
        Assert.True(Strayed(Blank(), Specks((byte[])sprayed.Clone(), 340, 220)));
        // Outside the canvas (the ribbon, the status bar), nothing is the stroke's.
        Assert.False(Strayed(Blank(), Lines(Lines(Blank(), 1.5, 0, (x, y), (toX, toY)), 2, 0, (20, 8), (380, 8))));
        // What moved by itself before the gesture proves nothing against it either.
        var away = Lines(Blank(), 1.5, 0, (x, y), (76, 68), (379, 50), (84, 72), (toX, toY));
        var moving = new bool[width * height];
        Pointer.MarkMoving(moving, Lines(Blank(), 1.5, 0, (x, y), (toX, toY)), away);
        Assert.False(Pointer.Strayed(moving, (Blank(), frame), (away, frame), sheet, 500 + x, 300 + y, 500 + toX, 300 + toY));
    }

    // What a drag moved is found again at its distance; a stroke, an eraser or a new shape is not, and a change away from the
    // drag is seen wherever it is, the brush's tip under the real pointer aside.
    [Fact]
    public void A_moved_selection_is_told_from_a_drawing_and_any_change_on_the_canvas_is_seen()
    {
        const int width = 400, height = 300;
        var frame = new Win32.Rect { Left = 500, Top = 300, Right = 500 + width, Bottom = 300 + height };
        var sheet = new Win32.Rect { Left = 510, Top = 320, Right = 880, Bottom = 590 };
        byte[] Blank() => [.. Enumerable.Repeat((byte)255, width * height * 4)];
        void Dot(byte[] picture, int column, int row, int half, byte colour)
        {
            for (var j = row - half; j <= row + half; j++) if (j is >= 0 and < height) Array.Fill(picture, colour, (j * width + column - half) * 4, (2 * half + 1) * 4);
        }
        byte[] Draw(byte[] picture, int half, byte colour, int byX, int byY, params (int X, int Y)[] points)
        {
            foreach (var (from, to) in points.Zip(points.Skip(1)))
                for (int i = 0, steps = Math.Max(1, Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y))); i <= steps; i++)
                    Dot(picture, byX + from.X + (to.X - from.X) * i / steps, byY + from.Y + (to.Y - from.Y) * i / steps, half, colour);
            return picture;
        }
        (int X, int Y)[] Box(int left, int top, int right, int bottom) => [(left, top), (right, top), (right, bottom), (left, bottom), (left, top)];
        // The selection's frame: grey dashes in step with the screen, and handles that move with it.
        byte[] Framed(byte[] picture, int left, int top, int right, int bottom)
        {
            for (var column = left; column <= right; column++) if (column / 4 % 2 == 0) { Dot(picture, column, top, 0, 80); Dot(picture, column, bottom, 0, 80); }
            for (var row = top; row <= bottom; row++) if (row / 4 % 2 == 0) { Dot(picture, left, row, 0, 80); Dot(picture, right, row, 0, 80); }
            foreach (var column in new[] { left, (left + right) / 2, right })
                foreach (var row in new[] { top, (top + bottom) / 2, bottom })
                    if ((column, row) != ((left + right) / 2, (top + bottom) / 2)) { Dot(picture, column, row, 3, 80); Dot(picture, column, row, 2, 255); }
            return picture;
        }
        bool Moved(byte[] before, byte[] after, int byX, int byY) => Pointer.Moved(new bool[width * height], (before, frame), (after, frame), sheet, byX, byY);
        bool Marked(byte[] before, byte[] after, params (int X, int Y)[] pointers) =>
            Pointer.Marked(new bool[width * height], (before, frame), (after, frame), sheet, [.. pointers.Select(at => new Win32.Point { X = 500 + at.X, Y = 300 + at.Y })]);
        bool Strayed(byte[] before, byte[] after, int x, int y, int toX, int toY) =>
            Pointer.Strayed(new bool[width * height], (before, frame), (after, frame), sheet, 500 + x, 300 + y, 500 + toX, 300 + toY);

        // The two reports of 27/12/2026: a hollow rectangle moved a short way by its inside, and a house moved along one of its
        // own lines, which passed for a line astray.
        var rectangle = Framed(Draw(Blank(), 2, 0, 0, 0, Box(60, 60, 200, 160)), 54, 54, 206, 166);
        var nudged = Framed(Draw(Blank(), 2, 0, 30, 15, Box(60, 60, 200, 160)), 84, 69, 236, 181);
        Assert.Equal((false, false), Pointer.DrawnAlong(new bool[width * height], (rectangle, frame), (nudged, frame), 620, 405, 650, 420));
        Assert.True(Marked(rectangle, nudged));
        Assert.True(Moved(rectangle, nudged, 30, 15));
        // Moved around the real pointer, its two outlines are one mark that passed for the brush's tip: « did not change », 7 times
        // in 7. The same in a smaller one, off its centre.
        foreach (var (right, bottom, byX, byY) in new[] { (200, 160, 30, 15), (160, 120, 20, 12) })
        {
            byte[] was = Draw(Blank(), 2, 0, 0, 0, Box(60, 60, right, bottom)), now = Draw(Blank(), 2, 0, byX, byY, Box(60, 60, right, bottom));
            int middleX = (60 + right + byX) / 2, middleY = (60 + bottom + byY) / 2;
            foreach (var at in new[] { (middleX, middleY), (middleX - 10, middleY - 6), (middleX + 20, middleY + 5) }) Assert.True(Marked(was, now, at), $"{right} x {bottom}, pointer at {at}");
            Assert.True(Moved(was, now, byX, byY));
        }
        (int X, int Y)[] house = [(60, 110), (160, 110), (160, 180), (60, 180), (60, 110), (110, 60), (160, 110)];
        byte[] House(int byX, int byY) => Framed(Draw(Blank(), 2, 0, byX, byY, house), 50 + byX, 50 + byY, 170 + byX, 190 + byY);
        Assert.True(Strayed(House(0, 0), House(100, 0), 70, 110, 170, 110)); // what the change alone looks like
        foreach (var (byX, byY) in new[] { (100, 0), (60, -30), (20, 10), (0, 60), (150, 90) }) Assert.True(Moved(House(0, 0), House(byX, byY), byX, byY), $"house by {byX}, {byY}");
        Assert.True(Moved(House(0, 0), House(61, 31), 60, 30)); // a zoomed canvas rounds
        Assert.False(Moved(House(0, 0), House(100, 0), 60, 30)); // moved, but not where asked

        // Strokes, astray or not, on blank paper or over a drawing, an eraser, a shape: nothing moved.
        (int X, int Y)[] line = [(60, 60), (260, 160)], astray = [(60, 60), (76, 68), (379, 50), (84, 72), (260, 160)];
        foreach (var points in new[] { line, astray, Box(60, 60, 260, 160) })
            foreach (var half in new[] { 0, 2, 6 })
                foreach (var colour in new byte[] { 0, 120, 255 })
                    foreach (var before in new[] { Blank(), House(0, 0), Draw(Blank(), 60, 0, 0, 0, (90, 110), (300, 110)) })
                        Assert.False(Moved(before, Draw((byte[])before.Clone(), half, colour, 0, 0, points), 200, 100), $"{points.Length} points, {half}, {colour}");
        // A shape drawn from the corner of an equal one still selected: only the frame moved.
        foreach (var half in new[] { 0, 2 })
        {
            var first = Draw(Blank(), half, 0, 0, 0, Box(60, 60, 140, 120));
            var second = Draw((byte[])first.Clone(), half, 0, 80, 60, Box(60, 60, 140, 120));
            Assert.False(Moved(Framed(first, 54, 54, 146, 126), Framed(second, 134, 114, 226, 186), 80, 60), $"staircase, {half}");
        }

        // An edge pulled by its handle moves with the drag too.
        Assert.True(Moved(Draw(Blank(), 2, 0, 0, 0, Box(60, 60, 200, 160)), Draw(Blank(), 2, 0, 0, 0, Box(60, 60, 220, 160)), 20, 0));

        // The brush's tip under the real pointer is no change of the drag's; the same mark elsewhere, or a longer one, is.
        var tip = Draw(Blank(), 5, 0, 0, 0, (300, 200), (300, 200));
        Assert.False(Marked(Blank(), Blank()));
        Assert.False(Marked(Blank(), tip, (302, 199)));
        Assert.False(Marked(tip, Blank(), (20, 40), (302, 199))); // it left
        Assert.True(Marked(Blank(), tip, (330, 200)));
        Assert.True(Marked(Blank(), Draw(tip, 1, 0, 0, 0, (300, 200), (360, 200)), (300, 200)));
        Assert.False(Marked(Blank(), Draw(Blank(), 2, 0, 0, 0, (20, 8), (380, 8)))); // the ribbon
    }

    [Fact]
    public void A_drag_read_back_is_verified_and_an_unchanged_canvas_says_so()
    {
        var step = new JsonObject { ["kind"] = "drag" };
        JsonObject Judged(string mechanism, string effect) => McpServer.NativeResultWithoutProofRead(step, new JsonObject { ["mechanism"] = mechanism, ["effect"] = effect }, null)!;
        Assert.Equal("verified", (string?)Judged("posted left button drag, " + Pointer.DragReadBack, "applied")["status"]);
        var unchanged = Judged("posted left button drag, " + Pointer.DragUnchanged, "none");
        Assert.Equal("sent-unconfirmed", (string?)unchanged["status"]);
        Assert.Contains("did not change", (string)unchanged["message"]!);
        var strayed = Judged("posted left button drag, " + Pointer.DragStrayed, "sent");
        Assert.Equal("sent-unconfirmed", (string?)strayed["status"]);
        Assert.Contains("away from it", (string)strayed["message"]!);
        // A selection moved may look the same: the sentence names it, and Undo only for a wrong result.
        Assert.Contains("normal if the drag moved or resized a selection or a shape", (string)strayed["message"]!);
        Assert.Contains("only if it is wrong, Undo (Ctrl+Z)", (string)strayed["message"]!);
        var partly = Judged("posted left button drag, " + Pointer.DragPartly, "sent");
        Assert.Equal("sent-unconfirmed", (string?)partly["status"]);
        Assert.Contains("The canvas changed, but not all along the drag", (string)partly["message"]!);
        var moved = Judged("posted left button drag, " + Pointer.DragMoved, "applied");
        Assert.Equal("verified", (string?)moved["status"]);
        Assert.Contains("moved what it held", (string)moved["message"]!);
        // A postcondition given by the caller is always read.
        Assert.Null(McpServer.NativeResultWithoutProofRead(new JsonObject { ["kind"] = "drag", ["expect"] = new JsonObject() },
            new JsonObject { ["mechanism"] = Pointer.DragReadBack, ["effect"] = "applied" }, null));
    }

    // Paint's Brushes and Select: ✓ « checked » while Eraser stayed the tool, and every stroke after it drew nothing.
    [Theory]
    [InlineData("radio", "XAML", true, true, true)]
    [InlineData("radio", "XAML", true, false, false)] // a plain radio button is chosen
    [InlineData("radio", "XAML", false, true, false)]
    [InlineData("listitem", "XAML", true, true, false)]
    [InlineData("radio", "Win32", true, true, false)]
    [InlineData("radio", "Chrome", true, true, false)]
    public void A_split_button_published_as_a_radio_button_is_invoked(string role, string framework, bool invoke, bool expandable, bool split) =>
        Assert.Equal(split, Program.SplitRadio(new Node
        {
            Role = role, Name = "Brushes", AutomationId = "", Description = "", RuntimeId = [1], Ancestors = [], Bounds = [0, 0, 10, 10],
            FrameworkId = framework, HasInvoke = invoke, Expanded = expandable ? false : null,
        }));

    [Theory]
    [InlineData("ctrl+add", "ctrl+add", 0x6B)]
    [InlineData("ctrl+numpadadd", "ctrl+add", 0x6B)]
    [InlineData("ctrl+numpad_plus", "ctrl+add", 0x6B)]
    [InlineData("KP_Subtract", "subtract", 0x6D)]
    [InlineData("numpad5", "numpad5", 0x65)]
    [InlineData("num0", "numpad0", 0x60)]
    [InlineData("divide", "divide", 0x6F)]
    [InlineData("ctrl+plus", "ctrl+plus", 0xBB)] // the main keyboard's, unchanged
    [InlineData("numlock", "numlock", 0x90)]
    public void The_keypads_keys_have_their_usual_names(string spec, string canonical, int key)
    {
        Assert.Equal(canonical, McpServer.NormalizeKeyChord(spec));
        Assert.Equal(key, Keys.ParseCore(spec, false, _ => -1).Vk);
        Assert.Equal(key, Cdp.ParseDomKey(canonical).Vk);
    }

    // The keypad's Enter is judged like Enter: it submits.
    [Theory]
    [InlineData("numpadenter")]
    [InlineData("kp_enter")]
    public void The_keypads_enter_stays_guarded(string spec)
    {
        Assert.Equal("enter", McpServer.NormalizeKeyChord(spec));
        Assert.Equal(["submit"], GardeFous.KeyKinds(McpServer.NormalizeKeyChord(spec)));
    }

    // Does nothing in a normal run: only the first test starts it, under Paint's name and on its own desktop.
    [Fact]
    public void Child_on_the_other_desktop()
    {
        if (Environment.GetEnvironmentVariable(ChildVariable) is not { Length: > 0 } report) return;
        nint root = 0, canvas = 0, slider = 0, other = 0, boxes = 0;
        uint thread = 0;
        using var ready = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            thread = GetCurrentThreadId();
            InitCommonControls();
            foreach (var name in new[] { "MSPaintApp", "MSPaintView", "Afx:Nexus:8", "NexusOtherApp", "Microsoft.UI.Content.DesktopChildSiteBridge" })
                fixed (char* text = name)
                {
                    var cls = new WindowClass { Procedure = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint>)&Procedure, Instance = GetModuleHandleW(0), Name = (nint)text, Background = 6 };
                    _ = RegisterClassW(&cls);
                }
            var instance = GetModuleHandleW(0);
            root = CreateWindowExW(0, "MSPaintApp", "Untitled - Paint", 0x00CF0000u, 100, 100, 500, 400, 0, 0, instance, 0);
            var view = CreateWindowExW(0, "MSPaintView", "", 0x50000000u, 0, 60, 480, 300, root, 1, instance, 0);
            canvas = CreateWindowExW(0, "Afx:Nexus:8", "", 0x50000000u, 0, 0, 480, 300, view, 2, instance, 0);
            slider = CreateWindowExW(0, "msctls_trackbar32", "", 0x50000000u, 0, 0, 200, 40, root, 3, instance, 0);
            _ = SendMessageW(slider, 0x0406 /* TBM_SETRANGE */, 1, 60 << 16 | 10);
            _ = CreateWindowExW(0, "Microsoft.UI.Content.DesktopChildSiteBridge", "", 0x50000000u, 240, 0, 240, 50, root, 4, instance, 0);
            other = CreateWindowExW(0, "NexusOtherApp", "Other", 0x00CF0000u, 700, 100, 500, 400, 0, 0, instance, 0);
            _ = CreateWindowExW(0, "Microsoft.UI.Content.DesktopChildSiteBridge", "", 0x50000000u, 0, 0, 480, 360, other, 1, instance, 0);
            // A window in the screen's own pixels, as Paint is: Windows does not stretch it, and what moves in it stays the same.
            var context = Win32.SetThreadDpiAwarenessContext(-4);
            boxes = CreateWindowExW(0, "MSPaintApp", "Boxes - Paint", 0x00CF0000u, 100, 550, 520, 400, 0, 0, instance, 0);
            boxCanvas = CreateWindowExW(0, "Afx:Nexus:8", "", 0x50000000u, 0, 0, 480, 300, CreateWindowExW(0, "MSPaintView", "", 0x50000000u, 0, 50, 480, 300, boxes, 1, instance, 0), 2, instance, 0);
            if (context != 0) _ = Win32.SetThreadDpiAwarenessContext(context);
            _ = SetTimer(canvas, 1, 500, 0);
            _ = ShowWindow(root, 4 /* SW_SHOWNOACTIVATE */);
            _ = ShowWindow(other, 4);
            _ = ShowWindow(boxes, 4);
            ready.Set();
            while (GetMessageW(out var message, 0, 0, 0) > 0) _ = DispatchMessageW(ref message);
            _ = DestroyWindow(root);
            _ = DestroyWindow(other);
            _ = DestroyWindow(boxes);
        });
        owner.Start();
        ready.Wait(TestContext.Current.CancellationToken);
        Thread.Sleep(300);
        JsonObject Attempt(Func<Outcome> act)
        {
            downs = ups = heldMoves = 0;
            var result = new JsonObject();
            try { var outcome = act(); result["effect"] = outcome.Effect; result["mechanism"] = outcome.Mechanism; }
            catch (Exception error) { result["error"] = error.Message; }
            Thread.Sleep(100);
            result["downs"] = downs; result["ups"] = ups; result["heldMoves"] = heldMoves;
            return result;
        }
        var frame = Capture.Area(root)!.Value;
        int[] bounds = [frame.Left, frame.Top, frame.Width, frame.Height];
        // Fractions of the window, whatever the screen's scale.
        int X(double part) => frame.Left + (int)(frame.Width * part);
        int Y(double part) => frame.Top + (int)(frame.Height * part);
        JsonObject Drag(double x, double y, double toX, double toY) =>
            Attempt(() => Pointer.Act(root, "drag", X(x), Y(y), bounds, "left", 1, 0, 0, () => { }, X(toX), Y(toY)));
        var answer = new JsonObject { ["drag"] = Drag(0.2, 0.45, 0.6, 0.75) };
        deaf = true;
        answer["deaf"] = Drag(0.6, 0.45, 0.8, 0.6);
        blinks = true;
        answer["blinking"] = new JsonArray([.. Enumerable.Range(0, 3).Select(_ => (JsonNode)Drag(0.2, 0.45, 0.6, 0.75))]);
        deaf = false;
        answer["drawnWhileBlinking"] = Drag(0.6, 0.45, 0.2, 0.75);
        blinks = false;
        ticks = true;
        _ = SetTimer(canvas, 2, 10, 0);
        answer["uninterrupted"] = new JsonArray([.. Enumerable.Range(0, 3).Select(_ => { between = 0; var drag = Drag(0.2, 0.45, 0.6, 0.75); drag["between"] = between; return (JsonNode)drag; })]);
        ticks = false;
        strays = true;
        answer["strayed"] = Drag(0.6, 0.45, 0.2, 0.75);
        strays = false;
        var place = Capture.Area(boxes)!.Value;
        JsonObject Nudge() => Attempt(() => Pointer.Act(boxes, "drag", place.Left + 200, place.Top + 220, [place.Left, place.Top, place.Width, place.Height], "left", 1, 0, 0, () => { }, place.Left + 230, place.Top + 235));
        answer["nudged"] = Nudge();
        slips = true;
        answer["elsewhereOnTheCanvas"] = Nudge();
        JsonObject Click(nint window, double x, double y, string button, int count)
        {
            var area = Capture.Area(window)!.Value;
            return Attempt(() => Pointer.Act(window, "click", area.Left + (int)(area.Width * x), area.Top + (int)(area.Height * y), [area.Left, area.Top, area.Width, area.Height], button, count, 0, 0, () => { }));
        }
        answer["ribbon"] = Click(root, 0.7, 0.13, "left", 1);
        answer["ribbonRight"] = Click(root, 0.7, 0.13, "right", 1);
        answer["ribbonDouble"] = Click(root, 0.7, 0.13, "left", 2);
        answer["elsewhere"] = Click(other, 0.5, 0.5, "left", 1);
        answer["outside"] = Drag(0.6, 0.2, 0.8, 0.6); // starts above the canvas
        JsonObject Slide(string value)
        {
            told.Clear();
            var result = Attempt(() => Program.TrackbarSet(slider, value));
            result["position"] = Program.TrackbarPosition(slider);
            result["told"] = new JsonArray([.. told.Select(code => (JsonNode)code)]);
            return result;
        }
        answer["slider"] = Slide("37");
        answer["sliderOutside"] = Slide("99");
        _ = PostThreadMessageW(thread, 0x0012 /* WM_QUIT */, 0, 0);
        owner.Join();
        OtherDesktop.WriteReport(report, answer);
    }

    // The canvas of the child process: draws the line of its held moves, kept and painted again like a real one.
    static volatile bool deaf, blinks, lit, ticks, strays, slips;
    // A hollow shape still selected: a drag moves it, or somewhere else when it slips.
    static volatile nint boxCanvas;
    static (int Left, int Top, int Right, int Bottom) box = (60, 40, 380, 250);
    static (int X, int Y) held;
    static volatile int downs, ups, heldMoves, between;
    static readonly List<(int X, int Y)> Stroke = [];
    static readonly List<int> told = [];

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    static nint Procedure(nint window, uint message, nint wParam, nint lParam)
    {
        var (x, y) = ((int)(short)(lParam & 0xFFFF), (int)(short)(lParam >> 16 & 0xFFFF));
        switch (message)
        {
            case 0x0201 when window == boxCanvas: downs++; held = (x, y); return 0;
            case 0x0202 when window == boxCanvas:
                ups++;
                if (slips) (x, y) = (held.X + 3 * (x - held.X), held.Y);
                box = (box.Left + x - held.X, box.Top + y - held.Y, box.Right + x - held.X, box.Bottom + y - held.Y);
                _ = InvalidateRect(window, 0, true);
                return 0;
            case 0x0201: downs++; if (!deaf) { Stroke.Clear(); Stroke.Add((x, y)); } return 0;
            case 0x0200 when wParam == 1: heldMoves++; if (!deaf && window != boxCanvas) { if (strays && heldMoves == 3) Stroke.Add((460, 30)); Stroke.Add((x, y)); _ = InvalidateRect(window, 0, false); } return 0;
            case 0x0202: ups++; return 0;
            case 0x0114: told.Add((int)(wParam & 0xFFFF)); return 0;
            case 0x0113 when wParam == 2: if (ticks && downs > ups) between++; return 0;
            case 0x0113 when blinks || lit: lit = blinks && !lit; _ = InvalidateRect(window, 0, true); return 0;
            case 0x000F when Stroke.Count > 1 || lit || window == boxCanvas:
                Paint paint;
                var dc = BeginPaint(window, &paint);
                for (var column = 0; lit && column < 1000; column += 10) { _ = MoveToEx(dc, column, 0, 0); _ = LineTo(dc, column, 1000); }
                if (window == boxCanvas)
                {
                    _ = MoveToEx(dc, box.Left, box.Top, 0);
                    foreach (var (toX, toY) in new[] { (box.Right, box.Top), (box.Right, box.Bottom), (box.Left, box.Bottom), (box.Left, box.Top) }) _ = LineTo(dc, toX, toY);
                    _ = EndPaint(window, &paint);
                    return 0;
                }
                if (Stroke.Count > 0) _ = MoveToEx(dc, Stroke[0].X, Stroke[0].Y, 0);
                foreach (var (toX, toY) in Stroke) _ = LineTo(dc, toX, toY);
                _ = EndPaint(window, &paint);
                return 0;
        }
        return DefWindowProcW(window, message, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential)] struct WindowClass { public uint Style; public nint Procedure; public int ClassExtra, WindowExtra; public nint Instance, Icon, Cursor, Background, Menu, Name; }
    [StructLayout(LayoutKind.Sequential)] struct Paint { public nint Dc; public int Erase, Left, Top, Right, Bottom, Restore, Update; public fixed byte Reserved[32]; }
    [StructLayout(LayoutKind.Sequential)] struct Msg { public nint Hwnd; public uint Message; public nint WParam, LParam; public uint Time; public int X, Y; }
    [LibraryImport("comctl32.dll")] private static partial void InitCommonControls();
    [LibraryImport("kernel32.dll")] private static partial nint GetModuleHandleW(nint name);
    [LibraryImport("kernel32.dll")] private static partial uint GetCurrentThreadId();
    [LibraryImport("user32.dll")] private static partial ushort RegisterClassW(WindowClass* cls);
    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowExW(uint exStyle, string cls, string title, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [LibraryImport("user32.dll")] private static partial int DestroyWindow(nint window);
    [LibraryImport("user32.dll")] private static partial int ShowWindow(nint window, int command);
    [LibraryImport("user32.dll")] private static partial nint SendMessageW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial nint DefWindowProcW(nint window, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial int GetMessageW(out Msg message, nint window, uint min, uint max);
    [LibraryImport("user32.dll")] private static partial nint DispatchMessageW(ref Msg message);
    [LibraryImport("user32.dll")] private static partial int PostThreadMessageW(uint thread, uint message, nint wParam, nint lParam);
    [LibraryImport("user32.dll")] private static partial int InvalidateRect(nint window, nint rect, [MarshalAs(UnmanagedType.Bool)] bool erase);
    [LibraryImport("user32.dll")] private static partial nint SetTimer(nint window, nint id, uint milliseconds, nint procedure);
    [LibraryImport("user32.dll")] private static partial nint BeginPaint(nint window, Paint* paint);
    [LibraryImport("user32.dll")] private static partial int EndPaint(nint window, Paint* paint);
    [LibraryImport("gdi32.dll")] private static partial int MoveToEx(nint dc, int x, int y, nint previous);
    [LibraryImport("gdi32.dll")] private static partial int LineTo(nint dc, int x, int y);
}
