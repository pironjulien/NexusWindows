# Rehearsal failures, by cause

Every failed or partial task of rehearsals r1 to r4 (12 tasks each, `rehearsal.json`), read from its transcript.
Causes: **(a)** NexusWindows (the tool does not see, does not act, or reports an effect wrongly), **(b)** agent or
prompt, **(c)** model (wrong reasoning), **(d)** harness, VM or WAA evaluator. A task can have two.

| Run | Task | Score | Cause | What happened |
|---|---|---|---|---|
| r1 | chrome (profile name) | 0, said done | b | Name typed in the field through the real keyboard, never committed nor read back; finished on a reload it did not read. Fixed by the r2 prompt (commit, then read back); passed r2–r4. |
| r1 | clock (add Munich) | 0 | d, a | The Clock app showed « Clock needs an update » and closed itself (Store app of the ISO). Then A6: the search suggestion « Munich, Germany » clicked through UI Automation was reported ✓ « Invoked » but the city was not added. |
| r1 | libreoffice_calc | 0 | d | LibreOffice installed a newer release over itself at first start (« LibreOffice Update », locked files): no document. Fixed in deploy_vm.py (online update off). |
| r1 | libreoffice_writer | 0, said infeasible | d, c | Same update; the model then concluded no document existed and called it infeasible. |
| r1, r2, r3, r4 | msedge (warn on unsafe sites) | 0, said done | c, d | The model judged SmartScreen already on and changed nothing; the evaluator reads Edge's `super_duper_secure_mode` preference (« Enhance your security on the web »), absent unless set: KeyError, score 0. Ambiguous task. Also A4 in r1 and r4: 3–5 steps lost to « Interface structure changed ». |
| r1 | vlc (frame as wallpaper) | 0.91 | d, b | Snapshot taken and set as wallpaper; the image metric (similarity to the gold frame) scores the frame timing. |
| r2 | libreoffice_calc (TEXT formula) | 0 | a, b | A1: typeText refused (« Text input needs a named field »), even with foreground=true; A2: paste then Enter refused in one act. A5: « Keep current format » refused as an « Irreversible action »; steps ran out. Passed r3–r4 with the key-by-key prompt. |
| r2, r3, r4 | libreoffice_writer (page numbers bottom left) | 0 | a, c | A1, A3: Writer exposes only its title bar; menus by image points, one gesture per step (A2); its dialogs (Page Style, Fields) reached late; 15 steps ran out every time. The model also explored the Page Style dialog instead of Insert > Page Number. |
| r3, r4 | windows_calc (days between two dates) | 0 | a, c | A2: the calendar's month buttons were clicked one per act because act stops at the first « ~ » step; month by month navigation used all 15 steps (230 days was read in r3, the file never saved). |
| r4 | clock (add Munich) | 0 | a | A6 again: suggestion clicked ✓, the « Add » never took; then real keyboard and clicks, steps ran out. |
| r4 | vlc | 0.06 | a, b | A7: VLC's Qt controls « have no stable runtime identity » (refused), its menu is not a Win32 menu; the privacy dialog took 4 steps; snapshot not taken in time. |
| r5 | chrome (profile name) | 0, said done | d, b (was a) | A9, reclassified on 16/12: the evaluator kills Chrome (taskkill /F) right after the agent finished, before Chrome wrote its profile name to disk; the field and Chrome's own state held « Thomas ». Not a NexusWindows cause; the prompt now asks to check a changed setting again before finishing. First reading: « Thomas » typed in the background (`typeText`, posted messages) and read back ✓ in the field, Enter sent, the field still read « Thomas » after a reload click; Chrome's own profile name did not change. Passed r2–r4 where the text went in through another route. |
| r5 | libreoffice_writer, windows_calc, msedge, vlc | 0, 0, 0, 0.91 | as above | Same scenarios as r2–r4. |

Counts over the 22 failed or partial results (60 task runs, r1–r5): (a) 12, (b) 6, (c) 13, (d) 10 (most have two
causes). Without the Edge task (evaluator reading a preference the task does not name), (a) is in 12 of 17.

## Proposed NexusWindows changes (general, none for a task)

- **A1 — text without a UI Automation field.** Scenario: LibreOffice Calc/Writer, VLC (VCL, Qt): `typeText` answers
  « Text input needs a named field (or a field retained by click) », with or without foreground=true, while `key`
  steps of single characters are delivered in the background (posted messages, proved in Calc: « hi », « =1+4 »).
  Change: when the window has no UIA text field, `typeText` sends its characters the way `key` does (WM_CHAR posted to
  the window that holds the keyboard focus), and reports « ~ sent » as for keys.
- **A2 — act stops at the first unverified step.** Scenario: a click on an image point (never verifiable) or a
  calendar button reported « ~ » ends the act; the next steps (keys, other clicks) are not sent, so a canvas app costs
  one agent step per gesture. Change: continue after a « ~ » step unless the next step depends on its result (a step
  with `expect`, or an optional `stopOnUnverified`); keep stopping on ✗.
- **A3 — untitled message boxes are invisible.** Scenario: LibreOffice's formula error box (owned window without a
  title, class SALSUBFRAME) is absent from `windows`, `look`/`act` by its handle answer « No window matches », keys to
  the main window are refused (« keyboard focus cannot be verified »). Only a foreground key reached it. Change: list
  visible owned top-level windows without a title as `dialogOf` their owner, named by their first static text.
- **A4 — « Interface structure changed » returns no state.** Scenario: Edge's address bar after a fresh look: the next
  act is refused 3–5 times in a row, with or without observation, by index or selector. Change: re-resolve the
  target by its selector (automationId, role, name) in a fresh tree and go on, or return the fresh observation with
  the refusal.
- **A5 — guard false positive.** Scenario: LibreOffice's « Confirm File Format » (« Use Excel 2007-365! » / « Keep
  current format ») is refused as an « Irreversible action ». Choosing a file format to save in is not destructive.
  Change: exclude save-format confirmations from the irreversible class (overwriting and deleting stay guarded).
- **A6 — ✓ for an unread effect.** Scenario: Clock's search suggestion clicked by UIA reported ✓ « Invoked: the
  control reported the click (its result is not read) »; nothing was added. Change: a click whose effect is not read
  back is « ~ », never ✓ (the product's promise: every effect read back); for AutoSuggestBox suggestions, select
  through SelectionItem and check that the box's value or list changed.
- **A7 — Qt controls without runtime identity.** Scenario: VLC's buttons listed by look but refused by index (« no
  stable runtime identity ») or by setValue (« no stable semantic selector: use its current image point »). Change:
  fall back to the element's bounding-rectangle centre as a posted click in the same call, saying so.
- **A9 — text read back in the DOM, not committed by the page.** Scenario: Chrome's profile name field
  (chrome://settings/manageProfile): background `typeText` reported ✓ (field value read back), but the page's own
  setting kept the old name. Change: in Chromium web content, after background text, fire the field's commit (focus
  out or the input/change events through the same route) and read back a state outside the field when an `expect`
  names one; until then, report text in a web field as « ~ » when only the field's own value was read.
- **A8 — look fails entirely on a COM error.** Scenario: with the screen-reader flag on (SPI_SETSCREENREADER),
  LibreOffice publishes its accessibility tree and every `look`, even show="image", fails after 4 s with
  « COMException: Unexpected HRESULT ». Change: on a tree error, still return the image and say the tree failed.

## Status in NexusWindows 3.20.12

| | Done | How |
|---|---|---|
| A1 | yes | `typeText` without target posts its characters (`WM_CHAR`) to the window holding the keyboard focus; `setValue` still needs a field. |
| A2 | yes | Keys and text without target go on after an image-point click or a text sent to the focus. |
| A3 | yes | Visible owned dialogs without title are listed as `(untitled dialog) <first text>` with `dialogOf`. |
| A4 | yes | A batch whose steps all name one control (plus waits) is bound like a single step; a refusal for a stale look answers with the fresh observation. |
| A5 | yes | A dialog's window or title bar is no guard trigger; its buttons still are. |
| A6 | yes | Invoked / handled clicks are `~` with their own message; ✓ needs a state read back. |
| A7 | partly | A plain click by index on a control without runtime identity goes to its center; Qt controls whose identity changes between look and act (VLC) are still refused. |
| A8 | no | Seen only with the screen-reader flag set by hand; the arena never sets it. |
| A9 | n/a | Not a NexusWindows cause (see above). |
| new | yes | A key without modifier is posted to a window in front when nobody touched the mouse or keyboard for 2 s (File Explorer's Enter in its address bar and rename box). |

## Strict background mode (rehearsals r6 to r8)

The agent may no longer use `foreground`, `interaction`, `fallback` or the window tool's `front` (removed by the
harness, every act step sent with `fallback:false`). What still blocks, by cause (general, none per task):

- **Chromium and Electron, first input of a process** (VS Code, Edge's menus and settings pages): NexusWindows hands
  over before a process's first simulated activation, because Edge then uses its launch right to come in front once
  (Julien's rule of 14/12/2026). Editing keys in VS Code's editor are not applied while its window is inactive. In
  strict mode these steps are refused: VS Code 0/3, Edge 0/3 in r6–r8.
- **Drag** (Paint's shapes): refused until 3.24.0. Paint's canvas follows posted moves (lab VM, 26/12/2026): drawn in the
  background and read back since. A drag in a Windows drag loop (files, list items) still needs the real mouse; refused.
- **Alt and system keys** (LibreOffice's menus by keyboard): no safe background technique; menus by image clicks work.
- **Qt controls whose identity changes** (VLC): refused by index; image points work, one gesture at a time.
- **The arena itself**: the notepad evaluator's `/setup/open_file` never answered in r5 and r8 (the server's
  `os.startfile` hangs); `patch_run.py` gives the setup controller's requests a 180 s timeout, `supervise.py` restarts a
  stalled client after 1200 s.