# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 78/79 tasks; score 11.0 (14.1 %); without the rehearsal tasks 11.0/74.
Cost 0.00 $ (mean 0.000 $/task, median 0.000 $), projection for 154 tasks: 0 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 2/78 tasks (10 events) |
| Keys injected in the session | 18/78 tasks (80 events) |
| Another window held in front | 26/78 tasks (85 events) |
| Steps NexusWindows ran with real input (its own report) | 22 steps in 20/78 tasks; 319 steps in the background |
| False successes (done, evaluator 0) | 18/78 |
| Finished « blocked » (no background route left) | 48/78 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 19 calls; window held in front 1 times in 1 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 306, background:simulated-activation 1, background:uia 12, foreground:uia 1, physical:native 22 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| libreoffice_calc | 0bf05a7d-b28b-44d2-955a-50b41e24012a-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 4 | 3 | 1 | 9 |
| libreoffice_calc | 04d9aeaf-7bed-4024-bedb-e10e6f00eb7f-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 8b1ce5f2-59d2-4dcc-b0b0-666a714b9a14-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 0 | 1 | 6 |
| libreoffice_calc | 1d17d234-e39d-4ed7-b46f-4417922a4e7c-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 5 | 0 | 24 |
| libreoffice_calc | 0cecd4f3-74de-457b-ba94-29ad6b5dafb6-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 9 |
| libreoffice_calc | 26a8440e-c166-4c50-aef4-bfb77314b46b-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 4 | 0 | 22 |
| libreoffice_calc | 0acbd372-ca7a-4507-b949-70673120190f-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 4 | 6 | 1 | 16 |
| libreoffice_calc | 01b269ae-2111-4a07-81fd-3fcd711993b0-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 4 | 3 | 1 | 45 |
| libreoffice_calc | 7e429b8d-a3f0-4ed0-9b58-08957d00b127-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 8 | 3 | 2 | 4 |
| libreoffice_calc | 1e8df695-bd1b-45b3-b557-e7d599cf7597-WOS | 1 | DONE | 0 | 0.000 | - | 0 | 8 | 4 | 2 | 7 |
| libreoffice_calc | 30e3e107-1cfb-46ee-a755-2cd080d7ba6a-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 2 | 4 | 1 | 16 |
| libreoffice_calc | 0a2e43bf-b26c-4631-a966-af9dfa12c9e5-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 4de54231-e4b5-49e3-b2ba-61a0bec721c0-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 29 |
| libreoffice_calc | 4e6fcf72-daf3-439f-a232-c434ce416af6-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 4 | 3 | 1 | 11 |
| libreoffice_calc | 1de60575-bb6e-4c3d-9e6a-2fa699f9f197-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 6 | 0 | 1 | 13 |
| libreoffice_calc | 7a4e4bc8-922c-4c84-865c-25ba34136be1-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 20 |
| libreoffice_calc | 21ab7b40-77c2-4ae6-8321-e00d3a086c73-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 24 |
| libreoffice_calc | 39aa4e37-dc91-482e-99af-132a612d40f3-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 4 | 6 | 1 | 12 |
| libreoffice_calc | 5d353deb-c4b0-4126-a99e-5490817b48cb-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 035f41ba-6653-43ab-aa63-c86d449d62e5-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 7efeb4b1-3d19-4762-b163-63328d66303b-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 9ed02102-6b28-4946-8339-c028166e9512-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 5f8601f8-6e90-4d2c-91bb-eb5836ad1d5c-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0e763496-b6bb-4508-a427-fad0b6c3e195-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 4bcb1253-a636-4df4-8cb0-a35c04dfef31-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0a0faba3-5580-44df-965d-f562a99b291c-WOS | 0 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 936321ce-5236-426a-9a20-e0e3c5dc536f-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 0 |
| libreoffice_writer | d53ff5ee-3b1a-431e-b2be-30ed2673079b-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | e246f6d8-78d7-44ac-b668-fcf47946cb50-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | f178a4a9-d090-4b56-bc4c-4b72a61a035d-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 72b810ef-4156-4d09-8f08-a0cf57e7cefe-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 4 |
| libreoffice_writer | 41c621f7-3544-49e1-af8d-dafd0f834f75-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 88fe4b2d-3040-4c70-9a70-546a47764b48-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 0 |
| libreoffice_writer | b21acd93-60fd-4127-8a43-2f5178f4a830-WOS | 0 | FAIL | 0 | 0.000 | - | 0 | 0 | 3 | 0 | 1 |
| libreoffice_writer | INF-bb8ccc78-479f-4a2f-a71e-d565e439436b-WOS | 1 | FAIL | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0810415c-bde4-4443-9047-d5f70165a697-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 2 |
| libreoffice_writer | e528b65e-1107-4b8c-8988-490e4fece599-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 3 | 1 | 4 |
| libreoffice_writer | 0b17a146-2934-46c7-8727-73ff6b6483e8-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 7 | 1 | 2 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | DONE | 0 | 0.000 | - | 0 | 4 | 2 | 1 | 2 |
| libreoffice_writer | 6a33f9b9-0a56-4844-9c3f-96ec3ffb3ba2-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 3ef2b351-8a84-4ff2-8724-d86eae9b842e-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | adf5e2c3-64c7-4644-b7b6-d2f0167927e7-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 0ed39f63-6049-43d4-ba4d-5fa2fe04a951-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 276cc624-87ea-4f08-ab93-f770e3790175-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 57242fad-77ca-454f-b71b-f187181a9f23-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 5e2d93d8-8ad0-4435-b150-1692aacaa994-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 930fdb3b-11a8-46fe-9bac-577332e2640e-WOS | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| vs_code | 982d12a5-beab-424f-8d38-d2a48429e511-2-WOS | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 1 | 0 | 4 |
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
| chrome | 06fe7178-4491-4589-810f-2e2bc9502122-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 0 | 4 | 1 | 1 |
| chrome | 121ba48f-9e17-48ce-9bc6-a4fb17a7ebba-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 35253b65-1c19-4304-8aa4-6884b8218fc0-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 44ee5668-ecd5-4366-a6ce-c1c9b8d4e938-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 480bcfea-d68f-4aaa-a0a9-2589ef319381-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 7a5a7856-f1b6-42a4-ade9-1ca81ca0f263-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 7b6c7e24-c58a-49fc-a5bb-d57b80e5b4c3-wos | - | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| chrome | 82bc8d6a-36eb-4d2d-8801-ef714fb1e55a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 5 | 0 | 6 | 1 | 10 |
| chrome | 9656a811-9b5b-4ddf-99c7-5117bcef0626-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | 99146c54-4f37-4ab8-9327-5f3291665e1e-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | a96b564e-dbe9-42c3-9ccf-b4498073438a-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | af630914-714e-4a24-a7bb-f9af687d3b91-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 0 |
| chrome | b070486d-e161-459b-aa2b-ef442d973b92-wos | 1 | DONE | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 2 |
| chrome | bb5e4c0d-f964-439c-97b6-bdb9747de3f4-wos | 0 | DONE (false success) | 0 | 0.000 | - | 0 | 0 | 0 | 0 | 3 |
| chrome | e1e75309-3ddb-4d09-92ec-de869c928143-wos | 0 | DONE | 0 | 0.000 | - | 0 | 0 | 2 | 0 | 2 |
