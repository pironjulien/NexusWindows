# nexus-claude on WindowsAgentArena: claude-opus-5-5

Evaluated 12/12 tasks; score 9.0 (75.0 %); without the rehearsal tasks 0.0/0.
Cost 2.69 $ (mean 0.224 $/task, median 0.203 $), projection for 154 tasks: 34 $.

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | not measured (run before the observer) |
| Keys injected in the session | not measured (run before the observer) |
| Another window held in front | not measured (run before the observer) |
| Steps NexusWindows ran with real input (its own report) | 25 steps in 8/12 tasks; 52 steps in the background |
| False successes (done, evaluator 0) | 1/12 |
| Routes reported | background:messages 22, background:shell 1, background:simulated-activation 2, background:uia 27, physical:native 25 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 9 | 0.178 | 20 | n/m | n/m | n/m | 2 | 5 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 1 | DONE | 15 | 0.260 | 34 | n/m | n/m | n/m | 1 | 6 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 11 | 0.280 | 29 | n/m | n/m | n/m | 0 | 10 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 0 | - | 15 | 0.274 | 38 | n/m | n/m | n/m | 5 | 2 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.321 | 58 | n/m | n/m | n/m | 4 | 4 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 1 | DONE | 6 | 0.204 | 21 | n/m | n/m | n/m | 1 | 3 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | DONE (false success) | 3 | 0.131 | 6 | n/m | n/m | n/m | 1 | 1 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 9 | 0.184 | 31 | n/m | n/m | n/m | 0 | 6 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.091 | 7 | n/m | n/m | n/m | 0 | 1 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 1 | - | 15 | 0.368 | 33 | n/m | n/m | n/m | 1 | 5 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | DONE | 5 | 0.201 | 23 | n/m | n/m | n/m | 10 | 4 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 1 | DONE | 10 | 0.193 | 32 | n/m | n/m | n/m | 0 | 5 |
