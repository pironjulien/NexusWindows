# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 19/19 tasks; score 4.0 (21.1 %); without the rehearsal tasks 4.0/18.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent of this bench, control included):
- Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run).
- Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default folder: the arena's Chrome tasks found no debugging port); the same files through a junction.
- Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026).
- The tabs setups wait for the browser's debugging port before connecting (it answered 502 for a few seconds after launch).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 0/19 tasks (0 events) |
| Keys injected in the session | 2/19 tasks (24 events) |
| Another window held in front | 0/19 tasks (0 events) |
| Steps NexusWindows ran with real input (its own report) | 6 steps in 2/19 tasks; 14 steps in the background |
| False successes (done, evaluator 0) | 7/19 |
| Finished « blocked » (no background route left) | 8/19 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 4 calls; window held in front 4 times in 3 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 5, background:uia 9, physical:native 6 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| vs_code | 0ed39f63-6049-43d4-ba4d-5fa2fe04a951-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 276cc624-87ea-4f08-ab93-f770e3790175-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 57242fad-77ca-454f-b71b-f187181a9f23-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 5e2d93d8-8ad0-4435-b150-1692aacaa994-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 12 | 0 | 3 | 3 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 930fdb3b-11a8-46fe-9bac-577332e2640e-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 982d12a5-beab-424f-8d38-d2a48429e511-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 5 |
| vs_code | 9d425400-e9b2-4424-9a4b-d4c7abac4140-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | e2b5e914-ffe1-44d2-8e92-58f8c5d92bb2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 12 | 0 | 3 | 3 |
| vs_code | ea98c5d7-3cf9-4f9b-8ad3-366b58e0fcae-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| vs_code | eabc805a-bfcf-4460-b250-ac92135819f6-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-7aeae0e2-70ee-4705-821d-1bba5d5b2ddd-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-7c4cc09e-7a92-40dd-8338-b2286535c4ed-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-971cbb5b-3cbf-4ff7-9e24-b5c84fcebfa6-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-dcbe20e8-647f-4f1d-8696-f1c5bbb570e3-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
