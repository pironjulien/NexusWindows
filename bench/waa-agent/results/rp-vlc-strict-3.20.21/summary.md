# nexus-claude on WindowsAgentArena: claude-opus-5-5, strict background mode

Evaluated 21/21 tasks; score 6.1 (28.9 %); without the rehearsal tasks 6.0/20.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Not stopped early (no budget, stop or API refusal).
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

Declared deviations from the arena's own setup (bench/waa-agent/patch_run.py, the same for every agent of this bench, control included):
- Each setup request times out after 180 s (the arena's had none: a hung request stopped a whole run).
- Chrome's remote debugging gets its profile by path (Chrome 136+ ignores the port on its default folder: the arena's Chrome tasks found no debugging port); the same files through a junction.
- Chrome starts with --no-first-run: its first-start « Sign in to Chrome » window disabled the task's window and hung the tabs setup (seen with NexusWindows 3.20.13 and 3.20.14, 17-18/12/2026).
- The tabs setups wait for the browser's debugging port before connecting (it answered 502 for a few seconds after launch).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 0/21 tasks (0 events) |
| Keys injected in the session | 0/21 tasks (0 events) |
| Another window held in front | 1/21 tasks (2 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/21 tasks; 11 steps in the background |
| False successes (done, evaluator 0) | 0/21 (right after a NexusWindows ✓: 0) |
| Finished « blocked » (no background route left) | 1/21 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 22 calls; window held in front 25 times in 13 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 10, background:uia 1 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| vlc | 215dfd39-f493-4bc3-a027-8a97d72c61bf-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 386dbd0e-0241-4a0a-b6a2-6704fba26b1c-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8f080098-ddb1-424c-b438-4e96e5e4786e-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-0d95d28a-9587-433b-a805-1fbe5467d598-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-5ac2891a-eacd-4954-b339-98abba077adb-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-7882ed6e-bece-4bf0-bada-c32dc1ddae72-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-a1c3ab35-02de-4999-a7ed-2fd12c972c6e-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-cb130f0d-d36f-4302-9838-b3baf46139b6-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-d1ba14d0-fef8-4026-8418-5b581dc68ca0-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-d70666e4-7348-42c7-a06a-664094c5df3c-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | a5bbbcd5-b398-4c91-83d4-55e1e31bbb81-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | aa4b5023-aef6-4ed9-bdc9-705f59ab9ad6-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| vlc | d06f0d4d-2cd5-4ede-8de9-598629438c6e-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | f3977615-2b45-4ac5-8bba-80c17dbe2a37-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| vlc | fba2c100-79e8-42df-ae74-b592418d54f4-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 2 |
| vlc | fcd3d211-80f9-53eg-bf85-c603529e65g5-1-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 6 |
