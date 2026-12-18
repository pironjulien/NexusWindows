# nexus-claude on WindowsAgentArena: claude-opus-5-5, strict background mode

Evaluated 16/16 tasks; score 2.0 (12.5 %); without the rehearsal tasks 2.0/15.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Not stopped early (no budget, stop or API refusal).
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent of this bench, control included):
- Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run).
- Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default folder: the arena's Chrome tasks found no debugging port); the same files through a junction.
- Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026).
- The tabs setups wait for the browser's debugging port before connecting (it answered 502 for a few seconds after launch).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 0/16 tasks (0 events) |
| Keys injected in the session | 0/16 tasks (0 events) |
| Another window held in front | 5/16 tasks (19 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/16 tasks; 49 steps in the background |
| False successes (done, evaluator 0) | 0/16 (right after a NexusWindows ✓: 0) |
| Finished « blocked » (no background route left) | 5/16 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 27 calls; window held in front 118 times in 2 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 49 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0e763496-b6bb-4508-a427-fad0b6c3e195-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 12 |
| libreoffice_writer | 3ef2b351-8a84-4ff2-8724-d86eae9b842e-WOS | 0 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 41c621f7-3544-49e1-af8d-dafd0f834f75-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 4bcb1253-a636-4df4-8cb0-a35c04dfef31-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 4 | 0 | 2 |
| libreoffice_writer | 6a33f9b9-0a56-4844-9c3f-96ec3ffb3ba2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| libreoffice_writer | 72b810ef-4156-4d09-8f08-a0cf57e7cefe-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| libreoffice_writer | 88fe4b2d-3040-4c70-9a70-546a47764b48-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 936321ce-5236-426a-9a20-e0e3c5dc536f-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 20 |
| libreoffice_writer | INF-bb8ccc78-479f-4a2f-a71e-d565e439436b-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | adf5e2c3-64c7-4644-b7b6-d2f0167927e7-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | b21acd93-60fd-4127-8a43-2f5178f4a830-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | d53ff5ee-3b1a-431e-b2be-30ed2673079b-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 4 | 0 | 3 |
| libreoffice_writer | e246f6d8-78d7-44ac-b668-fcf47946cb50-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 5 | 0 | 4 |
| libreoffice_writer | e528b65e-1107-4b8c-8988-490e4fece599-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | f178a4a9-d090-4b56-bc4c-4b72a61a035d-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 4 | 0 | 6 |
