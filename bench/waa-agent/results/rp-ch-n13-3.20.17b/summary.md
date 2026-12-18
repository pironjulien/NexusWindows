# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 16/17 tasks; score 2.0 (12.5 %); without the rehearsal tasks 2.0/15.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent of this bench, control included):
- Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run).
- Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default folder: the arena's Chrome tasks found no debugging port); the same files through a junction.
- Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026).
- The tabs setups wait for the browser's debugging port before connecting (it answered 502 for a few seconds after launch).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 2/16 tasks (10 events) |
| Keys injected in the session | 1/16 tasks (2 events) |
| Another window held in front | 4/16 tasks (13 events) |
| Steps NexusWindows ran with real input (its own report) | 3 steps in 2/16 tasks; 25 steps in the background |
| False successes (done, evaluator 0) | 6/16 |
| Finished « blocked » (no background route left) | 9/16 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 3 calls; window held in front 1 times in 1 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 9, background:simulated-activation 1, background:uia 15, foreground:uia 1, physical:native 3 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| chrome | 030eeff7-b492-4218-b312-701ec99ee0cc-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 06fe7178-4491-4589-810f-2e2bc9502122-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 2 | 0 | 2 | 2 |
| chrome | 121ba48f-9e17-48ce-9bc6-a4fb17a7ebba-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 35253b65-1c19-4304-8aa4-6884b8218fc0-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 3 | 0 | 3 |
| chrome | 44ee5668-ecd5-4366-a6ce-c1c9b8d4e938-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 480bcfea-d68f-4aaa-a0a9-2589ef319381-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 7a5a7856-f1b6-42a4-ade9-1ca81ca0f263-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 1 | 0 | 1 |
| chrome | 7b6c7e24-c58a-49fc-a5bb-d57b80e5b4c3-wos | - | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | 82bc8d6a-36eb-4d2d-8801-ef714fb1e55a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 0 | 7 | 1 | 10 |
| chrome | 9656a811-9b5b-4ddf-99c7-5117bcef0626-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 99146c54-4f37-4ab8-9327-5f3291665e1e-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | a96b564e-dbe9-42c3-9ccf-b4498073438a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | af630914-714e-4a24-a7bb-f9af687d3b91-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | b070486d-e161-459b-aa2b-ef442d973b92-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | bb5e4c0d-f964-439c-97b6-bdb9747de3f4-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| chrome | e1e75309-3ddb-4d09-92ec-de869c928143-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 2 |
