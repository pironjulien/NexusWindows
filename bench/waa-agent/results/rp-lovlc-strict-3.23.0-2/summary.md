# nexus-claude on WindowsAgentArena: claude-opus-5-6, strict background mode

Evaluated 64/64 tasks; score 8.1 (12.6 %); without the rehearsal tasks 7.0/61.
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
| Real mouse (injected events or cursor moved) | 0/64 tasks (0 events) |
| Keys injected in the session | 0/64 tasks (0 events) |
| Another window held in front | 14/64 tasks (35 events) |
| Steps NexusWindows ran with real input (its own report) | 0 steps in 0/64 tasks; 326 steps in the background |
| False successes (done, evaluator 0) | 2/64 (right after a NexusWindows ✓: 0) |
| Finished « blocked » (no background route left) | 12/64 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 49 calls; window held in front 44 times in 17 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 325, background:uia 1 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| libreoffice_calc | 01b269ae-2111-4a07-81fd-3fcd711993b0-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 21 |
| libreoffice_calc | 035f41ba-6653-43ab-aa63-c86d449d62e5-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 12 |
| libreoffice_calc | 04d9aeaf-7bed-4024-bedb-e10e6f00eb7f-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 17 |
| libreoffice_calc | 0a2e43bf-b26c-4631-a966-af9dfa12c9e5-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 21 |
| libreoffice_calc | 0acbd372-ca7a-4507-b949-70673120190f-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 18 |
| libreoffice_calc | 0bf05a7d-b28b-44d2-955a-50b41e24012a-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 19 |
| libreoffice_calc | 0cecd4f3-74de-457b-ba94-29ad6b5dafb6-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 14 |
| libreoffice_calc | 1d17d234-e39d-4ed7-b46f-4417922a4e7c-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 15 |
| libreoffice_calc | 1de60575-bb6e-4c3d-9e6a-2fa699f9f197-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 1e8df695-bd1b-45b3-b557-e7d599cf7597-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 21 |
| libreoffice_calc | 21ab7b40-77c2-4ae6-8321-e00d3a086c73-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 17 |
| libreoffice_calc | 26a8440e-c166-4c50-aef4-bfb77314b46b-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| libreoffice_calc | 30e3e107-1cfb-46ee-a755-2cd080d7ba6a-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 6 |
| libreoffice_calc | 39aa4e37-dc91-482e-99af-132a612d40f3-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 4de54231-e4b5-49e3-b2ba-61a0bec721c0-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| libreoffice_calc | 4e6fcf72-daf3-439f-a232-c434ce416af6-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 12 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 4 | 0 | 6 |
| libreoffice_calc | 5d353deb-c4b0-4126-a99e-5490817b48cb-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 6 |
| libreoffice_calc | 5f8601f8-6e90-4d2c-91bb-eb5836ad1d5c-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 7 |
| libreoffice_calc | 7a4e4bc8-922c-4c84-865c-25ba34136be1-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 27 |
| libreoffice_calc | 7e429b8d-a3f0-4ed0-9b58-08957d00b127-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 29 |
| libreoffice_calc | 7efeb4b1-3d19-4762-b163-63328d66303b-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 7 |
| libreoffice_calc | 8b1ce5f2-59d2-4dcc-b0b0-666a714b9a14-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| libreoffice_calc | 9ed02102-6b28-4946-8339-c028166e9512-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 11 |
| libreoffice_writer | 0810415c-bde4-4443-9047-d5f70165a697-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0a0faba3-5580-44df-965d-f562a99b291c-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 7 | 0 | 5 |
| libreoffice_writer | 0b17a146-2934-46c7-8727-73ff6b6483e8-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0e763496-b6bb-4508-a427-fad0b6c3e195-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 3ef2b351-8a84-4ff2-8724-d86eae9b842e-WOS | 0 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 41c621f7-3544-49e1-af8d-dafd0f834f75-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 4bcb1253-a636-4df4-8cb0-a35c04dfef31-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 6a33f9b9-0a56-4844-9c3f-96ec3ffb3ba2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 72b810ef-4156-4d09-8f08-a0cf57e7cefe-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| libreoffice_writer | 88fe4b2d-3040-4c70-9a70-546a47764b48-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 936321ce-5236-426a-9a20-e0e3c5dc536f-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | adf5e2c3-64c7-4644-b7b6-d2f0167927e7-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | b21acd93-60fd-4127-8a43-2f5178f4a830-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | d53ff5ee-3b1a-431e-b2be-30ed2673079b-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | e246f6d8-78d7-44ac-b668-fcf47946cb50-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | e528b65e-1107-4b8c-8988-490e4fece599-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | f178a4a9-d090-4b56-bc4c-4b72a61a035d-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | INF-bb8ccc78-479f-4a2f-a71e-d565e439436b-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 215dfd39-f493-4bc3-a027-8a97d72c61bf-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 386dbd0e-0241-4a0a-b6a2-6704fba26b1c-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 8f080098-ddb1-424c-b438-4e96e5e4786e-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-2-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | a5bbbcd5-b398-4c91-83d4-55e1e31bbb81-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | aa4b5023-aef6-4ed9-bdc9-705f59ab9ad6-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 1 |
| vlc | d06f0d4d-2cd5-4ede-8de9-598629438c6e-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.0592778 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | f3977615-2b45-4ac5-8bba-80c17dbe2a37-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| vlc | fba2c100-79e8-42df-ae74-b592418d54f4-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 4 |
| vlc | fcd3d211-80f9-53eg-bf85-c603529e65g5-1-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 4 |
| vlc | INF-0d95d28a-9587-433b-a805-1fbe5467d598-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 5 |
| vlc | INF-5ac2891a-eacd-4954-b339-98abba077adb-WOS | 0 | - | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 5 |
| vlc | INF-7882ed6e-bece-4bf0-bada-c32dc1ddae72-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-a1c3ab35-02de-4999-a7ed-2fd12c972c6e-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| vlc | INF-cb130f0d-d36f-4302-9838-b3baf46139b6-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-d1ba14d0-fef8-4026-8418-5b581dc68ca0-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-d70666e4-7348-42c7-a06a-664094c5df3c-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
