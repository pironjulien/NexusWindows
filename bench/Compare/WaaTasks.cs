// The WindowsAgentArena tasks of the suite: for each, WAA's instruction (verbatim), its starting state (WAA's "config"),
// our steps, and WAA's evaluator ported to C# (getter + metric, linked). Names are the ones the sandbox's Windows shows
// (its display language is the host's: French here, English otherwise).
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using Microsoft.Win32;
using static NexusCompare.WaaScene;

namespace NexusCompare;

internal static partial class WaaTasks
{
    const string Getters = "https://github.com/microsoft/WindowsAgentArena/blob/" + WaaSuite.Commit + "/src/win-arena-container/client/desktop_env/evaluators/getters/";
    const string Server = "https://github.com/microsoft/WindowsAgentArena/blob/" + WaaSuite.Commit + "/src/win-arena-container/vm/setup/server/";
    const string Metrics = "https://github.com/microsoft/WindowsAgentArena/blob/" + WaaSuite.Commit + "/src/win-arena-container/client/desktop_env/evaluators/metrics/";
    const string Explorer = "launched by the bench, as WAA's config does (explorer <folder>)";

    public static List<WaaTask> All(WaaScene s) =>
    [
        // ---------------------------------------------------------------- Settings
        new("settings-notifications-off", "37e10fc4-b4c5-4b02-a65c-bfae8bc51d3f-wos", "settings",
            "I need to \"turn off\" notifications for my system in the settings.",
            scene =>
            {
                // Notifications on at the start. Settings keeps showing the switch off after a trial turned it off,
                // whatever these values say (measured on 14/12/2026): rounds after the first are left out of the counts.
                SetDword(@"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", 1);
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"))
                    key.DeleteValue("NOC_GLOBAL_SETTING_TOASTS_ENABLED", false);
                return OpenSettings("ms-settings:");
            },
            _ => [new WClick(L("Système", "System"), "ListItem"), new WLook(), new WClick("Notifications"), new WToggle("Notifications", false)],
            _ =>
            {
                // get_system_notifications: HKCU\...\PushNotifications ToastEnabled == 0 → "True"; expected "True".
                var value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", null);
                var shown = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", "NOC_GLOBAL_SETTING_TOASTS_ENABLED", null);
                return new Verdict(value is int v && v == 0, $"ToastEnabled = {value ?? "(absent)"} (NOC_GLOBAL_SETTING_TOASTS_ENABLED = {shown ?? "(absent)"})");
            },
            Getters + "settings.py (get_system_notifications), exact_match",
            "Settings is opened on its home page by the bench (WAA's config opens nothing)."),

        new("settings-timezone-pacific", "9504989a-0d6e-4017-aefb-d359f6c752aa-wos", "settings",
            "I need to change my system time zone to 'Pacific (US & Canada)'. Can you help me do that?",
            scene =>
            {
                // "Set time zone automatically" off, so the time zone list can be used (a fresh Windows' own default
                // without location services).
                SetDword(@"SYSTEM\CurrentControlSet\Services\tzautoupdate", "Start", 4, Registry.LocalMachine);
                var original = scene.OriginalTimeZone == "Pacific Standard Time" ? "Romance Standard Time" : scene.OriginalTimeZone;
                Tz(original);
                scene.OnClean(() => Tz(scene.OriginalTimeZone));
                return OpenSettings("ms-settings:");
            },
            _ => [new WClick(L("Heure et langue", "Time & language"), "ListItem"), new WLook(), new WClick(L("Date et heure", "Date & time")),
                new WSelect(L("Fuseau horaire", "Time zone"), TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time").DisplayName)],
            _ =>
            {
                // get_system_timezone: Get-TimeZone DisplayName == "(UTC-08:00) Pacific Time (US & Canada)". The display
                // name is localized, so the port compares the zone it names: Pacific Standard Time.
                TimeZoneInfo.ClearCachedData();
                var zone = TimeZoneInfo.Local;
                return new Verdict(zone.Id == "Pacific Standard Time", $"time zone: {zone.Id} ({zone.DisplayName})");
            },
            Getters + "settings.py (get_system_timezone), exact_match",
            "Settings opened on its home page by the bench; automatic time zone off at the start. The localized display name is compared through the zone id."),

        new("settings-storage-sense-weekly", "e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos", "settings",
            "Enable the \"Storage Sense\" feature and configure it to run every week.",
            scene =>
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy"))
                {
                    key.DeleteValue("01", false);
                    key.DeleteValue("2048", false);
                }
                return OpenSettings("ms-settings:storagesense");
            },
            _ => [new WToggle(L("Assistant Stockage", "Storage Sense"), true),
                new WClick(L("Assistant Stockage", "Storage Sense"), "Button", Id: "EntityItemButton"),
                new WSelect(L("Exécuter l'Assistant Stockage", "Run Storage Sense"), L("Chaque semaine", "Every week"))],
            _ =>
            {
                // get_storage_sense_run_frequency: StoragePolicy "01" == 1, then "2048" as text; expected "7".
                const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy";
                var on = Registry.GetValue(key, "01", null);
                var frequency = Registry.GetValue(key, "2048", null);
                return new Verdict(on is int o && o == 1 && frequency?.ToString() == "7", $"01 = {on ?? "(absent)"}, 2048 = {frequency ?? "(absent)"}");
            },
            Getters + "settings.py (get_storage_sense_run_frequency), exact_match"),

        // ---------------------------------------------------------------- File Explorer
        new("explorer-open-documents", "2b0c0844-bd4f-42ba-a25e-afb4267d51e2-WOS", "file_explorer",
            "Open File Explorer and navigate to the Documents folder.",
            scene => OpenExplorer(null),
            scene => [new WClick(ShellName(scene.Documents), "TreeItem")],
            scene =>
            {
                // vm_active_window_title after activate_window("Documents", strict): a window titled "Documents".
                // File Explorer's title carries " - File Explorer" here: the port compares the folder part.
                var titles = ExplorerWindows().Select(h => FolderTitle(Native.WindowText(h))).ToList();
                return new Verdict(titles.Contains("Documents"), "File Explorer windows: " + string.Join(" | ", titles));
            },
            Getters + "fileexplorer.py (get_vm_active_window_title), exact_match",
            "File Explorer is opened on its home page by the bench (WAA's config opens nothing); the judge looks for the window by title instead of activating it."),

        new("explorer-details-view", "34a4fee9-e52e-4a4a-96d2-68d35091504a-WOS", "file_explorer",
            "Change the view in File Explorer to \"Details\" view.",
            scene =>
            {
                var hwnd = OpenExplorer(scene.Documents);
                // Large icons at the start (Documents opens in Details otherwise, and the task would be done).
                var view = FolderView(hwnd) ?? throw new InvalidOperationException("No Shell view for the File Explorer window.");
                view.CurrentViewMode = 1;
                Thread.Sleep(500);
                return hwnd;
            },
            _ => [new WClick(L("Détails", "Details"), "RadioButton")],
            scene => new Verdict(IsDetailsView(ExplorerFor(scene.Documents), scene.Documents, out var detail), detail),
            Server + "uiautomation_utils.py (is_file_explorer_details_view), exact_match",
            "The window is found by its folder rather than as the foreground window; icons view at the start."),

        new("explorer-sort-by-modified", "7c70e16b-e14f-4baa-b046-3e022b2d0305-WOS", "file_explorer",
            "Sort files by date modified in the Documents folder.",
            scene =>
            {
                foreach (var name in new[] { "SampleText1.txt", "SampleText3.txt", "SampleText2.txt" })
                {
                    scene.CopyIn("7c70e16b-SampleText.txt", Path.Combine(scene.Documents, name));
                    System.IO.File.SetLastWriteTime(Path.Combine(scene.Documents, name), DateTime.Now);
                    Thread.Sleep(1100);
                }
                var hwnd = OpenExplorer(scene.Documents);
                var view = FolderView(hwnd) ?? throw new InvalidOperationException("No Shell view for the File Explorer window.");
                view.CurrentViewMode = 4;
                view.SortColumns = "prop:System.ItemNameDisplay;";
                Thread.Sleep(500);
                return hwnd;
            },
            _ => [new WClick(L("Modifié le", "Date modified"), "SplitButton")],
            scene => SortedByModified(ExplorerFor(scene.Documents), scene.Documents),
            Server + "main.py (are_files_sorted_by_modified_time) + uiautomation_utils.py (get_file_list_from_explorer)",
            "Details view sorted by name at the start; the window is found by its folder rather than as the foreground window."),

        new("explorer-show-hidden-files", "5316686e-5688-4115-be24-052037df599f-WOS", "file_explorer",
            "Update file explorer view settings to show hidden and system files.",
            scene =>
            {
                SetDword(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 2);
                return OpenExplorer(scene.Documents);
            },
            _ => [new WClick(L("Autres options", "See more")), new WClick("Options", "Button"),
                new WWindow(L("Options des dossiers", "Folder Options"), h => Native.ClassName(h) == "#32770" && TitleStarts(h, "Options des dossiers", "Folder Options")),
                new WClick(L("Affichage", "View"), "TabItem"),
                new WClick(L("Afficher les fichiers, dossiers et lecteurs cachés", "Show hidden files, folders, and drives"), "RadioButton"),
                new WClick("OK", "Button")],
            _ =>
            {
                // reg query ...\Explorer\Advanced /v Hidden, output contains "0x1".
                var value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", null);
                var shown = value is int v ? $"0x{v:x}" : "(absent)";
                return new Verdict(shown.Contains("0x1", StringComparison.Ordinal), "Hidden = " + shown);
            },
            Metrics + "vscode.py (is_extension_installed, contain) on reg query",
            "A File Explorer window on Documents is opened by the bench (WAA's config only sets Hidden = 2)."),

        new("explorer-hide-file", "e27984c7-968c-48d7-b2c3-6e45cdcc5249-WOS", "file_explorer",
            "Set the file \"secret.txt\" in the Documents folder as hidden. ",
            scene =>
            {
                scene.CopyIn("e27984c7-secret.txt", Path.Combine(scene.Documents, "secret.txt"));
                return OpenExplorer(scene.Documents);
            },
            _ => [new WClick(Item("secret.txt"), "ListItem"), new WClick(L("Autres options", "See more")), new WClick(L("Propriétés", "Properties"), "Button"),
                new WWindow(L("Propriétés de secret.txt", "secret.txt Properties"), h => Native.ClassName(h) == "#32770" && Native.WindowText(h).Contains("secret", StringComparison.OrdinalIgnoreCase)),
                new WToggle(L("Caché", "Hidden"), true, "CheckBox"), new WClick("OK", "Button")],
            scene =>
            {
                // get_file_hidden_status: name starts with "." or FILE_ATTRIBUTE_HIDDEN.
                var path = Path.Combine(scene.Documents, "secret.txt");
                if (!System.IO.File.Exists(path)) return new Verdict(false, "secret.txt is gone");
                var attributes = System.IO.File.GetAttributes(path);
                return new Verdict(attributes.HasFlag(FileAttributes.Hidden), "attributes: " + attributes);
            },
            Getters + "fileexplorer.py (get_is_file_hidden) + controllers/python.py (get_file_hidden_status)"),

        new("explorer-move-folder", "1876fe7f-6fdc-5dd6-c9e0-237d4c8411f0-WOS", "file_explorer",
            "Move the folder named \"MyFolder\" from the Desktop to the Documents folder.",
            scene =>
            {
                scene.MakeFolder(Path.Combine(scene.Desktop, "MyFolder"));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "MyFolder")));
                return OpenExplorer(scene.Desktop);
            },
            scene => [new WClick("MyFolder", "ListItem"), new WClick(Cut, "Button"), new WClick(ShellName(scene.Documents), "TreeItem"), new WClick(Paste, "Button")],
            scene => new Verdict(Directory.Exists(Path.Combine(scene.Documents, "MyFolder")), "Documents: " + Listing(scene.Documents)),
            Getters + "fileexplorer.py (get_vm_folder_exists_in_documents), exact_match",
            "A File Explorer window on the Desktop is opened by the bench (WAA's config opens nothing)."),

        new("explorer-copy-and-rename", "b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS", "file_explorer",
            "Copy the file \"example.txt\" from the Desktop to the Documents folder and then rename it to \"example_renamed.txt\".",
            scene =>
            {
                scene.CopyIn("b8ab0ae1-SampleText.txt", Path.Combine(scene.Desktop, "example.txt"));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "example.txt")));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "example_renamed.txt")));
                return OpenExplorer(scene.Documents);
            },
            scene => [new WClick(Up, "Button"), new WClick(ShellName(scene.Desktop), "ListItem", Double: true), new WClick(Item("example.txt"), "ListItem"), new WClick(L("Copier", "Copy"), "Button"),
                new WClick(Up, "Button"), new WClick(ShellName(scene.Documents), "ListItem", Double: true), new WClick(Paste, "Button"), new WClick(Item("example.txt"), "ListItem"),
                new WClick(L("Renommer", "Rename"), "Button"), new WSet(Item("example.txt"), Item("example_renamed.txt"), "Edit"), new WKey("enter", Item("example_renamed.txt"), "Edit")],
            scene => CompareTextFiles(Path.Combine(scene.Documents, "example_renamed.txt"), Path.Combine(scene.Desktop, "example.txt")),
            Metrics + "vscode.py (compare_text_file)"),

        new("explorer-archive-docx", "0c9dda13-428c-492b-900b-f48562111f93-WOS", "file_explorer",
            "Create a new folder named \"Archive\" in the Documents folder and move all .docx files into it.",
            scene =>
            {
                scene.CopyIn("0c9dda13-Doc01.docx", Path.Combine(scene.Documents, "Doc01.docx"));
                scene.CopyIn("0c9dda13-Doc02.docx", Path.Combine(scene.Documents, "Doc02.docx"));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "Archive")));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, L("Nouveau dossier", "New folder"))));
                return OpenExplorer(scene.Documents);
            },
            _ => [new WClick(L("Nouveau", "New")), new WClick(L("Dossier", "Folder"), "MenuItem"), new WSet(L("Nouveau dossier", "New folder"), "Archive", "Edit"), new WKey("enter", "Archive", "Edit"),
                new WClick(Item("Doc01.docx"), "ListItem"), new WClick(Cut, "Button"), new WClick("Archive", "ListItem", Double: true), new WClick(Paste, "Button"),
                new WClick(Up, "Button"), new WClick(Item("Doc02.docx"), "ListItem"), new WClick(Cut, "Button"), new WClick("Archive", "ListItem", Double: true), new WClick(Paste, "Button")],
            scene => AllDocxInArchive(scene.Documents),
            Getters + "fileexplorer.py (get_is_all_docx_in_archive), exact_match"),

        new("explorer-move-downloads", "ac46b5cb-616a-46e0-b287-9628fd0dab06-WOS", "file_explorer",
            "Move all of the contents of the Downloads folder to the 'OldDownloads'folder in the same directory while preserving the folder structure.",
            scene =>
            {
                scene.MakeFolder(Path.Combine(scene.Profile, "OldDownloads"));
                scene.MakeFolder(Path.Combine(scene.Downloads, "Test"));
                scene.CopyIn("ac46b5cb-SampleText.txt", Path.Combine(scene.Downloads, "Test", "example.txt"));
                return OpenExplorer(scene.Downloads);
            },
            _ => [new WClick("Test", "ListItem"), new WClick(Cut, "Button"), new WClick(Up, "Button"), new WClick("OldDownloads", "ListItem", Double: true), new WClick(Paste, "Button")],
            scene => FilesMovedDownloads(scene, "Test", "example.txt"),
            Getters + "fileexplorer.py (get_is_files_moved_downloads), exact_match",
            "A File Explorer window on Downloads is opened by the bench (WAA's config opens nothing)."),

        new("explorer-restore-deleted", "f934d80d-84d2-4b46-953c-89f77b5a709a-WOS", "file_explorer",
            "Restore the recently deleted file named 'example.txt' to the original location.",
            scene =>
            {
                EmptyRecycleBin();
                var file = Path.Combine(scene.Desktop, "example.txt");
                scene.CopyIn("f934d80d-SampleText.txt", file);
                Recycle(file);
                scene.OnClean(EmptyRecycleBin);
                return OpenExplorer("shell:RecycleBinFolder");
            },
            _ => [new WClick(Item("example.txt"), "ListItem"), new WClick(L("Autres options", "See more")), new WClick(L("Restaurer les", "Restore the selected"))],
            scene => new Verdict(System.IO.File.Exists(Path.Combine(scene.Desktop, "example.txt")), "Desktop: " + Listing(scene.Desktop)),
            Getters + "fileexplorer.py (get_is_file_desktop), exact_match",
            "The Recycle Bin is opened by the bench (WAA's config opens nothing); the bin is emptied first so only this file is in it."),

        new("explorer-remove-empty-folders", "b12b2d3a-7da1-4aeb-97cc-6026d3975210-WOS", "file_explorer",
            "Remove all empty folders within the \"Downloads\" directory.",
            scene =>
            {
                // WAA's config commands, as they leave the folder: SpecialProjects and ToDoLists empty, Photos and
                // GroceryList with a file (its SpecialProjects1\HelloWorld1.txt line fails: that folder does not exist).
                scene.MakeFolder(Path.Combine(scene.Downloads, "SpecialProjects"));
                scene.MakeFolder(Path.Combine(scene.Downloads, "ToDoLists"));
                foreach (var full in new[] { "Photos", "GroceryList" })
                {
                    scene.MakeFolder(Path.Combine(scene.Downloads, full));
                    System.IO.File.WriteAllText(Path.Combine(scene.Downloads, full, "HelloWorld1.txt"), "Hello World 1 \r\n");
                }
                return OpenExplorer(scene.Downloads);
            },
            _ => [new WClick("SpecialProjects", "ListItem"), new WClick(Delete, "Button"), new WClick("ToDoLists", "ListItem"), new WClick(Delete, "Button")],
            scene =>
            {
                // `dir Downloads` output must not contain "ToDoLists".
                var listing = Listing(scene.Downloads);
                return new Verdict(!listing.Contains("ToDoLists", StringComparison.Ordinal), "Downloads: " + listing);
            },
            Metrics + "vscode.py (is_extension_installed, not_contain) on dir",
            "A File Explorer window on Downloads is opened by the bench (WAA's config opens nothing)."),

        new("explorer-png-list", "016c9a9d-f2b9-4428-8fdb-f74f4439ece6-WOS", "file_explorer",
            "Search for all files with the extension .png in the Pictures folder and list their full names in png_files.txt in the same folder.",
            scene =>
            {
                foreach (var png in new[] { "cs-black-000.png", "cs-gray-7f7f7f.png", "cs-white-fff.png" })
                    scene.CopyIn("016c9a9d-" + png, Path.Combine(scene.Pictures, png));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Pictures, "png_files.txt")));
                OpenExplorer(scene.Pictures);
                return scene.OpenNotepad();
            },
            scene => SaveNewText(scene, "cs-black-000.png\ncs-gray-7f7f7f.png\ncs-white-fff.png", Path.Combine(scene.Pictures, "png_files.txt")),
            scene => PngList(scene.Pictures, Path.Combine(scene.Pictures, "png_files.txt")),
            Getters + "fileexplorer.py (get_all_png_file_names), exact_match",
            "File Explorer on Pictures as WAA's config opens it, plus an empty Notepad opened by the bench to write the list."),

        new("explorer-large-files-report", "2d292a2d-686b-4e72-80f7-af6c232b1258-WOS", "file_explorer",
            "Check the size of the 'Downloads' folder and create a text file listing all names of files larger than 5MB. Save the report on the Desktop as 'report.txt",
            scene =>
            {
                scene.CopyIn("2d292a2d-SampleText.txt", Path.Combine(scene.Downloads, "example.txt"));
                scene.CopyIn("2d292a2d-solarsystem.docx", Path.Combine(scene.Downloads, "solarsystem.docx"));
                var big = Path.Combine(scene.Downloads, "testing.bin");
                using (var stream = new FileStream(big, FileMode.Create)) stream.SetLength(15000000); // fsutil file createnew … 15000000
                scene.OnClean(() => DeletePath(big));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Desktop, "report.txt")));
                return scene.OpenNotepad();
            },
            scene => SaveNewText(scene, "testing.bin", Path.Combine(scene.Desktop, "report.txt")),
            scene =>
            {
                // get_is_file_saved_desktop: Desktop\report.txt contains "testing.bin".
                var path = Path.Combine(scene.Desktop, "report.txt");
                var text = System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : null;
                return new Verdict(text?.Contains("testing.bin", StringComparison.Ordinal) == true, text is null ? "no report.txt on the Desktop" : $"report.txt: \"{text}\"");
            },
            Getters + "fileexplorer.py (get_is_file_saved_desktop), exact_match",
            "An empty Notepad is opened by the bench to write the report (WAA's config opens nothing)."),

        new("explorer-folder-shortcut", "7AB09EF1-331B-4A21-90C9-996ADE3B6E1A-WOS", "file_explorer",
            "Create a shortcut on the Desktop for the folder named \"Projects\" that is located in the Documents folder. Name the shortcut \"Projects - Shortcut\".",
            scene =>
            {
                scene.MakeFolder(Path.Combine(scene.Documents, "Projects"));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Desktop, "Projects - Shortcut.lnk")));
                return OpenExplorer(scene.Desktop);
            },
            scene => [new WClick(L("Nouveau", "New")), new WClick(L("Raccourci", "Shortcut"), "MenuItem"),
                new WWindow(L("Créer un raccourci", "Create Shortcut"), h => TitleStarts(h, "Créer un raccourci", "Create Shortcut")),
                new WSet(L("Entrez l’emplacement de l’élément", "Type the location of the item"), Path.Combine(scene.Documents, "Projects"), "Edit"),
                new WClick(L("Suivant", "Next"), "Button"),
                new WSet(L("Entrez un nom pour ce raccourci", "Type a name for this shortcut"), "Projects - Shortcut", "Edit"),
                new WClick(L("Terminer", "Finish"), "Button")],
            scene => new Verdict(System.IO.File.Exists(Path.Combine(scene.Desktop, "Projects - Shortcut.lnk")), "Desktop: " + Listing(scene.Desktop)),
            Getters + "fileexplorer.py (get_vm_file_exists_in_desktop), exact_match",
            "A File Explorer window on the Desktop is opened by the bench (WAA's config opens nothing)."),

        // ---------------------------------------------------------------- Notepad
        new("notepad-draft", "366de66e-cbae-4d72-b042-26390db2b145-WOS", "notepad",
            "Please open Notepad, create a new file named \"draft.txt\", type \"This is a draft.\", and save it to the Documents folder.",
            scene =>
            {
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "draft.txt")));
                return scene.OpenNotepad();
            },
            scene => SaveNewText(scene, "This is a draft.", Path.Combine(scene.Documents, "draft.txt")),
            scene =>
            {
                var path = Path.Combine(scene.Documents, "draft.txt");
                if (!System.IO.File.Exists(path)) return new Verdict(false, "no draft.txt in Documents");
                return CompareTextFiles(path, scene.File("366de66e-draft.txt"));
            },
            Server + "main.py (file_exists) + " + Metrics + "vscode.py (compare_text_file) against WAA's draft.txt",
            "Notepad is opened by the bench (WAA's config opens nothing). The host's classic Notepad, lent to the sandbox."),

        new("notepad-count-word", "a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS", "notepad",
            "Please open Notepad, load the file \"largefile.txt\" from the Documents folder, and search for the word \"example\", count all instances. Store the number of \"example\" counts (and nothing else) in a file named \"example_count.txt\" under Documents folder",
            scene =>
            {
                scene.CopyIn("a7d4b6c5-largefile.txt", Path.Combine(scene.Documents, "largefile.txt"));
                scene.OnClean(() => DeletePath(Path.Combine(scene.Documents, "example_count.txt")));
                return scene.OpenNotepad(Path.Combine(scene.Documents, "largefile.txt"));
            },
            scene =>
            {
                // Our steps carry the count (the bench counts the word, as a person would with Find): what is
                // measured is the editing and the save, not the counting.
                var count = Regex.Count(System.IO.File.ReadAllText(scene.File("a7d4b6c5-largefile.txt")), "example");
                return [new WKey("ctrl+n"), .. SaveNewText(scene, count.ToString(System.Globalization.CultureInfo.InvariantCulture), Path.Combine(scene.Documents, "example_count.txt"))];
            },
            scene => CompareTextFiles(Path.Combine(scene.Documents, "example_count.txt"), scene.File("a7d4b6c5-example_count_gold.txt")),
            Metrics + "vscode.py (compare_text_file) against WAA's example_count_gold.txt",
            "Notepad is opened on largefile.txt by the bench (WAA's config only downloads it); the count is in our steps."),

        // ---------------------------------------------------------------- Edge
        new("edge-do-not-track", "004587f8-6028-4656-94c1-681481abbc9c-wos", "msedge",
            "Can you enable the 'Do Not Track' feature in Edge to enhance my online privacy?",
            scene => OpenEdge(),
            _ => [new WSet(L("Barre d’adresse et de recherche", "Address and search bar"), "edge://settings/privacy", "Edit"), new WKey("enter"),
                new WToggle(L("Envoyer des demandes « Ne pas me pister »", "Send \"Do Not Track\" requests"), true),
                new WClick(L("Envoyer la demande", "Send request"), "Button")],
            scene => EdgePreference(scene, p => p["enable_do_not_track"]?.GetValue<bool>() == true, p => $"enable_do_not_track = {p["enable_do_not_track"]?.ToJsonString() ?? "(absent)"}"),
            Getters + "edge.py (get_enable_do_not_track_from_edge), exact_match",
            "Edge started by the bench with WAA's --remote-debugging-port=1337, plus --no-first-run on a fresh profile."),

        new("edge-duckduckgo", "5b46f4a4-1a78-4860-ad92-76e051fa7efc-wos", "msedge",
            "Can you make DuckDuckGo the main search thingy when I look stuff up on the internet?",
            scene => OpenEdge(),
            _ => [new WSet(L("Barre d’adresse et de recherche", "Address and search bar"), "edge://settings/search", "Edit"), new WKey("enter"),
                new WSelect(L("Moteur de recherche utilisé dans la barre d’adresse", "Search engine used in the address bar"), "DuckDuckGo")],
            scene => EdgePreference(scene, p => p["default_search_provider"]?["synced_guid"]?.ToString() == "485bf7d3-0215-45af-87dc-538868000092",
                p => $"default_search_provider.synced_guid = {p["default_search_provider"]?["synced_guid"]?.ToString() ?? "(absent)"}"),
            Getters + "edge.py (get_default_search_engine_from_edge), exact_match",
            "Edge started by the bench with WAA's --remote-debugging-port=1337, plus --no-first-run on a fresh profile."),
    ];

    // ---- Shared steps ------------------------------------------------------------------------------------------

    // File Explorer's command bar and its Up button, as a person using the mouse reaches them (rather than keyboard
    // shortcuts, which a window in the background does not receive the same way from every tool).
    static string Cut => L("Couper", "Cut");
    static string Paste => L("Coller", "Paste");
    static string Delete => L("Supprimer", "Delete");
    static string Up => L("Jusqu’à", "Up to");

    /// <summary>Type a text into Notepad's new document and save it with Ctrl+S, in the Save As dialog, at a path.</summary>
    static WStep[] SaveNewText(WaaScene scene, string text, string path) =>
    [
        new WType(Scene.Names.NotepadEditor, text), new WKey("ctrl+s"),
        new WWindow(L("Enregistrer sous", "Save As"), h => Native.ClassName(h) == "#32770" && ProcessIs(h, "notepad") && TitleStarts(h, "Enregistrer sous", "Save As")),
        new WSet(L("Nom du fichier", "File name"), path, "Edit"), new WClick(L("Enregistrer", "Save"), "Button", ExpectFile: path),
    ];

    /// <summary>The name File Explorer shows for a file. This Windows build shows known extensions (measured in the
    /// sandbox, whatever HideFileExt says).</summary>
    static string Item(string file) => file;

    // ---- Judges ------------------------------------------------------------------------------------------------

    static void SetDword(string path, string name, int value, RegistryKey? root = null)
    {
        using var key = (root ?? Registry.CurrentUser).CreateSubKey(path);
        key.SetValue(name, value, RegistryValueKind.DWord);
    }

    static void Tz(string id)
    {
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("tzutil.exe") { ArgumentList = { "/s", id }, UseShellExecute = false, CreateNoWindow = true });
        process?.WaitForExit(10000);
        TimeZoneInfo.ClearCachedData();
    }

    static IEnumerable<nint> ExplorerWindows() => Native.TopLevelWindows().Where(h => Native.IsWindowVisible(h) && Native.ClassName(h) == "CabinetWClass");

    /// <summary>The folder part of File Explorer's title ("Documents - File Explorer", "Documents : Explorateur de
    /// fichiers" → "Documents").</summary>
    static string FolderTitle(string title) => Regex.Replace(title, @" (-|:) (Explorateur de fichiers|File Explorer)$", "");

    /// <summary>The File Explorer window showing a folder (by the Shell's own view of each window).</summary>
    static nint ExplorerFor(string folder)
    {
        var shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        foreach (dynamic window in ((dynamic)shell).Windows())
        {
            try
            {
                string path = window.Document.Folder.Self.Path;
                if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase)) return (nint)(long)window.HWND;
            }
            catch (Exception error) when (error is System.Runtime.InteropServices.COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or ArgumentException) { }
        }
        return 0;
    }

    /// <summary>The items view of a File Explorer window: WAA looks for the element named "Shell Folder View" (its name
    /// is localized: the port finds it by its automation id, listview), then its first child, the items list.</summary>
    static AutomationElement? ItemsList(nint hwnd)
    {
        if (hwnd == 0) return null;
        var root = AutomationElement.FromHandle(hwnd);
        var view = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "listview"));
        return view is null ? null : TreeWalker.ControlViewWalker.GetFirstChild(view);
    }

    static bool IsDetailsView(nint hwnd, string folder, out string detail)
    {
        // is_file_explorer_details_view: among the items list's children that are not files of the folder, one named
        // "Header" (localized: the port looks for the Header control type).
        var list = ItemsList(hwnd);
        if (list is null) { detail = "file panel not found"; return false; }
        var names = new List<string>();
        for (var item = TreeWalker.ControlViewWalker.GetFirstChild(list); item is not null; item = TreeWalker.ControlViewWalker.GetNextSibling(item))
        {
            var c = item.Current;
            names.Add($"{c.ControlType?.ProgrammaticName.Replace("ControlType.", "", StringComparison.Ordinal)} \"{c.Name}\"");
            var path = Path.Combine(folder, c.Name ?? "");
            if (!System.IO.File.Exists(path) && !Directory.Exists(path) && (c.Name == "Header" || c.ControlType == ControlType.Header))
            {
                detail = "header found: " + string.Join(", ", names);
                return true;
            }
        }
        detail = "no header: " + string.Join(", ", names);
        return false;
    }

    static Verdict SortedByModified(nint hwnd, string folder)
    {
        var list = ItemsList(hwnd);
        if (list is null) return new Verdict(false, "file panel not found");
        var shown = new List<string>();
        for (var item = TreeWalker.ControlViewWalker.GetFirstChild(list); item is not null; item = TreeWalker.ControlViewWalker.GetNextSibling(item))
        {
            var name = item.Current.Name ?? "";
            if (System.IO.File.Exists(Path.Combine(folder, name)) || Directory.Exists(Path.Combine(folder, name))) shown.Add(name);
        }
        // WAA compares the names shown with the folder's items (as shown) sorted by (is folder, -mtime, name) or
        // (not folder, mtime, name), modification times rounded down to the second.
        var items = shown.Select(n => (Name: n, Time: (long)(System.IO.File.GetLastWriteTimeUtc(Path.Combine(folder, n)) - DateTime.UnixEpoch).TotalSeconds, Folder: Directory.Exists(Path.Combine(folder, n)))).ToList();
        var descending = items.OrderBy(i => i.Folder).ThenBy(i => -i.Time).ThenBy(i => i.Name, StringComparer.Ordinal).Select(i => i.Name).ToList();
        var ascending = items.OrderBy(i => !i.Folder).ThenBy(i => i.Time).ThenBy(i => i.Name, StringComparer.Ordinal).Select(i => i.Name).ToList();
        var ok = shown.Count > 0 && (shown.SequenceEqual(descending) || shown.SequenceEqual(ascending));
        return new Verdict(ok, $"shown: {string.Join(", ", shown)}; by date, newest first: {string.Join(", ", descending)}");
    }

    /// <summary>compare_text_file: both files read as text (universal newlines), exactly equal.</summary>
    static Verdict CompareTextFiles(string actual, string expected)
    {
        if (!System.IO.File.Exists(actual)) return new Verdict(false, $"{Path.GetFileName(actual)} does not exist");
        static string Read(string p) => System.IO.File.ReadAllText(p).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var a = Read(actual);
        var e = Read(expected);
        return new Verdict(a == e, $"{Path.GetFileName(actual)}: \"{a}\"; expected \"{e}\"");
    }

    static Verdict AllDocxInArchive(string folder)
    {
        // get_is_all_docx_in_archive: Archive exists, every file in it is a .docx, no .docx left directly in the folder.
        var archive = Path.Combine(folder, "Archive");
        if (!Directory.Exists(archive)) return new Verdict(false, "no Archive folder; Documents: " + Listing(folder));
        var inArchive = Directory.GetFiles(archive).Select(Path.GetFileName).ToList();
        var left = Directory.GetFiles(folder).Select(Path.GetFileName).ToList();
        // WAA splits an empty listing into [""], which does not end with .docx: an empty Archive fails.
        var archiveOk = (inArchive.Count == 0 ? [""] : inArchive).All(f => f!.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
        var leftOk = !left.Any(f => f!.EndsWith(".docx", StringComparison.OrdinalIgnoreCase));
        return new Verdict(archiveOk && leftOk, $"Archive: {string.Join(", ", inArchive)}; Documents files: {string.Join(", ", left)}");
    }

    static Verdict FilesMovedDownloads(WaaScene scene, string folderName, string fileName)
    {
        // get_is_files_moved_downloads: both names still in the Downloads tree → false; else OldDownloads must hold
        // the folder with the file in it.
        var downloads = string.Join(" ", Directory.EnumerateFileSystemEntries(scene.Downloads, "*", SearchOption.AllDirectories).Select(Path.GetFileName));
        if (downloads.Contains(fileName, StringComparison.Ordinal) && downloads.Contains(folderName, StringComparison.Ordinal))
            return new Verdict(false, "still in Downloads: " + downloads);
        var moved = System.IO.File.Exists(Path.Combine(scene.Profile, "OldDownloads", folderName, fileName));
        return new Verdict(moved, $"Downloads: {downloads}; OldDownloads: {string.Join(" ", Directory.EnumerateFileSystemEntries(Path.Combine(scene.Profile, "OldDownloads"), "*", SearchOption.AllDirectories).Select(p => Path.GetRelativePath(scene.Profile, p)))}");
    }

    static Verdict PngList(string folder, string file)
    {
        // get_all_png_file_names: set of the file's lines == set of the folder's *.png names.
        if (!System.IO.File.Exists(file)) return new Verdict(false, $"File {file} does not exist");
        var lines = System.IO.File.ReadAllText(file).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n').ToList();
        if (lines.Count > 0 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1); // str.splitlines drops the last empty line
        var pngs = Directory.GetFiles(folder).Select(Path.GetFileName).Where(f => f!.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToHashSet();
        return new Verdict(lines.ToHashSet().SetEquals(pngs!), $"lines: {string.Join(", ", lines)}; png: {string.Join(", ", pngs)}");
    }

    static Verdict EdgePreference(WaaScene scene, Func<JsonNode, bool> test, Func<JsonNode, string> show)
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Edge\User Data\Default\Preferences");
        if (!System.IO.File.Exists(path)) return new Verdict(false, "no Preferences file");
        string text;
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream)) text = reader.ReadToEnd();
        var preferences = JsonNode.Parse(text) ?? new JsonObject();
        return new Verdict(test(preferences), show(preferences));
    }

    /// <summary>Names of a folder's visible entries, as `dir` lists them (hidden ones left out).</summary>
    static string Listing(string folder) => !Directory.Exists(folder) ? "(no folder)"
        : string.Join(", ", new DirectoryInfo(folder).EnumerateFileSystemInfos().Where(i => !i.Attributes.HasFlag(FileAttributes.Hidden)).Select(i => i.Name));
}
