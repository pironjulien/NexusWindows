# nexus-claude on WindowsAgentArena: claude-opus-5-5

Evaluated 12/12 tasks; score 7.1 (58.8 %); without the rehearsal tasks 0.0/0.
Cost 3.28 $ (mean 0.273 $/task, median 0.271 $), projection for 154 tasks: 42 $.

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | not measured (run before the observer) |
| Keys injected in the session | not measured (run before the observer) |
| Another window held in front | not measured (run before the observer) |
| Steps NexusWindows ran with real input (its own report) | 48 steps in 8/12 tasks; 65 steps in the background |
| False successes (done, evaluator 0) | 1/12 |
| Routes reported | background:messages 21, background:shell 1, background:simulated-activation 2, background:uia 41, physical:native 48 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 1 | DONE | 10 | 0.193 | 19 | n/m | n/m | n/m | 3 | 5 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 0 | - | 15 | 0.265 | 42 | n/m | n/m | n/m | 12 | 6 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | DONE | 9 | 0.281 | 27 | n/m | n/m | n/m | 1 | 9 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 14 | 0.410 | 90 | n/m | n/m | n/m | 0 | 3 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.377 | 50 | n/m | n/m | n/m | 18 | 2 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 1 | DONE | 9 | 0.277 | 28 | n/m | n/m | n/m | 1 | 4 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | DONE (false success) | 10 | 0.263 | 28 | n/m | n/m | n/m | 1 | 1 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 9 | 0.180 | 25 | n/m | n/m | n/m | 0 | 6 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.092 | 8 | n/m | n/m | n/m | 0 | 1 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 15 | 0.335 | 43 | n/m | n/m | n/m | 2 | 7 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | DONE | 10 | 0.251 | 31 | n/m | n/m | n/m | 10 | 4 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 0 | - | 15 | 0.358 | 52 | n/m | n/m | n/m | 0 | 17 |
