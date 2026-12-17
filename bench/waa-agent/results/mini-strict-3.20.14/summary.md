# nexus-claude on WindowsAgentArena: claude-opus-5-5, strict background mode

Evaluated 3/5 tasks; score 1.0 (33.3 %); without the rehearsal tasks 1.0/3.
Cost 0.85 $ (mean 0.240 $/task, median 0.219 $), projection for 154 tasks: 37 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 0/3 tasks (0 events) |
| Keys injected in the session | 0/3 tasks (0 events) |
| Another window held in front | 1/3 tasks (3 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/3 tasks; 30 steps in the background |
| False successes (done, evaluator 0) | 1/3 |
| Finished « blocked » (no background route left) | 1/3 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 0 calls; window held in front 0 times in 0 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 30 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| libreoffice_calc | 0bf05a7d-b28b-44d2-955a-50b41e24012a-WOS | 1 | DONE | 9 | 0.168 | 21 | 0 | 0 | 3 | 0 | 9 |
| libreoffice_writer | 41c621f7-3544-49e1-af8d-dafd0f834f75-WOS | 0 | DONE | 15 | 0.333 | 49 | 0 | 0 | 0 | 0 | 15 |
| vlc | a5bbbcd5-b398-4c91-83d4-55e1e31bbb81-WOS | 0 | DONE (false success) | 14 | 0.219 | 29 | 0 | 0 | 0 | 0 | 6 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-WOS | - | - | 4 | 0.128 | 7 | 0 | 0 | 0 | 0 | 1 |
| chrome | 7a5a7856-f1b6-42a4-ade9-1ca81ca0f263-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
