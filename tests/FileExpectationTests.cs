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
}
