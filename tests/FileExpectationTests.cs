// Disk effect of a Save, Export or Download (FileExpectation.cs): only a file written after the gesture, complete and
// no longer being written, proves the step; a partial download never does. Temporary files only.
using System.Text.Json.Nodes;

namespace NexusWindows.Tests;

[Collection("Engine")]
public sealed class FileExpectationTests : IDisposable
{
    readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "nexus-file-expect-" + Guid.NewGuid().ToString("N"))).FullName;
    public void Dispose() { try { Directory.Delete(folder, true); } catch (IOException) { } }

    static JsonObject Stamped(JsonObject expect) { FileExpectation.Validate(expect); FileExpectation.Stamp(expect); return expect; }

    [Fact]
    public void A_file_written_after_the_gesture_and_complete_proves_the_save()
    {
        var path = Path.Combine(folder, "report.txt");
        File.WriteAllText(path, "old");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-5)); File.SetCreationTimeUtc(path, DateTime.UtcNow.AddMinutes(-5));
        var expect = Stamped(new JsonObject { ["file"] = path });
        Assert.False(FileExpectation.Holds(expect, wait: _ => { })); // older than the gesture
        File.WriteAllText(path, "saved");
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void A_file_still_open_for_writing_is_not_complete()
    {
        var path = Path.Combine(folder, "export.pdf");
        var expect = Stamped(new JsonObject { ["file"] = path });
        Assert.False(FileExpectation.Holds(expect, wait: _ => { })); // not there yet
        using (var writer = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
        {
            writer.Write(new byte[] { 1, 2, 3 }); writer.Flush();
            Assert.False(FileExpectation.Holds(expect, wait: _ => { }));
        }
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void A_download_counts_only_once_its_final_file_is_there()
    {
        var expect = Stamped(new JsonObject { ["newFileIn"] = folder });
        File.WriteAllText(Path.Combine(folder, "setup.exe.crdownload"), "partial");
        Assert.False(FileExpectation.Holds(expect, wait: _ => { }));
        File.WriteAllText(Path.Combine(folder, "setup.exe"), "done");
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void A_relative_path_or_a_mixed_postcondition_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => FileExpectation.Validate(new JsonObject { ["file"] = "report.txt" }));
        Assert.Throws<InvalidOperationException>(() => FileExpectation.Validate(new JsonObject { ["file"] = Path.Combine(folder, "a"), ["newFileIn"] = folder }));
        Assert.Throws<InvalidOperationException>(() => FileExpectation.Validate(new JsonObject { ["file"] = Path.Combine(folder, "a"), ["equals"] = "x" }));
        Assert.True(FileExpectation.IsPartial("~$draft.docx"));
        Assert.False(FileExpectation.IsPartial("draft.docx"));
    }

    [Fact]
    public void A_file_already_there_and_rewritten_is_no_download()
    {
        var other = Path.Combine(folder, "journal.txt");
        File.WriteAllText(other, "one"); File.SetLastWriteTimeUtc(other, DateTime.UtcNow.AddMinutes(-5));
        var expect = Stamped(new JsonObject { ["newFileIn"] = folder });
        File.WriteAllText(other, "one, then two"); // another application, while the download fails
        Assert.False(FileExpectation.Holds(expect, wait: _ => { }));
        // A file moved there keeps its own, older dates.
        var moved = Path.Combine(folder, "moved.pdf");
        File.WriteAllText(moved, "done"); File.SetLastWriteTimeUtc(moved, DateTime.UtcNow.AddDays(-9)); File.SetCreationTimeUtc(moved, DateTime.UtcNow.AddDays(-9));
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void A_download_already_on_its_way_when_the_wait_begins_still_counts()
    {
        var placeholder = Path.Combine(folder, "setup.exe"); // Firefox: the final name, empty, beside its .part file
        File.WriteAllText(placeholder, "");
        var export = Path.Combine(folder, "export.csv");
        var writer = new FileStream(export, FileMode.Create, FileAccess.Write, FileShare.Read);
        writer.Write(new byte[] { 1 }); writer.Flush();
        var first = Stamped(new JsonObject { ["newFileIn"] = folder }); var second = Stamped(new JsonObject { ["newFileIn"] = folder });
        writer.Write(new byte[] { 2 }); writer.Flush();
        Assert.False(FileExpectation.Holds(first, wait: _ => { })); // empty, and still being written
        writer.Dispose();
        Assert.True(FileExpectation.Holds(first, wait: _ => { }));
        File.Delete(export);
        Assert.False(FileExpectation.Holds(second, wait: _ => { }));
        File.WriteAllText(placeholder, "done");
        Assert.True(FileExpectation.Holds(second, wait: _ => { }));
    }

    [Fact]
    public void Whatever_a_folder_made_after_the_stamp_holds_is_new()
    {
        var made = Path.Combine(folder, "made later");
        var expect = Stamped(new JsonObject { ["newFileIn"] = made });
        Directory.CreateDirectory(made);
        Assert.False(FileExpectation.Holds(expect, wait: _ => { }));
        var old = Path.Combine(made, "report.pdf");
        File.WriteAllText(old, "moved"); File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-9)); File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-9));
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void A_saved_routine_keeps_nothing_of_the_disk_it_was_learned_on()
    {
        var path = Path.Combine(folder, "report.txt");
        JsonObject Save() => new() { ["kind"] = "click", ["selector"] = new JsonObject { ["role"] = "button", ["name"] = "Save" }, ["expect"] = new JsonObject { ["all"] = new JsonArray(Stamped(new JsonObject { ["file"] = path })) } };
        var learned = Routines.PrepareRoutineSteps(new JsonArray(Save()));
        Assert.DoesNotContain("sinceTicks", learned.ToJsonString()); Assert.DoesNotContain("before", learned.ToJsonString());
        File.WriteAllText(path, "saved while learning");
        // A routine saved by an earlier version, with its stamp: dropped, then the step stamped as it begins.
        var replayed = Routines.ExpandRoutine(new JsonArray(Save()))[0]!.AsObject();
        FileExpectation.StampStep(replayed);
        var expect = replayed["expect"]!["all"]![0]!.AsObject();
        Assert.False(FileExpectation.Holds(expect, wait: _ => { }));
        File.WriteAllText(path, "saved again, by the replay");
        Assert.True(FileExpectation.Holds(expect, wait: _ => { }));
    }

    [Fact]
    public void Each_gesture_is_stamped_as_it_begins_and_a_wait_keeps_the_start_of_the_batch()
    {
        var path = Path.Combine(folder, "export.csv");
        JsonObject Step(string kind) => new() { ["kind"] = kind, ["expect"] = Stamped(new JsonObject { ["file"] = path }) };
        JsonObject click = Step("click"), wait = Step("wait");
        File.WriteAllText(path, "written by the step before");
        FileExpectation.StampStep(click); FileExpectation.StampStep(wait);
        Assert.False(FileExpectation.Holds(click["expect"]!.AsObject(), wait: _ => { }));
        Assert.True(FileExpectation.Holds(wait["expect"]!.AsObject(), wait: _ => { }));
    }

    [Fact]
    public void A_line_break_is_told_from_a_space_among_several_conditions_too()
    {
        var field = new JsonObject { ["role"] = "edit", ["name"] = "Notes" };
        var held = new JsonObject { ["index"] = 3, ["role"] = "edit", ["name"] = "Notes", ["value"] = "a b" };
        JsonObject Value(string text) => new() { ["selector"] = field.DeepClone(), ["field"] = "value", ["equals"] = text };
        JsonObject Set(JsonObject expect) => new() { ["kind"] = "setValue", ["selector"] = field.DeepClone(), ["value"] = "a\nb", ["expect"] = expect };
        var window = new JsonObject { ["elements"] = new JsonArray(held.DeepClone()) };
        var there = new JsonObject { ["selector"] = field.DeepClone(), ["exists"] = true };
        Assert.True(McpServer.SpacesDiffer(window, Set(Value("a\nb")), held));
        Assert.True(McpServer.SpacesDiffer(window, Set(new JsonObject { ["all"] = new JsonArray(there.DeepClone(), Value("a\nb")) }), held));
        Assert.False(McpServer.SpacesDiffer(window, Set(new JsonObject { ["all"] = new JsonArray(there.DeepClone(), Value("a b")) }), held));
        // The same field, named another way.
        var otherwise = Value("a\nb"); otherwise["selector"] = new JsonObject { ["name"] = "Notes" };
        Assert.True(McpServer.SpacesDiffer(window, Set(otherwise), held));
    }
}
