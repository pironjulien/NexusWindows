# navi-claude (control: the arena's Navi agent, real mouse and keyboard, no NexusWindows) on WindowsAgentArena: claude-opus-5-5, reference mode

Evaluated 3/3 tasks; score 3.0 (100.0 %); without the rehearsal tasks 3.0/3.
Cost 1.09 $ (mean 0.363 $/task, median 0.322 $), projection for 154 tasks: 56 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 2/3 tasks (19 events) |
| Keys injected in the session | 3/3 tasks (416 events) |
| Another window held in front | 3/3 tasks (14 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/3 tasks; 0 steps in the background |
| False successes (done, evaluator 0) | 0/3 |
| Finished « blocked » (no background route left) | 0/3 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 0 calls; window held in front 0 times in 0 tasks; mouse 0, keys 0 events |
| Routes reported |  |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| notepad | 366de66e-cbae-4d72-b042-26390db2b145-WOS | 1 | DONE | 7 | 0.322 | 225 | 8 | 166 | 6 | 0 | 0 |
| settings | 9504989a-0d6e-4017-aefb-d359f6c752aa-wos | 1 | DONE | 5 | 0.254 | 91 | 0 | 170 | 4 | 0 | 0 |
| libreoffice_calc | 0bf05a7d-b28b-44d2-955a-50b41e24012a-WOS | 1 | DONE | 8 | 0.512 | 126 | 11 | 80 | 4 | 0 | 0 |
