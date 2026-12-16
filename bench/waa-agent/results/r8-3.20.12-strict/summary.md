# nexus-claude on WindowsAgentArena: claude-opus-5-5

Evaluated 12/12 tasks; score 5.1 (42.2 %); without the rehearsal tasks 0.0/0.
Cost 4.07 $ (mean 0.339 $/task, median 0.319 $), projection for 154 tasks: 52 $.
Client stalls restarted by supervise.py: 1 (tasks retried from setup: 1, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 0/12 tasks (0 events) |
| Keys injected in the session | 0/12 tasks (0 events) |
| Another window held in front | 4/12 tasks (10 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/12 tasks; 84 steps in the background |
| False successes (done, evaluator 0) | 0/12 |
| Finished « blocked » (no background route left) | 1/12 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 8 calls; window held in front 1 times in 1 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 41, background:shell 1, background:uia 42 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 14 | 0.273 | 35 | 0 | 0 | 2 | 0 | 6 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 0 | - | 15 | 0.255 | 54 | 0 | 0 | 2 | 0 | 5 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 10 | 0.311 | 30 | 0 | 0 | 0 | 0 | 10 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 12 | 0.215 | 27 | 0 | 0 | 4 | 0 | 5 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.311 | 48 | 0 | 0 | 0 | 0 | 11 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 0 | - | 15 | 0.552 | 54 | 0 | 0 | 0 | 0 | 8 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | - | 15 | 0.523 | 36 | 0 | 0 | 0 | 0 | 3 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 23 | 0.514 | 1320 | 0 | 0 | 0 | 0 | 5 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.091 | 6 | 0 | 0 | 0 | 0 | 1 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 15 | 0.340 | 53 | 0 | 0 | 0 | 0 | 7 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 0 | DONE | 12 | 0.326 | 56 | 0 | 0 | 2 | 0 | 9 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 0 | - | 15 | 0.359 | 46 | 0 | 0 | 0 | 0 | 14 |
