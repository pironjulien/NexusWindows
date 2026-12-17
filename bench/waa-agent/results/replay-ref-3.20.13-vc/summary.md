# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 36/37 tasks; score 6.0 (16.7 %); without the rehearsal tasks 6.0/34.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 2/36 tasks (10 events) |
| Keys injected in the session | 2/36 tasks (16 events) |
| Another window held in front | 5/36 tasks (16 events) |
| Steps NexusWindows ran with real input (its own report) | 6 steps in 4/36 tasks; 75 steps in the background |
| False successes (done, evaluator 0) | 14/36 |
| Finished « blocked » (no background route left) | 17/36 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 7 calls; window held in front 5 times in 4 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 57, background:simulated-activation 1, background:uia 17, foreground:uia 1, physical:native 6 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| libreoffice_calc | 01b269ae-2111-4a07-81fd-3fcd711993b0-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 4 | 3 | 1 | 45 |
| vs_code | 0ed39f63-6049-43d4-ba4d-5fa2fe04a951-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 276cc624-87ea-4f08-ab93-f770e3790175-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 57242fad-77ca-454f-b71b-f187181a9f23-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 5e2d93d8-8ad0-4435-b150-1692aacaa994-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 12 | 0 | 3 | 3 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 930fdb3b-11a8-46fe-9bac-577332e2640e-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 982d12a5-beab-424f-8d38-d2a48429e511-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| vs_code | 9d425400-e9b2-4424-9a4b-d4c7abac4140-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-7aeae0e2-70ee-4705-821d-1bba5d5b2ddd-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-7c4cc09e-7a92-40dd-8338-b2286535c4ed-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-971cbb5b-3cbf-4ff7-9e24-b5c84fcebfa6-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | INF-dcbe20e8-647f-4f1d-8696-f1c5bbb570e3-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | e2b5e914-ffe1-44d2-8e92-58f8c5d92bb2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | ea98c5d7-3cf9-4f9b-8ad3-366b58e0fcae-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | eabc805a-bfcf-4460-b250-ac92135819f6-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 030eeff7-b492-4218-b312-701ec99ee0cc-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 06fe7178-4491-4589-810f-2e2bc9502122-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 0 | 4 | 1 | 2 |
| chrome | 121ba48f-9e17-48ce-9bc6-a4fb17a7ebba-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 35253b65-1c19-4304-8aa4-6884b8218fc0-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 44ee5668-ecd5-4366-a6ce-c1c9b8d4e938-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 480bcfea-d68f-4aaa-a0a9-2589ef319381-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 7a5a7856-f1b6-42a4-ade9-1ca81ca0f263-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 1 | 0 | 1 |
| chrome | 7b6c7e24-c58a-49fc-a5bb-d57b80e5b4c3-wos | - | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| chrome | 82bc8d6a-36eb-4d2d-8801-ef714fb1e55a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 0 | 6 | 1 | 10 |
| chrome | 9656a811-9b5b-4ddf-99c7-5117bcef0626-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 99146c54-4f37-4ab8-9327-5f3291665e1e-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | a96b564e-dbe9-42c3-9ccf-b4498073438a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | af630914-714e-4a24-a7bb-f9af687d3b91-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | b070486d-e161-459b-aa2b-ef442d973b92-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | bb5e4c0d-f964-439c-97b6-bdb9747de3f4-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| chrome | e1e75309-3ddb-4d09-92ec-de869c928143-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 2 |
