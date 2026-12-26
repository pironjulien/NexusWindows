# nexus-claude on WindowsAgentArena: claude-opus-5-6, strict background mode

Evaluated 12/12 tasks; score 8.9 (74.2 %); without the rehearsal tasks 0.0/0.
Cost 3.60 $ (mean 0.300 $/task, median 0.258 $), projection for 154 tasks: 46 $.
Not stopped early (no budget, stop or API refusal).
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent of this bench, control included):
- Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run).
- Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default folder: the arena's Chrome tasks found no debugging port); the same files through a junction.
- Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026).
- The tabs setups wait for the browser's debugging port before connecting (it answered 502 for a few seconds after launch).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 1/12 tasks (125 events) |
| Keys injected in the session | 0/12 tasks (0 events) |
| Another window held in front | 2/12 tasks (6 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/12 tasks; 142 steps in the background |
| False successes (done, evaluator 0) | 1/12 (right after a NexusWindows ✓: 0) |
| Finished « blocked » (no background route left) | 1/12 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 9 calls; window held in front 8 times in 4 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 62, background:shell 1, background:uia 79 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 7 | 0.207 | 33 | 0 | 0 | 0 | 0 | 7 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 0 | - | 15 | 0.350 | 68 | 0 | 0 | 2 | 0 | 10 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 9 | 0.242 | 36 | 0 | 0 | 0 | 0 | 7 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 7 | 0.152 | 20 | 0 | 0 | 4 | 0 | 5 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 1 | DONE | 13 | 0.240 | 38 | 0 | 0 | 0 | 0 | 12 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 0 | DONE | 15 | 0.586 | 138 | 125 | 0 | 0 | 0 | 35 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | DONE (false success) | 4 | 0.182 | 20 | 0 | 0 | 0 | 0 | 2 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 11 | 0.274 | 68 | 0 | 0 | 0 | 0 | 12 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 4 | 0.115 | 17 | 0 | 0 | 0 | 0 | 3 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.906493 | DONE | 14 | 0.470 | 66 | 0 | 0 | 0 | 0 | 12 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | DONE | 15 | 0.439 | 83 | 0 | 0 | 0 | 0 | 15 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 1 | DONE | 12 | 0.342 | 64 | 0 | 0 | 0 | 0 | 22 |
