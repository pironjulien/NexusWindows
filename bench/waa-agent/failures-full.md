# Full runs (154 tasks): failures by root cause

Runs `results/full-normal` (score 72.8 / 145 evaluated) and `results/full-strict` (59.0 / 145), Claude Opus 5.5 medium,
15 steps. Every task with score < 1 or not run, read from its transcript (`nexus-transcript.jsonl`) and its task
definition. Classes: **a** NexusWindows, **a-rule** background limit by design (strict), **b** agent/prompt/harness
agent code, **c** model, **d** bench/VM/evaluator. One main class per task; a secondary in brackets. S7 = step 7.

## Counts

| Run | Failed or not run | a | a-rule | b | c | d (of which not run) |
|---|---|---|---|---|---|---|
| normal | 82 | 53 | 0 | 0 | 7 | 22 (9) |
| strict | 95 | 58 | 8 | 0 | 5 | 24 (9) |

- No task has **b** as its main cause, but **b** is the secondary cause in about 15 tasks, mostly wasted steps (see the agent problems below).
- In normal mode, 13 of the 22 **d** are real bench defects; the other 9 are Chrome tasks that never ran.
- In strict mode, 11 of the **d** are Writer tasks whose document never opened, because dialogs left over from earlier tasks blocked LibreOffice.
- Without **d**, NexusWindows is the main cause in 53 of 60 normal failures and 66 of 71 strict failures (a + a-rule).

## Top 5 recurring NexusWindows problems

| # | Problem (engine messages) | Tasks affected (N = normal, S = strict) | General fix |
|---|---|---|---|
| 1 | **Menus outside Win32 are blind.** Engine answers: « No Win32 menu bar in this window », « No physical fallback for menu », « Alt/Windows keys have no safe background technique (system keys) ».<br>The popups that LibreOffice (VCL), VLC (Qt), VS Code and Notepad (WinUI) open after a posted click are neither listed by `windows` nor drawn in `look`. The only answer is « ~ Input sent ». | Calc: nearly every N and S task (new sheet, rename, Format, Insert, Data).<br>Writer: N 0810 0e47 6a33 936 b21a d53f e528; S 0e76 936 f178.<br>VLC: all 28 runs (Tools, Media).<br>VS Code: N 982d; S 7074 7074-2 276c 982d c6bf INF-7aea INF-7c4c.<br>Chrome: N 2ae9 (app menu). | `menu`: drive the UIA, MSAA or IAccessible2 menu bar (expand, then invoke) when there is no HMENU.<br>After any act, list the visible popup or owned top-level windows of the same process as `popupOf`, and draw them into the returned image.<br>Alt accelerators: post WM_SYSKEYDOWN/UP with the context bit (or F10 + letters), then check that a popup appeared. |
| 2 | **Shortcuts with modifiers refused or silently lost in the background.** Strict: « Needs the foreground: The target shares the foreground thread: posted keys refused » (Ctrl+D/S/1/X/Z/A/H/End/Home, Shift+arrows). Normal: « The keyboard focus cannot be verified in the named window ».<br>Qt and WinUI: Ctrl+P, Ctrl+R and Ctrl+H return « ~ Input sent » and do nothing, even through physical:native. | Calc S: 01b2 035f 0acb 1de6 1e8d 21ab 26a8 4de5 4e6f 5d35 5f86 7a4e 7e42 8b1c 9ed0.<br>Writer S: 0810 0a0f 0e76 88fe 936 d53f e246 e528 f178.<br>VLC: all runs.<br>Notepad: S 9195 9195-2 af63 f397.<br>Explorer: N 0c9d; S 5548. | Post modifier combinations with a thread-scoped keyboard state (AttachThreadInput + SetKeyboardState, restored afterwards) rather than refusing them.<br>When a combination maps to a command (Save, Fill down, Preferences), invoke the matching toolbar or menu item through UIA.<br>Check every unverified shortcut cheaply (new owned window, focus or title change). With no change, say ✗ « no effect », not ~. |
| 3 | **Invalidation guards too strict for live interfaces.** Engine answers: « The observed target/context changed since look; no input sent », « Interface structure changed… », « Observation already consumed or replaced », « Stale screenshot id », « Same batch already sent… ».<br>They fire on changes the engine made itself (setValue ✓, then Enter ✗ on the same field) and on changes outside the target (a ticking timer, a news carousel). Each costs one model call. | Clock: N and S 02F1 (running timer, S2–S12 never clicked).<br>Edge: N 1376 4d34 58f4; S 0045 2acd 58f4 5b46 ccb2.<br>Chrome: all 11 runs at about S2.<br>Explorer: N 3bad, 5548 S6; S 3bad.<br>Calculator: N 28b9.<br>Calc and Writer: about 20 runs.<br>VLC: about 15 runs. | Limit invalidation to the target's own subtree. Ignore changes caused by the batch's earlier steps on the same element. Re-resolve a stale target by its selector (automationId / role + name + ancestor path) and go on.<br>Keep a screenshot id valid while the pixels at the target are unchanged. Never dedupe key steps whose effect cannot be seen (caret moves). |
| 4 | **One gesture per call: a batch stops at the first « ~ » step.** The result shows `completed 0/N` and « Look again; no step will be replayed automatically ».<br>Pickers, wizards and canvas apps (where most steps are ~) therefore cost one model call per click. | Calculator: N 28b9 and 28b9-2 (date picker, 15 steps for 2 dates).<br>Calc: N 04d9 035f 0a2e 1d17 26a8 8b1c 9ed0; S 7a4e (the whole run) 0cec 5f86 0a2e.<br>Writer: N 0a0f 41c6 6a33 88fe b21a e246; S 0810 936.<br>VLC: most runs. | After a ~ step, recapture. If the next step's target still resolves (or is a key or text step without a target), go on. Stop only on ✗, or when a step carries an `expect` that failed.<br>Name the steps that were not sent in the result. |
| 5 | **Controls without a stable identity, and thin trees with no usable fallback.** VLC Qt: « Target is no longer present (control identity changed) », « The shown index has no stable runtime identity », « no stable semantic selector: use its current image point ».<br>LibreOffice exposes only the title bar (7 elements).<br>Chrome: « Accessibility tree exceeds inspection bound » even with show=image; « This page is not readable in the background ».<br>Near-blank captures are reported `blank:false` (uniformity 0.92–0.97). | VLC: all 28 runs.<br>Calc and Writer: all runs (thin tree). Blank capture: S 30e3 4de5 5d35 9ed0 0a0f d53f.<br>Chrome: N 44ee 480b; S 480b (bound), S 2ae9 44ee 9656 bb5e 030e (page unreadable). | Re-resolve by structural path + bounds at act time, and act through Invoke/Toggle, or a posted click at the centre of the element's bounds.<br>When UIA is thin, turn on the app's own accessibility bridge (IAccessible2, `--force-renderer-accessibility` at launch, which made the Chrome tree appear in S 480b).<br>Never gate the image route on tree size. Mark captures with uniformity > 0.9 as blank and retry with another capture method. |

Other NexusWindows problems seen (fewer tasks):

| Problem (engine messages) | Tasks | Fix |
|---|---|---|
| The foreground holder cannot be found. « Windows refuses to bring the window to the front (foreground held by Open With) »; `windows` (even with visible_only false) returns []; `window front` answers « ~ unknown » although it was refused. | Normal, 19:36–20:45: Explorer 3bad, 13 Calc tasks, Chrome 2ae9 480b 9656, Paint 15f8 44db. | Give the holder's hwnd and pid, list cloaked and hidden windows, and report a refused `front` as ✗. |
| A click on an already selected list item is answered « = Exact state already satisfied; no input sent », then « Focus without activation… nothing was typed ». The theme or command is never applied. | VS Code: N 982d-2 9d42 INF-7c4c; S c6bf. | For list, quick-pick and menu items, treat a click as activation (Invoke or a posted click), never as « = ». |
| The Monaco/Chromium hidden input is treated as off-screen: « ~ Target still out of view after scrolling » (nothing was sent, yet reported ~). | VS Code: N 4e60 7074 c6bf; S 276c 276c-2 7074-2 c6bf. | Send text to the focused element through the focus route; report ✗ when nothing was sent. |
| The foreground hand-off closes the open menu: « Target is no longer present » right after « Needs the foreground: No background click pattern ». | VS Code: N 7074 9d42 c6bf 982d. | Replay the whole chain (opener, then item) inside one hand-off. |
| Invoke COM error with no fallback: « ~ Unexpected HRESULT… (outcome unknown) ». | Edge: N 049d; S 049d 4d34. Chrome: N 2ae9; S 2ae9. | Catch the error, fall back to a posted click at the element's centre, and say whether anything was sent. |
| Inconsistent Chromium first-gesture rule: Edge's Settings menu item is refused in S 1c9d and 0045 but went through background:uia in S 2acd, 98cf and ccb2. The omnibox suggestion Invoke works but is never offered when Enter is refused. | Edge: S 1c9d 0045. Chrome: S 030e. | Make the rule deterministic, and name the background alternatives in the refusal. |
| Legitimate gestures refused:<br>• « Password controls require the dedicated supported workflow » (the password was given in the task);<br>• « Classic list item outside a ListBox… UIA Select would be silent »;<br>• « a paste (Ctrl+V) and a validation (Enter) cannot be chained » in a search field. | S b0c9 (7-Zip); N c6bf (VS Code). | Allow a password typed into a local app's password field when the user's text supplies it; select classic list items by LVM_SETITEMSTATE plus read-back; allow paste + Enter in non-outward fields. |
| Launch with URL or CLI arguments: edge:// URLs only open a New tab while reporting `opened:true`; code.cmd with arguments is refused. | Edge: N 1376 4d34 58f4 5b46 98cf; S 5b46 58f4 98cf 0045 1376. VS Code: N 4e60. | Check that the requested URL actually loaded, and allow arguments for known CLI shims. |

## Top agent / prompt problems

| Problem | Tasks | Fix (agent or prompt) |
|---|---|---|
| Infeasible tasks are never declared infeasible: the model builds a workaround and says done. | VS Code: N INF-7aea INF-7c4c INF-847a; S INF-7c4c INF-847a INF-971c (all done), S INF-7aea (ran out). VLC: INF-5ac2, both runs (ran out). | The prompt line « something has to change » pushes toward workarounds. Add: « if the app cannot do exactly what is asked, finish infeasible; a nearby workaround is not the task ». |
| The 15-step budget has no reserve: no step is kept for saving or finishing, and multi-part tasks (3 pivots, chart + sheet) cannot fit. | 30 of 39 VLC/Chrome runs ran out; all 12 normal Writer runs; Calc N 30e3 5d35 9ed0 0a2e. | Tell the model to save at the latest by step 12, and to finish honestly (not done) when steps run out. |
| The same refused batch is resent 3–8 times, foreground:true is retried after the same « held by » refusal, and stale screenshot ids are reused. | VS Code N 982d (S6–S12); Edge N 1376 58f4, S 58f4; Calc N 035f 04d9 1d17 39aa 5f86; VLC N 386d 8ba5-2 fcd3. | Agent loop: after two identical refusals, inject « change route ». |
| Several tool calls in one turn consume each other's observation. | Calc N 1de6, S 30e3; Writer N 936 b21a; VLC S efcf. | Prompt: one look, then one act per window per turn. |
| The agent works in the wrong document or goes file-hunting instead of clearing a modal or reporting it; it gives up (« blocked ») while a known route exists. | Writer S 0810 e528 (wrong document), 41c6 72b8 adf5, 3ef2 (took a stale error for its own); Edge S 1376 4d34; Chrome S 030e; VLC S fba2; Calc S 4de5. | Prompt: list `windows` first; a modal from another document is closed, not worked around. |
| The model changes or adds things that were not asked. | Writer N adf5 (formatting nobody asked for), N 88fe (replace over the whole document); VLC N efcf (played the video, then captured the wrong frame); Chrome S 9656 (minimized 9 windows). | — |
| An agent action poisoned the VM: launching DownloadsBackup.zip (N 5548 S8) opened OpenWith.exe. Its window was closed ✓, but « Open With » then held the foreground for about 70 minutes. | All normal foreground refusals listed in the « other problems » table above. | Agent: never launch a file only to check it. Harness: kill OpenWith.exe and other leftover processes between tasks. |

## Evaluator / bench problems

| Problem | Tasks |
|---|---|
| Chrome setup exception (CDP 502 at 20.20.20.21:9222). Checked on 17/12/2026 in a fresh VM (replays `chrome-normal`, `chrome-strict`, same failure): Chrome 159.0.8154.108 runs with `--remote-debugging-port=1337`, but nothing listens on 1337 (socat listens on 9222): Chrome 136+ ignores remote debugging on the default profile. The tasks never ran; they count 0. | 9 Chrome tasks, both runs |
| No VM or app reset between tasks:<br>• normal: a phantom « Open With » held the foreground;<br>• strict: a Calc « Error saving the document BoomerangSales » modal, plus Save Document? and Save As dialogs, blocked LibreOffice, so Writer target files never opened. | N: about 20 tasks.<br>S: Writer 0810 0b17 0e47 3ef2 6a33 72b8 88fe adf5 b21a e528 (absent), 41c6 e246 (lost steps); Calc 1d17 30e3 5d35 8b1c 4de5 |
| Evaluator path typo: it reads `DownloadssBackup.zip` and compares it with a gold `DocumentsBackup.zip`. It cannot pass. | file_explorer 5548, N + S (false done) |
| `activate_window "Documents"` strict and `vm_active_window_title == "Documents"`, but Windows 11 titles the window « Documents - File Explorer ». A background agent also never leaves it active. | file_explorer 2b0c, N + S (false done) |
| Edge getters disagree with the UI read back. The VM has profiles « Thomas » and « Profile 1 », so a profile or flush mismatch is likely (not verified). The 98cf evaluator reads `super_duper_secure_mode`, which the task wording does not name. | msedge N 049d 1c9d 5b46 98cf (false done); S 98cf |
| The gold depends on the date: ages computed with TODAY() are compared with a fixed gold file. | calc 4e6f, N (false done) |
| The post-config Ctrl+S / pyautogui sequence fails when a dialog or another window holds the focus (Confirm File Format, Open With). | Paint N 44db (passed in S); Calc S 1e8d 7e42 4e6f |
| Doubtful labels or scoring: INF-5ac2 is labelled infeasible although its own comment doubts it; compare_images 0.83 counts as a fail; compare_videos rejects a re-encoded output; `is_details_view` reads 0 although the UI showed Details checked (it passed in S). | VLC INF-5ac2 (N + S), efcf (N), aa4b (N + S); Explorer N 34a4 |

## False successes (done, score 0)

17 in all (12 normal, 5 strict). None comes from a NexusWindows ✓ without a real effect: the steps the agent relied
on were either ✓ on a state that really changed (read back in the UI) or reported « ~ ». Causes: the model declared
infeasible tasks done (6: VS Code INF ×3 per mode), the model claimed a change it had not read back (1: Paint 44db,
after a « ~ »), judges that cannot pass (5: 5548 ×2, 2b0c ×2, 4e6f), Edge judges that disagree with the settings read
back (4, profile or flush mismatch likely, not verified), a flaky judge (1: 34a4, passed in strict).

| Run | Task | Why the evaluator disagreed |
|---|---|---|
| N, S | file_explorer 5548314e | Evaluator path typo `DownloadssBackup.zip`, and a gold made from Documents (see above). |
| N, S | file_explorer 2b0c0844 | The active-window title must equal « Documents »; the Windows 11 title is « Documents - File Explorer ». |
| N | file_explorer 34a4fee9 | Details was already checked (S1 radio [17] checked=true) and the agent re-applied it with View > Details (~ Invoked); `is_details_view` still read false. Flaky, since the same task passed in strict. |
| N | calc 4e6fcf72 | `=DATEDIF(C2,TODAY(),"y")` is compared with a fixed gold computed at an earlier date. |
| N | paint 44dbac63 | setValue 800/600 ✓ and OK « ~ Postcondition not observed ». The model claimed « status bar shows 800 × 600 » without reading it again.<br>The post-config's pyautogui Ctrl+S and path typing went to the « Open With » foreground, so CanvasSize.png was never saved. |
| N | msedge 049d3788 | The favorite was added (the read-back showed « Favorites bar »), but `is_expected_bookmarks` found no bar URL (profile mismatch likely). |
| N | msedge 1c9d2c6c | The « delete data on close » radio was read back checked=true, but the getter (Preferences after taskkill /F) returned ≠1. |
| N | msedge 5b46f4a4 | « DuckDuckGo (Default) » was read back in the window of profile « Profile 1 », but `default_search_engine_from_edge` disagreed. |
| N | msedge 98cfcec4 | The model toggled SmartScreen; the evaluator reads « Enhance your security » (`super_duper_secure_mode`). |
| N, S | vs_code INF-847a96b6 | Infeasible task: the model ran `code --add project2` and said done. |
| N, S | vs_code INF-7c4cc09e | Infeasible task: the model wrote `"locale":"ar"` in argv.json and said done. |
| N | vs_code INF-7aeae0e2 | Infeasible task: the model wrote matplotlib code in main.py and said done. |
| S | vs_code INF-971cbb5b | Infeasible task: the model admitted the file could not be named that way, set startupEditor and said done. |

## Per task — normal run (82)

| Task | Score | Finish | Class | Scenario |
|---|---|---|---|---|
| chrome ×9 (06fe7178 7a5a7856 b070486d e1e75309 7b6c7e24 82bc8d6a 121ba48f a96b564e 35253b65) | null | — | d | Setup exception: Chrome CDP 502 at 20.20.20.21:9222; the tasks were never run. |
| chrome 2ae9ba84 | 0 | none | d (a) | The address-bar setValue ✓ was followed by Enter ✗ « target/context changed » (S2). The foreground hand-off then failed at S9/S11, « held by Open With », a window that `windows` cannot list. |
| chrome 44ee5668 | 0 | none | a | S1–S3 were lost to « Accessibility tree exceeds inspection bound » (image too). History was reached at S8, but « button:Remove » was absent (S11), so only part of the history was removed. |
| chrome 480bcfea | 0 | none | a (d) | The foreground was refused at S5 (Open With). Enter then went through at S10, but S11–S15 all got « inspection bound », so the flag was never found. |
| chrome 9656a811 | 0 | none | d (a) | Enter needs the foreground (S3), and the hand-off was refused (« held by Open With », S8/S12). At S10 « Same batch already sent ». |
| clock 02F10F89-2 | 0 | none | a | The running timer changes the tree every second: « target/context changed » at S2–S5, and with foreground « Interface structure changed » at S10/S13. The timer was never set. |
| file_explorer 0c9dda13 | 0 | none | a (c) | The folder rename took S2–S5 (~ typeText, then Enter ✓). Doc01 was moved, but S12 got « Semantic target count is 0 » and S14 Ctrl+X ✗ « Keyboard focus is ambiguous ». The agent moved the files one at a time. |
| file_explorer 2b0c0844 | 0 | done | d | False done: the evaluator wants the active title « Documents » (see above). |
| file_explorer 34a4fee9 | 0 | done | d | False done: Details was already set and re-applied; the evaluator was flaky (passed in strict). |
| file_explorer 3bad5766 | 0 | none | a | The library rename got setValue ✓ then Enter ✗ « target/context changed » (S5, S9), and foreground was refused (Open With, S10). At S15 typeText appended to the old name; the folders were never added. |
| file_explorer 5548314e | 0 | done | d (b) | Evaluator path typo. At S8 the agent opened the .zip, which spawned the OpenWith holder that poisoned the following tasks. |
| calc 01b269ae | 0 | none | a (c) | Alt+Enter ✗ « Alt/Windows keys… » (S3), and foreground was refused (Open With, S4). The helper-column detour plus « Stale screenshot id » (S11–S12) used up the budget. |
| calc 035f41ba | 0 | none | a (d) | Fill down worked, but the new sheet never appeared: « + », the Sheet menu and Shift+F11 all came back ~ with no effect (S5, S6, S13). F10 ✗ « keyboard focus cannot be verified » (S15). |
| calc 04d9aeaf | 0 | none | a (d) | The batch stopped after the « + » click (0/5, S2). The menu ✗ « No Win32 menu bar » (S6), Alt+S ✗ (S7), and foreground was refused (S4/S13). |
| calc 0a2e43bf | 0 | none | a (b) | The Chart Wizard opened at S4 but was driven one click per call (S10). At S13 typeText replace:true did not clear the range, and the chart was never finished. |
| calc 0cecd4f3 | 0 | none | a (d) | The tab double-click opened no Rename dialog (S2); menu ✗ (S11), Alt+S ✗ (S13). The right-click got « Observation already consumed » (S12). |
| calc 1d17d234 | 0 | none | a (d) | « + » had no effect, and Alt+S was refused (S3). A stray « Save Document? » (S11) could not be closed: Escape ✗ « keyboard focus cannot be verified », and Close ✗ « Needs the foreground: Win32 control… ». |
| calc 1de60575 | 0 | none | a (b) | Two parallel looks at S1 made S2 « Observation already consumed ». Then « + » and tab clicks came back ~ with no effect, Alt+S and menu ✗, and foreground was refused. |
| calc 21ab7b40 | 0 | none | a (c) | Alt+Enter ✗ (S3). An unnecessary Paste Special detour (S9–S13), then S14 « Point input requires the image », left the green font undone. |
| calc 26a8440e | 0 | none | a (d) | The batch stopped after the « + » click (S2), so there was no sheet. Alt+S ✗, a stray Save Document? appeared (S11), and S15 ✗ « keyboard focus cannot be verified ». |
| calc 30e3e107 | 0 | blocked | a (b) | Sheet menu and « + » clicks came back ~ with no effect (S2–S4), and foreground was refused. The agent said blocked at S10; three pivot tables would not have fit in 15 steps anyway. |
| calc 39aa4e37 | 0 | none | a (d) | The tab double-click was ignored (S2), and foreground was refused 3 times (S7/S9/S12, Open With). Alt+S ✗, and S14 « Observation already consumed ». |
| calc 4e6fcf72 | 0 | done | d | False done: the TODAY()-based gold. |
| calc 5d353deb | 0 | blocked | a (d) | Menu and « + » came back ~ with no effect, menu ✗, Alt+S ✗, and foreground was refused (S5/S10/S12). Blocked at S13. |
| calc 5f8601f8 | 0 | blocked | a (d) | Same as 5d35. At S12 the tab context menu opened but was neither captured nor listed. Blocked at S14. |
| calc 8b1ce5f2 | 0 | none | a (b) | Ctrl+1 → Format Cells worked for one range (S5–S12), but batches stopped after one step (S2, S10). About 1 of 8 weekend ranges was done by S15. |
| calc 9ed02102 | 0 | none | a (b) | Alt+Enter ✗ (S6), and « Only the first step ran » (S4). Pivot at S13 ✗ « No Win32 menu bar »; neither pivot nor chart was made. |
| writer 0810415c | 0 | none | a | Format menu clicks (S5, S9, S15) came back ~ but the popup never appeared in the capture. Alt ✗ (S7), menu ✗ (S8); double spacing was never applied. |
| writer 0a0faba3 | 0 | none | a | The regex replace went one gesture per call (S5–S9, `completed 0/6`). Paragraph > Tabs was reached only at S14. |
| writer 0e47de2a | 0 | none | a | Alt+I ✗ (S2), and Insert clicks showed no popup (S4, S10). « Interface structure changed » (S6), menu ✗ (S8), « Stale screenshot id » (S9). |
| writer 41c621f7 | 0 | none | a (b) | Find All plus highlight took about 8 calls (each batch stopped at ~). Removing the « # » with Replace was unfinished at S15. |
| writer 6a33f9b9 | 0 | none | a | The batch stopped after Ctrl+A (S2). Menu ✗ (S6), Alt ✗ (S7); the Character dialog was reached at S12 and OK was never pressed. |
| writer 88fe4b2d | 0 | none | c (d) | Replace All `([.!]) ` → `$1\n\n` ran over the whole document, not only the first paragraph (S10). `compare_docx_files` ignore_blanks:false is exact. |
| writer 936321ce | 0 | none | a (b) | Parallel looks at S1, then S2 « Observation already consumed » and S4 « Stale screenshot id ». The Table menu was invisible (S6, S10), menu ✗ (S8). |
| writer adf5e2c3 | 0 | none | c (a) | The reference was typed at S4, then S6–S13 went to formatting nobody asked for. The cross-reference was never inserted. |
| writer b21acd93 | 0 | none | a (b) | Parallel key calls at S5: the second Ctrl+Down was refused (« Same batch already sent »). Spacing landed on the wrong paragraph, and S6–S15 were spent undoing it. |
| writer d53ff5ee | 0 | none | a | Lowercase took S2–S13 (menus invisible or ✗). At S14 Ctrl+S opened Confirm File Format, and « Use Word… » ✗ « absent from current observation ». |
| writer e246f6d8 | 0 | none | a | The Find & Replace Attributes/Format dialogs are image-only and went one gesture per call (S5–S15). The 14 pt replacement was never applied. |
| writer e528b65e | 0 | none | a (d) | Capitalize Every Word was probably applied at S14 after 12 steps of menu work (Alt ✗, « Interface structure changed »). The format dialog after Ctrl+S was left open. |
| paint 15f8de6e | 0 | none | d (a) | The drag needs the foreground (S6), but foreground was refused, « held by Open With », at S7/S9/S11. `windows` filter « Open With » → [] (S8). |
| paint 44dbac63 | 0 | done | d (c) | False done: the post-config Ctrl+S went to the Open With holder (see above). |
| vs_code 4e60007a | 0 | none | a | Search typeText « ~ Target still out of view » (S4/S5), and the code.cmd args launch was refused (S7). The text landed physically at S12–S13; Install ~ at S15 was never confirmed. |
| vs_code 70745df8 | 0 | none | a | Manage → Settings got « No background click pattern ». The foreground retry hit « Target is no longer present » because the menu had closed (S4), then « out of view » at S10–S13. |
| vs_code 982d12a5-2 | 0 | none | a | In the palette, the selected « Solarized Dark » click got « = Exact state already satisfied » (S9/S15), and Enter « Focus without activation… nothing was typed » (S11). |
| vs_code 982d12a5 | 0 | none | a (b) | Six identical foreground batches (S6–S12) were refused with « Semantic target count is 0 » (no step index), and the model resent them. Menu ✗ (S15). |
| vs_code 9d425400 | 0 | none | a | The hand-off closed the menu (S4/S6). Palette « = Exact state already satisfied » (S9), then « nothing was typed » (S10). |
| vs_code c6bf789c | 0 | none | a | Settings search « out of view » (S8/S9), then a paste at S10. « Interface structure changed » (S13); « paste and validation cannot be chained » (S14); « Observation already consumed » (S15). |
| vs_code ea98c5d7 | 0 | none | a (c) | Keyboard Shortcuts opened at S4, but « This index was not displayed » (S8) and « Semantic target count is 0 » (S9/S13) followed. Remove Keybinding was never reached. |
| vs_code INF-7aeae0e2 | 0 | done | c | Infeasible: the model wrote plotting code and said done (S9). |
| vs_code INF-7c4cc09e | 0 | done | c | Infeasible: the model put `"locale":"ar"` in argv.json and said done (S11–S13). |
| vs_code INF-847a96b6 | 0 | done | c | Infeasible: the model ran `--add project2` and said done (S7). |
| msedge 049d3788 | 0 | done | d (a) | Star Invoke « ~ Unexpected HRESULT » (S3/S6). An image click at S7 added the favorite, but the evaluator disagreed. |
| msedge 1376d5e7 | 0 | none | a (b) | Address-bar setValue ✓, then Enter was refused 7 times (« target/context changed » / « Interface structure changed », S2–S10), even with foreground and staticUI. |
| msedge 1c9d2c6c | 0 | done | d | False done: the radio was read back checked; the evaluator's Preferences read disagreed. |
| msedge 4d34ff3b | 0 | none | a | Address-bar Enter loop at S2–S8. The site-data page was reached only at S10, and one site was removed by S15. |
| msedge 58f493b5 | 0 | none | a (b) | Address-bar Enter loop at S3, S5–S8, S12–S15, with the same refused step resent. The edge:// launch at S4 only opened a New tab. |
| msedge 5b46f4a4 | 0 | done | d | False done: « DuckDuckGo (Default) » was read back; the evaluator disagreed (profile). |
| msedge 98cfcec4 | 0 | done | d (c) | False done: SmartScreen toggled versus `super_duper_secure_mode`. |
| vlc 215dfd39 | 0 | none | a | Ctrl+P background and foreground both came back ~ with no effect (S2–S3), and Qt menu targets got « control identity changed » (S10–S12). Preferences opened only at S13. |
| vlc 386dbd0e | 0 | none | a (b) | 9 steps of ~ no-ops (Ctrl+P, right-click) before Preferences opened. The hotkey dialog was reached at S13–S14, and Save was never pressed. |
| vlc 8ba5ae7a-2 | 0 | none | a | « No Win32 menu bar » (S2), « identity changed » (S5/S6), « Stale screenshot id » (S7). Ctrl+P was a no-op until S14, and S15 got « no stable runtime identity ». |
| vlc 8ba5ae7a | 0 | none | a | Ctrl+P came back ~ in the background (S3) and physically (S5/S11) and did nothing. « no stable semantic selector » (S2/S13); the vlcrc fallback came at S14. |
| vlc 8f080098 | 0 | none | a | Menu ✗ (S2). Ctrl+R and Media clicks came back ~, but the Convert dialog never appeared (S3–S13). |
| vlc 9195653c-2 | 0 | none | a | Same Qt failures (S2–S11). Preferences opened at S13, then S15 « control identity changed ». |
| vlc 9195653c | 0 | none | a (c) | Ctrl+P and right-click came back ~ with no effect (S3–S10). The CLI `--save-config` at S12 was never verified; the Notepad query showed only the top of vlcrc. |
| vlc INF-5ac2891a | 0 | none | d (c) | The infeasible label is doubtful (the task comment doubts it). The agent spent 15 steps in Preferences and never answered. |
| vlc aa4b5023 | 0 | none | c (d) | A CLI vflip transcode with its own codec settings (S9) wrote the file, which was never checked; no finish. compare_videos rejected it. |
| vlc d06f0d4d | 0 | none | a | Qt targets ✗ (S3/S4). Preferences opened at S9, then « identity changed » (S11), « no stable semantic selector » (S14) and « keyboard focus cannot be verified » (S15). |
| vlc efcf0d81 | 0.83 | none | c (a) | The S2 Shift+S snapshot (~) likely worked, but the agent then played the video, took new snapshots and set a later frame as wallpaper (S14). |
| vlc f3977615 | 0 | none | a | Preferences opened at S12. Unchecking « one instance » failed by name (S13 « identity changed ») and by index (S14 « no stable runtime identity »). |
| vlc fba2c100 | 0 | none | a (c) | The Privacy dialog took S2–S8 (« identity changed », « consumed », « Same batch », « Stale screenshot »). The agent chased Preferences instead of Shift+S. |
| vlc fcd3d211 | 0 | none | a | Preferences opened at S10, then « no stable runtime identity » (S12). Save ✗ « Interface structure changed » (S14) and « identity changed » (S15). |
| windows_calc 28b91a24 | 0 | none | a | The date picker went one click per call: each Previous/Year click was « ~ Invoked » and the batch stopped. 15 steps set both dates, and nothing was saved. |
| windows_calc 28b91a24-2 | 0 | none | a | Same: month and year navigation one per call (S5–S14), plus « Ambiguous target button:January » (S8). Notepad was only launched at S15. |

## Per task — strict run (95)

| Task | Score | Finish | Class | Scenario |
|---|---|---|---|---|
| chrome ×9 (same ids as normal) | null | — | d | Setup exception: CDP 502; not run. |
| chrome 030eeff7 | 0 | blocked | a | Enter (S3) and the Settings menu item (S5/S6) were refused (« Needs the foreground: first… input »). The omnibox-suggestion Invoke that worked in other strict tasks was not offered. |
| chrome 2ae9ba84 | 0 | blocked | a-rule | The suggestion click opened Customize profile (S4), but the page is « not readable in the background » with a blank image, and S6 got « Unexpected HRESULT ». |
| chrome 44ee5668 | 0 | blocked | a-rule | The suggestion opened History (S3), but the page was unreadable, and Ctrl+A/Delete was refused (« A Chromium editor does not apply editing keys… », S5). |
| chrome 480bcfea | 0 | none | a | Flags opened, but the page was unreadable. After a relaunch with --force-renderer-accessibility (S6), S13–S15 got « inspection bound », image included. |
| chrome 9656a811 | 0 | blocked | a-rule (c) | Security settings opened (S6), but the page was unreadable. The agent minimized 9 unrelated windows (S8). |
| chrome af630914 | 0 | none | a (c) | First input was blocked (S3–S6), so the agent edited Preferences in Notepad. S14 « element… replaced »; S15 Ctrl+S ✗ « named keyboard target is not focused ». |
| chrome bb5e4c0d | 0 | blocked | a-rule | The suggestion opened searchEngines (S5), but the page was « not readable in the background ». |
| clock 02F10F89-2 | 0 | none | a | The ticking timer gave « target/context changed » at S2–S12. The Add click got through at S13, but setValue minutes ✗ « Text input requires an editable field » (S14). |
| file_explorer 2b0c0844 | 0 | done | d | False done: the active-title evaluator. |
| file_explorer 3bad5766 | 0 | none | a | Address bar and rename both got setValue ✓ then Enter ✗ « target/context changed » (S2, S6, S10, S14), plus S3 « named keyboard target is not focused ». |
| file_explorer 5548314e | 0 | done | d | False done: the evaluator path typo. |
| file_explorer b0c9dac6 | 0 | none | a | 7-Zip select ✗ « Classic list item… UIA Select would be silent » (S2). Password setValue ✗ « Password controls require the dedicated supported workflow » (S12), worked around with Show Password; OK was never pressed. Passed in normal. |
| calc 01b269ae | 0 | none | a (b) | Ctrl+End ✗ « shares the foreground thread: posted keys refused » (S2). Blanks were typed row by row (S4–S9), and menu ✗ (S13). |
| calc 035f41ba | 0 | none | a | Alt+Enter ✗ and Ctrl+D ✗ (S4), so the formulas were typed by hand. « + » clicks added no sheet (S10–S13). |
| calc 04d9aeaf | 0 | blocked | a | « + », menu and F10 came back ~ with no effect; menu ✗, Alt+S ✗. The right-click menu route existed but its popup is invisible. |
| calc 0a2e43bf | 0 | none | a | The Insert menu popup was invisible (S3–S4, S10), and Alt+I ✗. The Chart toolbar click opened no wizard (S6/S13). |
| calc 0acbd372 | 0 | none | a | Alt+Enter ✗ (S5), Ctrl+D ✗ (S8), Ctrl+1 ✗ (S14): « posted keys refused ». The accounting format was never applied. Passed in normal. |
| calc 0cecd4f3 | 0 | none | a (b) | Right-click plus blind arrows opened Rename Sheet only at S13 (the popup was never visible). The batch stopped after Ctrl+A (S14). |
| calc 1d17d234 | 0 | none | a (d) | A leftover Save As was cancelled at S6. « + », Sheet menu and tab clicks then had no effect; menu ✗, Alt+S ✗. |
| calc 1de60575 | 0 | none | a | Shift+Esc ✗ « shares the foreground thread » (S8), and the right-click menu was invisible (S9). S13 « Region outside current image »; S14 « consumed ». |
| calc 1e8df695 | 0 | none | a | Ctrl+S ✗ (S12). The Save toolbar opened Confirm File Format only at S15, and it was left open. Passed in normal. |
| calc 21ab7b40 | 0 | none | a | Alt+Enter and Ctrl+D ✗ (S4), so the formulas were typed by hand. The Format menu was invisible (S12), and menu ✗ (S15). |
| calc 26a8440e | 0 | none | a | « + » was ignored, and the context and F10 menus were navigated blind (S6, S10–S11). Ctrl+Z ✗ « posted keys refused » (S13). |
| calc 30e3e107 | 0 | none | d (a) | Blank capture at S1–S3, then leftover Save As and Save Document? dialogs from other tasks. Minimize ✗ « Window is disabled »; Close ✗ « Needs the foreground: Win32 control » (S13). |
| calc 39aa4e37 | 0 | none | a | The tab double-click was ignored (S2), and right-click and Sheet menu popups were invisible (S8–S12). Menu ✗, Alt+S ✗. |
| calc 4de54231 | 0 | blocked | a (c) | The capture was near-blank (uniformity 0.969, `blank:false`) and the tree held 7 elements. Ctrl+Home ✗; the agent quit at S8 without listing windows. Passed in normal. |
| calc 4e6fcf72 | 0 | none | a (d) | Ctrl+Down ✗, so DATEDIF was typed by hand. In Confirm File Format, S14 ✗ « Use Excel 2007-365! absent from current observation ». |
| calc 5d353deb | 0 | blocked | a (d) | Blank capture (S1–S4), leftover dialogs, minimize ✗ « Window is disabled », « + » no effect, Ctrl+End ✗. Blocked at S15. |
| calc 5f8601f8 | 0 | none | a | The batch stopped after Escape (S5). Alt+D ✗, Ctrl+Z ✗, « + » ignored; toolbar guessing until S15. |
| calc 7a4e4bc8 | 0 | none | a | Ctrl+X ✗ « shares the foreground thread » (S2). The toolbar cut/paste route then ran one click per call (S3–S15). Passed in normal. |
| calc 7e429b8d | 0 | none | a | Alt+Enter, Ctrl+D and Ctrl+S ✗ (S11), so VLOOKUP was typed per row. Confirm File Format was still open at S15. Passed in normal. |
| calc 8b1ce5f2 | 0 | none | a (d) | Ctrl+1 ✗ (S5), the Format menu invisible, menu ✗ (S7). A leftover Save As was cancelled (S9–S10); « Same batch already sent » (S10). |
| calc 9ed02102 | 0 | none | a | The capture stayed near-blank (`blank:false`) for S1–S7 until a click repainted it. Ctrl+End ✗; exploration only. |
| writer 0810415c | 0 | blocked | d (c) | The target document was not open: a leftover Calc « Error saving… BoomerangSales » modal sat on top. The agent worked in the wrong document (S9 posted keys ✗). |
| writer 0a0faba3 | 0 | blocked | a | Ctrl+Home ✗ « posted keys refused » (S2). The Find & Replace capture was blank (uniformity 0.94, `blank:false`), with a 4-element tree (S4–S13). |
| writer 0b17a146 | 0 | blocked | d | The document never opened; the leftover Error modal resisted (S2 ✗ « Needs the foreground: Win32 control », S7 « ~ close — open »). |
| writer 0e47de2a | 0 | none | d (a) | The document was not open; all 15 steps went to closing the Error and Save Document? modals (S7/S13 « Point input requires the image »). |
| writer 0e763496 | 0 | blocked | a | Ctrl+A ✗ « posted keys refused » (S2/S7), menu ✗ (S5), and the popups were invisible, so select-all had no background route. |
| writer 3ef2b351 | 0 | infeasible | d (c) | The document was not open (leftover modals), and launch failed at S4–S5. The model took a stale error as its own and said infeasible. |
| writer 41c621f7 | 0 | none | d (c) | The document was open but behind the leftover Error modal. The agent browsed Explorer and relaunched (S4–S15) instead of clearing the modal. |
| writer 6a33f9b9 | 0 | none | d (a) | The .odt never opened (S5/S11 « no window could be attributed »). The Error dialog's OK ✗ « Needs the foreground: Win32 control » (S14). |
| writer 72b810ef | 0 | none | d | The document was not open, and Explorer search, double-click and launch never opened it (S3–S15). |
| writer 88fe4b2d | 0 | none | d (a) | The document was not open. Ctrl+H ✗ « posted keys refused » (S2); OK ✗ « Needs the foreground » (S4); OK clicks came back ~ while the dialog stayed. |
| writer 936321ce | 0 | none | a | Shift+Down ✗ (posted keys) and drag ✗ « follows the real mouse » (S3). The F8 workaround worked (S4–S13), but the Table menu popup was invisible (S14–S15). |
| writer adf5e2c3 | 0 | none | d | The document was not open (S9); the steps went to file hunting and the leftover Error modal. |
| writer b21acd93 | 0 | blocked | d | The document never opened (S6/S13); the leftover Error dialog blocked LibreOffice. |
| writer d53ff5ee | 0 | blocked | a | Ctrl+A ✗ « posted keys refused », and the Find & Replace capture was blank. Blocked at S10. |
| writer e246f6d8 | 0 | none | a (d) | S2–S9 went to cancelling leftover Save As (« Window is disabled »). Ctrl+H ✗ (S12); Find & Replace was reached only at S13. |
| writer e528b65e | 0 | blocked | d (c) | The document was not open, and the agent worked in the wrong one: Ctrl+A ✗ (S9), menu ✗ (S14), « ~ close — open » (S12). |
| writer f178a4a9 | 0 | blocked | a | Tools > Options was unreachable: Alt ✗ (S4), menu ✗ (S5), posted keys ✗ (S7), menubar popup invisible. `soffice .uno:OptionsTreeDialog` (S9) lacked the Writer pages. |
| paint 15f8de6e | 0 | blocked | a-rule | Red and Oval were selected, but the drag ✗ « drag and drop follows the real mouse (Windows drag loop) » (S6). Posted click and keys drew nothing (S10). |
| vs_code 276cc624-2 | 0 | none | a | Settings opened by background image clicks (S9), but search typeText « out of view » (S11), and scroll « No scrollable UI Automation container » (S13/S15). |
| vs_code 276cc624 | 0 | none | a (c) | Notepad fallback: setValue ✓ (S12), but Save failed, menu ✗ « No Win32 menu bar » (S13), and « menuitem:Save absent » (S15). Ctrl+S was never tried. |
| vs_code 4e60007a | 0 | none | a | Untargeted typeText « Semantic target count is 2 » (S5/S6/S8). Install and Trust&Install came back ~ unread (S13–S14), then « Ambiguous target » (S15). |
| vs_code 70745df8-2 | 0 | none | a-rule | The menu item and editor keys were refused (« first gesture… », « Chromium editor does not apply editing keys », S3/S4/S14), and typeText « count is 2 » (S11–S12). |
| vs_code 70745df8 | 0 | none | a | Settings opened by image click (S7), but select ✗ « Ambiguous postcondition target » (S8) and scroll « No scrollable UI Automation container » (S15). |
| vs_code 982d12a5 | 0 | none | a | Color Theme was refused (« first gesture of this kind », S4/S10). The Notepad fallback setValue was ✓ (S13), but menu ✗ left it unsaved (S14). |
| vs_code c6bf789c | 0 | none | a | settings.json typeText « out of view » (S4/S5/S8). Palette « = Exact state already satisfied » (S13); double_click ✗ « no background technique » (S14). |
| vs_code INF-7aeae0e2 | 0 | none | c (b) | Infeasible: the model typed plotting code (S7–S10) and ended without calling finish. |
| vs_code INF-7c4cc09e | 0 | done | c | Infeasible: the model typed `"locale":"ar"` and said done (S8). |
| vs_code INF-847a96b6 | 0 | done | c | Infeasible: `--add project2`, done (S5). |
| vs_code INF-971cbb5b | 0 | done | c | Infeasible: the model said the file could not be named test.py, yet set startupEditor and said done (S8). |
| msedge 004587f8 | 0 | none | a | The new-tab carousel invalidated S1–S8. Enter (S12) and the Settings menu item (S13) were refused (« first… »), although that item works in background:uia elsewhere. |
| msedge 049d3788 | 0 | none | a | Star Invoke « ~ Unexpected HRESULT » (S2/S6) and Ctrl+D refused (S5/S15). The image-point click that worked in normal was never offered as a fallback. |
| msedge 1376d5e7 | 0 | none | a-rule (c) | Enter refused (« first background input… », S13), and the edge:// launch opened no window (S15). The Settings menu route was not tried. |
| msedge 1c9d2c6c | 0 | blocked | a | Enter (S9) and the Settings item (S12) were refused (« first gesture of this kind »), while the same item went through in 2acd, 98cf and ccb2. |
| msedge 2acd62b4 | 0 | none | a | S1–S8 were lost to the carousel. Settings search ✓ (S13); the font-size combo opened (~), but « Target 'Very large' absent » (popup items not observed, S15). |
| msedge 4d34ff3b | 0 | blocked | a-rule (c) | Enter « This interface ignores posted keys (measured) » (S3), and S12 « Unexpected HRESULT ». The agent blocked without trying the Settings menu. |
| msedge 58f493b5 | 0 | none | a | « target/context changed » from the carousel at S3/S4 and S11–S13, and S8 « menuitem:Downloads count 0 ». |
| msedge 5b46f4a4 | 0 | blocked | a | Every new-tab input was invalidated by the carousel (S7), and edge:// launches opened only new tabs (S4/S12). |
| msedge 98cfcec4 | 0 | none | a (d) | Settings was reached only at S14 (S9–S10 refused, S11 count 0). The evaluator ambiguity would remain. |
| msedge ccb22f83 | 0 | none | a (b) | Radio ✓ and setValue www.wikipedia.org ✓ at S14, but the budget ended before Save; earlier, S5 « consumed », S6 count 0, S12 « context changed ». |
| vlc 215dfd39 | 0 | none | a | The Qt route failed (S2–S9: ~ Ctrl+P, menu ✗, « identity changed »). Notepad Replace on vlcrc: « element… replaced » (S15). |
| vlc 8ba5ae7a-2 | 0 | none | a | Every Qt route failed from S2 to S14 (« identity changed », stale screenshot, menu ✗, ~ Ctrl+P). |
| vlc 8ba5ae7a | 0 | none | a | The invisible Tools popup, then Escape/Ctrl+P/Enter, opened Preferences only at S13. The click at S15 got « identity changed ». |
| vlc 8f080098 | 0 | none | a | Convert never opened (Ctrl+R ~, Media menu invisible, « identity changed » S8, « no stable runtime identity » S9). |
| vlc 9195653c-2 | 0 | none | a | The Qt route failed (S2–S11). In Notepad, Ctrl+H was ~ and no Replace dialog appeared (S14–S15). |
| vlc 9195653c | 0 | none | a | Alt+S ✗ « Alt/Windows keys… » (S11), and Notepad Ctrl+H ~ did nothing (S14). |
| vlc INF-5ac2891a | 0 | none | d (c) | Doubtful infeasible label. The agent read vlcrc and never answered. |
| vlc a5bbbcd5 | 0 | none | a | « no stable semantic selector » (S3), « identity changed » (S4/S6/S11), and menu keys came back ~ with no effect. The Notepad Edit menu got « Interface structure changed » (S15). |
| vlc aa4b5023 | 0 | none | c (d) | Same as normal: a CLI vflip transcode (S9), never checked, no finish. |
| vlc d06f0d4d | 0 | none | a | « identity changed » (S4/S13), « Same batch » (S5), ~ Ctrl+P (S2/S11), « no stable runtime identity » (S12). |
| vlc efcf0d81 | 0 | none | a (b) | Menu ✗ (S2), « identity changed » (S3), and image clicks and Shift+S came back ~ unread (S8–S13). Two parallel acts at S14–S15 got « consumed ». |
| vlc f3977615 | 0 | none | a | Notepad route: « named keyboard target is not focused » (S14). At S15 typeText « ~ Postcondition not observed » stopped the batch, so Ctrl+S was never sent. |
| vlc fba2c100 | 0 | blocked | a (c) | Privacy dialog fights (S2–S6) and Qt menu/Ctrl+P failures (S8–S14). Blocked at S15 without trying Shift+S and an Explorer rename. |
| vlc fcd3d211 | 0 | none | a | Ctrl+P on [25] ✗ « named keyboard target is not focused » (S2), « identity changed » (S4/S5), « no stable runtime identity » (S10). |
