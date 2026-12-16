# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 12/12 tasks; score 9.1 (75.5 %); without the rehearsal tasks 0.0/0.
Cost 3.45 $ (mean 0.288 $/task, median 0.278 $), projection for 154 tasks: 44 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 2/12 tasks (26 events) |
| Keys injected in the session | 6/12 tasks (84 events) |
| Another window held in front | 8/12 tasks (34 events) |
| Steps NexusWindows ran with real input (its own report) | 30 steps in 7/12 tasks; 60 steps in the background |
| False successes (done, evaluator 0) | 1/12 |
| Finished « blocked » (no background route left) | 0/12 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 7 calls; window held in front 1 times in 1 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 29, background:shell 1, background:uia 30, physical:native 30 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 15 | 0.452 | 34 | 10 | 14 | 2 | 8 | 6 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 1 | DONE | 14 | 0.300 | 45 | 0 | 4 | 2 | 2 | 6 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 9 | 0.270 | 23 | 0 | 0 | 0 | 0 | 10 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 9 | 0.152 | 21 | 0 | 0 | 0 | 0 | 5 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.278 | 48 | 0 | 8 | 8 | 2 | 9 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 1 | DONE | 10 | 0.278 | 42 | 16 | 0 | 1 | 1 | 4 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | DONE (false success) | 13 | 0.356 | 40 | 0 | 2 | 2 | 1 | 2 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | - | 15 | 0.245 | 45 | 0 | 0 | 0 | 0 | 6 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.092 | 6 | 0 | 0 | 0 | 0 | 1 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 15 | 0.294 | 42 | 0 | 0 | 1 | 0 | 4 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | - | 15 | 0.539 | 62 | 0 | 52 | 17 | 15 | 2 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 1 | DONE | 9 | 0.197 | 25 | 0 | 4 | 1 | 1 | 5 |
