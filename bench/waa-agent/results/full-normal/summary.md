# nexus-claude on WindowsAgentArena: claude-opus-5-5, normal (background first) mode

Evaluated 145/154 tasks; score 72.8 (50.2 %); without the rehearsal tasks 66.0/133.
Cost 48.23 $ (mean 0.333 $/task, median 0.323 $), projection for 154 tasks: 51 $.
Client stalls restarted by supervise.py: 0 (tasks retried from setup: 0, scored 0 after a second stall: 0).

| 3 axes (bench observer: low-level hooks, foreground sampled every 2 ms) | |
|---|---|
| Real mouse (injected events or cursor moved) | 12/145 tasks (105 events) |
| Keys injected in the session | 53/145 tasks (568 events) |
| Another window held in front | 56/145 tasks (227 events) |
| Steps NexusWindows ran with real input (its own report) | 166 steps in 60/145 tasks; 869 steps in the background |
| False successes (done, evaluator 0) | 12/145 |
| Finished « blocked » (no background route left) | 3/145 |
| During launch (counted apart: the opened app takes the foreground as it starts) | 77 calls; window held in front 12 times in 10 tasks; mouse 0, keys 0 events |
| Routes reported | background:messages 566, background:shell 4, background:simulated-activation 18, background:uia 281, foreground:uia 1, physical:native 166 |

| Domain | Task | Score | Finish | Calls | Cost $ | Agent s | Mouse ev. | Keys ev. | Fg held | Real-input steps | Background steps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| file_explorer | 22e529ff-4199-4ffb-95b7-8e5be9b7a860-WOS | 1 | DONE | 15 | 0.386 | 40 | 0 | 4 | 5 | 1 | 10 |
| file_explorer | e27984c7-968c-48d7-b2c3-6e45cdcc5249-WOS | 1 | DONE | 8 | 0.185 | 22 | 0 | 0 | 0 | 0 | 5 |
| file_explorer | b12921b2-8772-4667-a960-067309906dd4-WOS | 1 | - | 15 | 0.288 | 36 | 0 | 0 | 0 | 0 | 10 |
| file_explorer | 5316686e-5688-4115-be24-052037df599f-WOS | 1 | DONE | 14 | 0.212 | 62 | 0 | 0 | 0 | 0 | 7 |
| file_explorer | 5548314e-d807-4e9e-97e9-b3a4f9fd634f-WOS | 0 | DONE (false success) | 12 | 0.467 | 46 | 0 | 0 | 0 | 0 | 7 |
| file_explorer | 34a4fee9-e52e-4a4a-96d2-68d35091504a-WOS | 0 | DONE (false success) | 6 | 0.121 | 15 | 0 | 0 | 0 | 0 | 2 |
| file_explorer | 7AB09EF1-331B-4A21-90C9-996ADE3B6E1A-WOS | 1 | DONE | 11 | 0.363 | 41 | 0 | 0 | 0 | 0 | 12 |
| file_explorer | 3bad5766-5186-42be-abe1-12eacc798d3a-WOS | 0 | - | 15 | 0.409 | 77 | 0 | 0 | 0 | 0 | 12 |
| file_explorer | 7c70e16b-e14f-4baa-b046-3e022b2d0305-WOS | 1 | DONE | 3 | 0.106 | 8 | 0 | 0 | 0 | 0 | 1 |
| file_explorer | 0c9dda13-428c-492b-900b-f48562111f93-WOS | 0 | - | 15 | 0.323 | 46 | 0 | 0 | 0 | 0 | 10 |
| file_explorer | 1876fe7f-6fdc-5dd6-c9e0-237d4c8411f0-WOS | 1 | DONE | 15 | 0.557 | 65 | 0 | 0 | 0 | 0 | 7 |
| file_explorer | 016c9a9d-f2b9-4428-8fdb-f74f4439ece6-WOS | 1 | DONE | 12 | 0.296 | 32 | 0 | 0 | 0 | 0 | 7 |
| file_explorer | 2d292a2d-686b-4e72-80f7-af6c232b1258-WOS | 1 | DONE | 15 | 0.437 | 50 | 0 | 0 | 0 | 0 | 7 |
| file_explorer | ac46b5cb-616a-46e0-b287-9628fd0dab06-WOS | 1 | DONE | 12 | 0.665 | 62 | 0 | 0 | 0 | 0 | 6 |
| file_explorer | f934d80d-84d2-4b46-953c-89f77b5a709a-WOS | 1 | DONE | 8 | 0.177 | 42 | 0 | 0 | 0 | 0 | 4 |
| file_explorer | b0c9dac6-52ba-4937-aabb-b0abdc2a8138-WOS | 1 | DONE | 6 | 0.192 | 25 | 0 | 0 | 0 | 0 | 0 |
| file_explorer | 2b0c0844-bd4f-42ba-a25e-afb4267d51e2-WOS | 0 | DONE (false success) | 2 | 0.114 | 5 | 0 | 0 | 0 | 0 | 0 |
| file_explorer | b8ab0ae1-d2b4-4e6f-b609-df7d76b456d7-WOS (rehearsal) | 1 | - | 15 | 0.264 | 59 | 0 | 0 | 0 | 0 | 10 |
| file_explorer | b12b2d3a-7da1-4aeb-97cc-6026d3975210-WOS | 1 | DONE | 11 | 0.591 | 82 | 0 | 0 | 0 | 0 | 8 |
| libreoffice_calc | 0bf05a7d-b28b-44d2-955a-50b41e24012a-WOS | 1 | DONE | 9 | 0.172 | 27 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 04d9aeaf-7bed-4024-bedb-e10e6f00eb7f-WOS | 0 | - | 15 | 0.337 | 73 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 8b1ce5f2-59d2-4dcc-b0b0-666a714b9a14-WOS | 0 | - | 15 | 0.360 | 58 | 0 | 0 | 0 | 0 | 17 |
| libreoffice_calc | 1d17d234-e39d-4ed7-b46f-4417922a4e7c-WOS | 0 | - | 15 | 0.280 | 41 | 0 | 0 | 0 | 0 | 3 |
| libreoffice_calc | 0cecd4f3-74de-457b-ba94-29ad6b5dafb6-WOS | 0 | - | 15 | 0.288 | 43 | 0 | 0 | 0 | 0 | 3 |
| libreoffice_calc | 26a8440e-c166-4c50-aef4-bfb77314b46b-WOS | 0 | - | 15 | 0.288 | 63 | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 0acbd372-ca7a-4507-b949-70673120190f-WOS | 1 | - | 15 | 0.353 | 60 | 0 | 0 | 0 | 0 | 18 |
| libreoffice_calc | 01b269ae-2111-4a07-81fd-3fcd711993b0-WOS | 0 | - | 15 | 0.345 | 44 | 0 | 0 | 0 | 0 | 18 |
| libreoffice_calc | 7e429b8d-a3f0-4ed0-9b58-08957d00b127-WOS | 1 | DONE | 11 | 0.210 | 31 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 1e8df695-bd1b-45b3-b557-e7d599cf7597-WOS | 1 | DONE | 9 | 0.172 | 19 | 0 | 0 | 0 | 0 | 6 |
| libreoffice_calc | 30e3e107-1cfb-46ee-a755-2cd080d7ba6a-WOS | 0 | DONE | 10 | 0.250 | 44 | 0 | 0 | 0 | 0 | 3 |
| libreoffice_calc | 0a2e43bf-b26c-4631-a966-af9dfa12c9e5-WOS | 0 | - | 15 | 0.329 | 57 | 0 | 0 | 0 | 0 | 15 |
| libreoffice_calc | 4de54231-e4b5-49e3-b2ba-61a0bec721c0-WOS | 1 | - | 15 | 0.399 | 52 | 0 | 0 | 0 | 0 | 21 |
| libreoffice_calc | 4e6fcf72-daf3-439f-a232-c434ce416af6-WOS | 0 | DONE (false success) | 12 | 0.245 | 45 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 1de60575-bb6e-4c3d-9e6a-2fa699f9f197-WOS | 0 | - | 15 | 0.349 | 50 | 0 | 0 | 0 | 0 | 8 |
| libreoffice_calc | 7a4e4bc8-922c-4c84-865c-25ba34136be1-WOS | 1 | DONE | 10 | 0.309 | 50 | 0 | 0 | 0 | 0 | 28 |
| libreoffice_calc | 21ab7b40-77c2-4ae6-8321-e00d3a086c73-WOS | 0 | - | 15 | 0.337 | 46 | 0 | 0 | 0 | 0 | 14 |
| libreoffice_calc | 39aa4e37-dc91-482e-99af-132a612d40f3-WOS | 0 | - | 15 | 0.236 | 35 | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 5d353deb-c4b0-4126-a99e-5490817b48cb-WOS | 0 | DONE | 13 | 0.340 | 62 | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 035f41ba-6653-43ab-aa63-c86d449d62e5-WOS | 0 | - | 15 | 0.318 | 59 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_calc | 7efeb4b1-3d19-4762-b163-63328d66303b-WOS | 1 | DONE | 13 | 0.272 | 52 | 0 | 0 | 0 | 0 | 10 |
| libreoffice_calc | 9ed02102-6b28-4946-8339-c028166e9512-WOS | 0 | - | 15 | 0.362 | 38 | 0 | 0 | 0 | 0 | 15 |
| libreoffice_calc | 5f8601f8-6e90-4d2c-91bb-eb5836ad1d5c-WOS | 0 | DONE | 14 | 0.284 | 57 | 0 | 0 | 0 | 0 | 4 |
| libreoffice_calc | 4f07fbe9-70de-4927-a4d5-bb28bc12c52c-WOS (rehearsal) | 1 | DONE | 10 | 0.185 | 20 | 0 | 0 | 0 | 0 | 6 |
| notepad | 366de66e-cbae-4d72-b042-26390db2b145-WOS | 1 | DONE | 8 | 0.170 | 20 | 0 | 0 | 0 | 0 | 6 |
| notepad | a7d4b6c5-569b-452e-9e1d-ffdb3d431d15-WOS (rehearsal) | 1 | DONE | 7 | 0.178 | 22 | 0 | 0 | 0 | 0 | 6 |
| chrome | 06fe7178-4491-4589-810f-2e2bc9502122-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | 7a5a7856-f1b6-42a4-ade9-1ca81ca0f263-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | b070486d-e161-459b-aa2b-ef442d973b92-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | e1e75309-3ddb-4d09-92ec-de869c928143-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | 7b6c7e24-c58a-49fc-a5bb-d57b80e5b4c3-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | 82bc8d6a-36eb-4d2d-8801-ef714fb1e55a-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | bb5e4c0d-f964-439c-97b6-bdb9747de3f4-wos | 1 | DONE | 13 | 0.321 | 46 | 0 | 0 | 0 | 0 | 6 |
| chrome | 121ba48f-9e17-48ce-9bc6-a4fb17a7ebba-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | 030eeff7-b492-4218-b312-701ec99ee0cc-wos | 1 | DONE | 15 | 0.397 | 43 | 0 | 0 | 0 | 0 | 6 |
| chrome | 44ee5668-ecd5-4366-a6ce-c1c9b8d4e938-wos | 0 | - | 15 | 0.306 | 54 | 0 | 0 | 0 | 0 | 20 |
| chrome | a96b564e-dbe9-42c3-9ccf-b4498073438a-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| chrome | af630914-714e-4a24-a7bb-f9af687d3b91-wos | 1 | DONE | 12 | 0.325 | 29 | 0 | 0 | 0 | 0 | 4 |
| chrome | 99146c54-4f37-4ab8-9327-5f3291665e1e-wos | 1 | DONE | 12 | 0.418 | 44 | 0 | 0 | 0 | 0 | 4 |
| chrome | 2ae9ba84-3a0d-4d4c-8338-3a1478dc5fe3-wos (rehearsal) | 0 | - | 15 | 0.827 | 42 | 0 | 0 | 0 | 0 | 2 |
| chrome | 9656a811-9b5b-4ddf-99c7-5117bcef0626-wos | 0 | - | 15 | 0.498 | 41 | 0 | 0 | 0 | 0 | 2 |
| chrome | 480bcfea-d68f-4aaa-a0a9-2589ef319381-wos | 0 | - | 15 | 0.499 | 43 | 0 | 0 | 0 | 0 | 3 |
| chrome | 35253b65-1c19-4304-8aa4-6884b8218fc0-wos | - | - | 0 | 0.000 | - | n/m | n/m | n/m | 0 | 0 |
| microsoft_paint | 3544ac9a-6aee-4a0b-a203-bc7b59b272b6-WOS | 1 | DONE | 4 | 0.110 | 7 | 0 | 0 | 0 | 0 | 3 |
| microsoft_paint | 15f8de6e-3d39-40e4-af17-bdbb2393c0d9-WOS (rehearsal) | 0 | - | 15 | 0.397 | 48 | 0 | 0 | 0 | 0 | 6 |
| microsoft_paint | 44dbac63-32bf-4cd2-81b4-ad6803ec812d-WOS | 0 | DONE (false success) | 5 | 0.145 | 11 | 0 | 0 | 0 | 0 | 6 |
| libreoffice_writer | 0e763496-b6bb-4508-a427-fad0b6c3e195-WOS | 1 | DONE | 12 | 0.225 | 39 | 0 | 0 | 0 | 0 | 9 |
| libreoffice_writer | 4bcb1253-a636-4df4-8cb0-a35c04dfef31-WOS | 1 | DONE | 8 | 0.191 | 18 | 0 | 0 | 0 | 0 | 4 |
| libreoffice_writer | 0a0faba3-5580-44df-965d-f562a99b291c-WOS | 0 | - | 15 | 0.312 | 40 | 0 | 0 | 0 | 0 | 15 |
| libreoffice_writer | 936321ce-5236-426a-9a20-e0e3c5dc536f-WOS | 0 | - | 15 | 0.370 | 47 | 0 | 4 | 2 | 1 | 11 |
| libreoffice_writer | d53ff5ee-3b1a-431e-b2be-30ed2673079b-WOS | 0 | - | 15 | 0.362 | 42 | 0 | 8 | 6 | 2 | 10 |
| libreoffice_writer | e246f6d8-78d7-44ac-b668-fcf47946cb50-WOS | 0 | - | 15 | 0.303 | 38 | 0 | 12 | 4 | 3 | 11 |
| libreoffice_writer | f178a4a9-d090-4b56-bc4c-4b72a61a035d-WOS | 1 | - | 15 | 0.361 | 63 | 0 | 20 | 5 | 5 | 13 |
| libreoffice_writer | 72b810ef-4156-4d09-8f08-a0cf57e7cefe-WOS | 1 | DONE | 15 | 0.362 | 43 | 0 | 16 | 4 | 3 | 8 |
| libreoffice_writer | 41c621f7-3544-49e1-af8d-dafd0f834f75-WOS | 0 | - | 15 | 0.350 | 40 | 0 | 12 | 6 | 3 | 11 |
| libreoffice_writer | 88fe4b2d-3040-4c70-9a70-546a47764b48-WOS | 0 | - | 15 | 0.364 | 42 | 0 | 30 | 8 | 7 | 10 |
| libreoffice_writer | b21acd93-60fd-4127-8a43-2f5178f4a830-WOS | 0 | - | 15 | 0.424 | 53 | 0 | 32 | 0 | 8 | 10 |
| libreoffice_writer | INF-bb8ccc78-479f-4a2f-a71e-d565e439436b-WOS | 1 | FAIL | 1 | 0.049 | 0 | 0 | 0 | 0 | 0 | 0 |
| libreoffice_writer | 0810415c-bde4-4443-9047-d5f70165a697-WOS | 0 | - | 15 | 0.455 | 47 | 0 | 104 | 0 | 22 | 6 |
| libreoffice_writer | e528b65e-1107-4b8c-8988-490e4fece599-WOS | 0 | - | 15 | 0.343 | 43 | 0 | 12 | 2 | 3 | 5 |
| libreoffice_writer | 0b17a146-2934-46c7-8727-73ff6b6483e8-WOS | 1 | DONE | 15 | 0.321 | 35 | 0 | 8 | 6 | 2 | 7 |
| libreoffice_writer | 0e47de2a-32e0-456c-a366-8c607ef7a9d2-WOS (rehearsal) | 0 | - | 15 | 0.313 | 36 | 0 | 4 | 0 | 1 | 6 |
| libreoffice_writer | 6a33f9b9-0a56-4844-9c3f-96ec3ffb3ba2-WOS | 0 | - | 15 | 0.352 | 43 | 0 | 16 | 5 | 4 | 10 |
| libreoffice_writer | 3ef2b351-8a84-4ff2-8724-d86eae9b842e-WOS | 1 | DONE | 9 | 0.179 | 17 | 0 | 8 | 4 | 2 | 2 |
| libreoffice_writer | adf5e2c3-64c7-4644-b7b6-d2f0167927e7-WOS | 0 | - | 15 | 0.369 | 49 | 0 | 22 | 2 | 5 | 9 |
| settings | 9504989a-0d6e-4017-aefb-d359f6c752aa-wos | 1 | DONE | 3 | 0.128 | 12 | 0 | 0 | 0 | 0 | 0 |
| settings | 46adf721-2949-4426-b069-010b7c128d8f-wos | 1 | DONE | 5 | 0.157 | 14 | 0 | 0 | 0 | 0 | 5 |
| settings | a659b26e-4e31-40c1-adaf-34742b6c44ac-wos | 1 | DONE | 5 | 0.128 | 12 | 0 | 0 | 0 | 0 | 1 |
| settings | e8f68f22-1f6a-4cba-a97a-ac611bb4c67b-wos (rehearsal) | 1 | DONE | 3 | 0.103 | 11 | 0 | 0 | 0 | 0 | 1 |
| settings | 37e10fc4-b4c5-4b02-a65c-bfae8bc51d3f-wos | 1 | DONE | 3 | 0.110 | 8 | 0 | 0 | 0 | 0 | 1 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-2-WOS | 1 | DONE | 10 | 0.394 | 28 | 0 | 8 | 2 | 2 | 4 |
| vs_code | e2b5e914-ffe1-44d2-8e92-58f8c5d92bb2-WOS | 1 | DONE | 4 | 0.142 | 13 | 0 | 8 | 2 | 2 | 2 |
| vs_code | ec71221e-ac43-46f9-89b8-ee7d80f7e1c5-WOS (rehearsal) | 1 | DONE | 4 | 0.153 | 14 | 0 | 38 | 10 | 10 | 3 |
| vs_code | 9d425400-e9b2-4424-9a4b-d4c7abac4140-WOS | 0 | - | 15 | 0.601 | 41 | 5 | 0 | 1 | 1 | 5 |
| vs_code | eabc805a-bfcf-4460-b250-ac92135819f6-WOS | 1 | DONE | 4 | 0.143 | 11 | 0 | 0 | 0 | 0 | 2 |
| vs_code | INF-7aeae0e2-70ee-4705-821d-1bba5d5b2ddd-WOS | 0 | DONE (false success) | 9 | 0.261 | 39 | 0 | 8 | 2 | 2 | 2 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-2-WOS | 1 | DONE | 5 | 0.188 | 15 | 0 | 0 | 0 | 0 | 1 |
| vs_code | 70745df8-f2f5-42bd-8074-fbc10334fcc5-WOS | 0 | - | 15 | 0.679 | 45 | 10 | 4 | 5 | 3 | 4 |
| vs_code | INF-dcbe20e8-647f-4f1d-8696-f1c5bbb570e3-WOS | 1 | FAIL | 1 | 0.052 | 0 | 0 | 0 | 0 | 0 | 0 |
| vs_code | 276cc624-87ea-4f08-ab93-f770e3790175-WOS | 1 | DONE | 11 | 0.371 | 51 | 0 | 16 | 5 | 5 | 4 |
| vs_code | 4e60007a-f5be-4bfc-9723-c39affa0a6d3-WOS | 0 | - | 15 | 0.553 | 39 | 5 | 0 | 2 | 1 | 5 |
| vs_code | 930fdb3b-11a8-46fe-9bac-577332e2640e-WOS | 1 | DONE | 9 | 0.346 | 32 | 0 | 8 | 2 | 2 | 3 |
| vs_code | 57242fad-77ca-454f-b71b-f187181a9f23-WOS | 1 | DONE | 8 | 0.306 | 20 | 5 | 0 | 3 | 1 | 4 |
| vs_code | INF-971cbb5b-3cbf-4ff7-9e24-b5c84fcebfa6-WOS | 1 | FAIL | 1 | 0.050 | 0 | 0 | 0 | 0 | 0 | 0 |
| vs_code | 5e2d93d8-8ad0-4435-b150-1692aacaa994-WOS | 1 | - | 15 | 0.682 | 51 | 25 | 2 | 11 | 6 | 5 |
| vs_code | 982d12a5-beab-424f-8d38-d2a48429e511-2-WOS | 0 | - | 15 | 0.440 | 37 | 0 | 0 | 0 | 0 | 7 |
| vs_code | ea98c5d7-3cf9-4f9b-8ad3-366b58e0fcae-WOS | 0 | - | 15 | 0.545 | 40 | 5 | 8 | 2 | 3 | 2 |
| vs_code | 0ed39f63-6049-43d4-ba4d-5fa2fe04a951-WOS | 1 | DONE | 6 | 0.239 | 19 | 5 | 0 | 1 | 1 | 5 |
| vs_code | c6bf789c-ba3a-4209-971d-b63abf0ab733-WOS | 0 | - | 15 | 0.658 | 41 | 10 | 4 | 6 | 3 | 3 |
| vs_code | 982d12a5-beab-424f-8d38-d2a48429e511-WOS | 0 | - | 15 | 0.462 | 48 | 10 | 0 | 4 | 2 | 1 |
| vs_code | 276cc624-87ea-4f08-ab93-f770e3790175-2-WOS | 1 | DONE | 5 | 0.195 | 15 | 0 | 8 | 2 | 2 | 0 |
| vs_code | 9439a27b-18ae-42d8-9778-5f68f891805e-WOS | 1 | DONE | 10 | 0.295 | 36 | 0 | 10 | 3 | 3 | 4 |
| vs_code | INF-847a96b6-df94-4927-97e6-8cc9ea66ced7-WOS | 0 | DONE (false success) | 9 | 0.377 | 42 | 5 | 0 | 1 | 1 | 0 |
| vs_code | INF-7c4cc09e-7a92-40dd-8338-b2286535c4ed-WOS | 0 | DONE (false success) | 15 | 0.696 | 60 | 0 | 10 | 3 | 4 | 4 |
| msedge | 5b46f4a4-1a78-4860-ad92-76e051fa7efc-wos | 0 | DONE (false success) | 9 | 0.487 | 35 | 0 | 2 | 0 | 1 | 3 |
| msedge | 1a1ec621-b675-4099-96a9-f702dc27afb4-wos | 1 | DONE | 12 | 0.521 | 41 | 0 | 0 | 0 | 0 | 6 |
| msedge | 1376d5e7-deb7-471a-9ecc-c5d4e155b0c8-wos | 0 | - | 15 | 0.818 | 44 | 0 | 0 | 4 | 0 | 4 |
| msedge | b27399ae-e91a-4055-9406-472372e0f5c7-wos | 1 | - | 15 | 0.664 | 39 | 0 | 2 | 2 | 1 | 7 |
| msedge | 004587f8-6028-4656-94c1-681481abbc9c-wos | 1 | DONE | 10 | 0.214 | 20 | 0 | 2 | 4 | 1 | 4 |
| msedge | bd3e9ea0-a58a-45b3-97be-b418a7e2c0fd-WOS | 1 | - | 15 | 0.378 | 39 | 0 | 4 | 0 | 2 | 9 |
| msedge | 2acd62b4-a2ab-44a7-a7e3-f5227bbd8324-wos | 1 | DONE | 11 | 0.584 | 40 | 0 | 2 | 0 | 1 | 3 |
| msedge | 58f493b5-5a96-4450-99ca-7cebe144c7e5-wos | 0 | - | 15 | 0.710 | 49 | 0 | 0 | 4 | 0 | 2 |
| msedge | 1c9d2c6c-ae4b-4359-9a93-9d3c42f48417-wos | 0 | DONE (false success) | 7 | 0.206 | 11 | 0 | 2 | 0 | 1 | 2 |
| msedge | 049d3788-c979-4ea6-934d-3a35c4630faf-WOS | 0 | DONE (false success) | 10 | 0.434 | 23 | 0 | 0 | 6 | 0 | 2 |
| msedge | 4d34ff3b-5cc8-44b2-a272-fb07927e996e-WOS | 0 | - | 15 | 0.859 | 53 | 0 | 2 | 4 | 1 | 4 |
| msedge | ccb22f83-0831-4655-b557-225144b70c71-wos | 1 | DONE | 15 | 0.453 | 54 | 5 | 2 | 0 | 2 | 9 |
| msedge | 98cfcec4-c74e-4faa-b70d-664fb0a1d457-wos (rehearsal) | 0 | DONE (false success) | 12 | 0.486 | 49 | 0 | 0 | 2 | 0 | 4 |
| vlc | fba2c100-79e8-42df-ae74-b592418d54f4-WOS | 0 | - | 15 | 0.290 | 36 | 0 | 4 | 2 | 1 | 4 |
| vlc | INF-0d95d28a-9587-433b-a805-1fbe5467d598-WOS | 1 | FAIL | 12 | 0.264 | 29 | 0 | 0 | 2 | 0 | 1 |
| vlc | INF-5ac2891a-eacd-4954-b339-98abba077adb-WOS | 0 | - | 15 | 0.287 | 29 | 0 | 8 | 5 | 2 | 2 |
| vlc | INF-d70666e4-7348-42c7-a06a-664094c5df3c-WOS | 1 | FAIL | 1 | 0.051 | 0 | 0 | 0 | 0 | 0 | 0 |
| vlc | INF-cb130f0d-d36f-4302-9838-b3baf46139b6-WOS | 1 | FAIL | 1 | 0.049 | 0 | 0 | 0 | 0 | 0 | 0 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-2-WOS | 0 | - | 15 | 0.272 | 33 | 0 | 8 | 6 | 2 | 2 |
| vlc | d06f0d4d-2cd5-4ede-8de9-598629438c6e-WOS | 0 | - | 15 | 0.284 | 32 | 0 | 4 | 3 | 1 | 7 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-2-WOS | 0 | - | 15 | 0.319 | 43 | 0 | 8 | 5 | 2 | 6 |
| vlc | INF-7882ed6e-bece-4bf0-bada-c32dc1ddae72-WOS | 1 | FAIL | 1 | 0.048 | 0 | 0 | 0 | 0 | 0 | 0 |
| vlc | 8f080098-ddb1-424c-b438-4e96e5e4786e-WOS | 0 | - | 15 | 0.306 | 39 | 0 | 4 | 4 | 1 | 6 |
| vlc | f3977615-2b45-4ac5-8bba-80c17dbe2a37-WOS | 0 | - | 15 | 0.325 | 31 | 0 | 8 | 6 | 2 | 4 |
| vlc | fcd3d211-80f9-53eg-bf85-c603529e65g5-1-WOS | 0 | - | 15 | 0.342 | 35 | 0 | 8 | 5 | 2 | 5 |
| vlc | a5bbbcd5-b398-4c91-83d4-55e1e31bbb81-WOS | 1 | - | 15 | 0.289 | 33 | 0 | 4 | 3 | 1 | 4 |
| vlc | INF-a1c3ab35-02de-4999-a7ed-2fd12c972c6e-WOS | 1 | FAIL | 10 | 0.391 | 44 | 0 | 0 | 0 | 0 | 1 |
| vlc | 9195653c-f4aa-453d-aa95-787f6ccfaae9-WOS | 0 | - | 15 | 0.329 | 43 | 0 | 4 | 5 | 1 | 5 |
| vlc | 386dbd0e-0241-4a0a-b6a2-6704fba26b1c-WOS | 0 | - | 15 | 0.324 | 36 | 0 | 18 | 9 | 4 | 8 |
| vlc | efcf0d81-0835-4880-b2fd-d866e8bc2294-WOS (rehearsal) | 0.827323 | - | 15 | 0.488 | 56 | 0 | 4 | 1 | 1 | 9 |
| vlc | aa4b5023-aef6-4ed9-bdc9-705f59ab9ad6-WOS | 0 | - | 15 | 0.428 | 61 | 0 | 0 | 2 | 0 | 4 |
| vlc | 215dfd39-f493-4bc3-a027-8a97d72c61bf-WOS | 0 | - | 15 | 0.453 | 46 | 0 | 12 | 9 | 3 | 4 |
| vlc | INF-d1ba14d0-fef8-4026-8418-5b581dc68ca0-WOS | 1 | FAIL | 2 | 0.076 | 7 | 0 | 0 | 0 | 0 | 0 |
| vlc | 8ba5ae7a-5ae5-4eab-9fcc-5dd4fe3abf89-WOS | 0 | - | 15 | 0.282 | 42 | 0 | 8 | 4 | 2 | 3 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-2 (rehearsal) | 0 | - | 15 | 0.358 | 45 | 0 | 0 | 0 | 0 | 14 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS-3 | 1 | DONE | 15 | 0.510 | 50 | 0 | 0 | 0 | 0 | 5 |
| windows_calc | 28b91a24-5d97-4c2a-891c-dccbd3820c62-WOS | 0 | - | 15 | 0.375 | 39 | 0 | 0 | 0 | 0 | 17 |
| clock | 02F10F89-7171-4D37-8550-A00BA8930CDF-WOS | 1 | DONE | 14 | 0.179 | 37 | 0 | 0 | 0 | 0 | 6 |
| clock | 02F10F89-7171-4D37-8550-A00BA8930CDF-2-WOS | 0 | - | 15 | 0.402 | 35 | 15 | 0 | 4 | 3 | 0 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS-2 | 1 | DONE | 10 | 0.263 | 25 | 0 | 2 | 0 | 1 | 7 |
| clock | 91A30BE9-0E11-4374-8D43-41D4D097080A-WOS (rehearsal) | 1 | DONE | 8 | 0.205 | 19 | 0 | 2 | 0 | 1 | 6 |
