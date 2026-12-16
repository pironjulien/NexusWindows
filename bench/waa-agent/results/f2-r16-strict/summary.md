# nexus-claude on WindowsAgentArena: claude-opus-5-5, strict background mode

Evaluated 12/12 tasks; score 8.1 (67.2 %); without the rehearsal tasks 0.0/0.
Cost 3.86 $ (mean 0.322 $/task, median 0.267 $), projection for 154 tasks: 50 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 1/12 tasks (4 events) |
| Keys injected in the session | 0/12 tasks (0 events) |
| Another window held in front | 3/12 tasks (7 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/12 tasks; 97 steps in the background |
| False successes (done, evaluator 0) | 0/12 |
| Finished « blocked » (no background route left) | 1/12 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 7 calls; window held in front 4 times in 4 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 57, background:shell 1, background:uia 39 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 11 | 0.256 | 32 | 0 | 0 | 2 | 0 | 5 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 0 | - | 15 | 0.218 | 39 | 0 | 0 | 2 | 0 | 5 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 8 | 0.261 | 23 | 0 | 0 | 0 | 0 | 10 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 12 | 0.233 | 27 | 0 | 0 | 3 | 0 | 5 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.273 | 54 | 0 | 0 | 0 | 0 | 7 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 1 | DONE | 13 | 0.416 | 56 | 4 | 0 | 0 | 0 | 13 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | - | 15 | 0.748 | 40 | 0 | 0 | 0 | 0 | 4 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 13 | 0.255 | 35 | 0 | 0 | 0 | 0 | 7 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.092 | 7 | 0 | 0 | 0 | 0 | 1 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 15 | 0.302 | 34 | 0 | 0 | 0 | 0 | 5 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | DONE | 15 | 0.534 | 65 | 0 | 0 | 0 | 0 | 23 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 1 | DONE | 12 | 0.275 | 29 | 0 | 0 | 0 | 0 | 12 |
