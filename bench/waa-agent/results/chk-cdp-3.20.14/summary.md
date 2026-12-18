# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 2/2 tasks; score 0.0 (0.0 %); without the rehearsal tasks 0.0/2.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Client stalls restarted by supervise.py: 1 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 1/2 tasks (5 events) |
| Keys injected in the session | 1/2 tasks (2 events) |
| Another window held in front | 0/2 tasks (0 events) |
| Steps NexusWindows ran with real input (its own report) | 2 steps in 1/2 tasks; 2 steps in the background |
| False successes (done, evaluator 0) | 2/2 |
| Finished « blocked » (no background route left) | 0/2 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 1 calls; window held in front 2 times in 1 tasks; mouse 0, keys 0 events |
| Routes reported | background:uia 2, foreground:uia 1, physical:native 2 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| notepad | 366de66e-cbae-4d72-b042-26390db2b145-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 06fe7178-4491-4589-810f-2e2bc9502122-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 2 | 0 | 2 | 2 |
