# Changelog

All notable changes to NexusWindows are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Releases up to 30 October 2026 were made in separate repositories for each profile (Claude 3.7.4, Codex 3.7.4,
Antigravity 3.6.0), since removed; those versions remain on PyPI (`nexus-windows-claude`, `nexus-windows-antigravity`)
and npm (`nexus-windows-codex`), and their MCP registry entries are deprecated in favour of
`io.github.pironjulien/nexus-windows`.

## [Unreleased]

## [3.26.0] - 2027-01-01

### Fixed
- Codex (since it shares one NexusWindows between its conversations and sub-agents) and Antigravity: each conversation now has its
  own window, observation, current field and routines under review. They were shared: a `look` in one conversation made the next
  `act` of another one refused, and an `act` that named no window could act on the window of another conversation. Claude Code
  starts one NexusWindows per conversation: nothing changes there.
- An agreement given in one conversation (a sending, a payment, an application allowed to come in front) is never valid in another
  one.
- Text lent to the clipboard by one conversation is no longer read, replaced, given back or pasted by another one, nor lost to its
  copy or cut: the call is refused, nothing is sent, and it can be made again a minute later at most. This covers the `clipboard`
  tool, the keyboard shortcuts, and the clicks and menu paths whose command starts with Paste, Copy or Cut, in English or French
  (and Windows' own Paste label in the display language). A paste command under another name, or reached with the arrow keys and
  Enter or a menu letter, is not recognised.

## [3.25.6] - 2027-01-01

### Changed
- Text lent to the clipboard is given back as soon as it has served: when an `act` pastes it with Ctrl+V and reads it back in the
  field, the user's own content returns at the end of that act, and the answer says so (write again before another paste). It came
  back only with `restore` or after 61.8 s, which stays as the fallback when the paste cannot be read back, or when another
  step of the same `act` may have pasted too (another paste shortcut, a click, menu or key after the Ctrl+V).

### Fixed
- `launch` finds by its name an application installed a moment ago. The list of Start menu applications, kept for ten minutes, is
  read again once before answering that a name does not exist, or opening an application whose longer name contains it.

## [3.25.5] - 2027-01-01

### Fixed
- A `wait` sent alone is no longer refused because the window changed since the last `look`: that change is what it waits for.
  After a click in the same batch, it no longer fails because the element clicked is gone or a dialog opened. It is judged on its
  `expect` (or its `seconds`), whatever became of the element it names, and never scrolls to that element. A `wait` with neither
  still needs the element it names. A batch that also holds a gesture keeps all its checks.
- A `wait` with an `expect` now runs after a click sent without one, even when it names no element: the batch stopped at the
  click. If the `expect` is not met, the batch stops there; if it already held, or for a mere delay, a key or a text without a target
  of its own is not sent after it.
- A saved routine with a `wait` is no longer refused when replayed because another element has the focus.
- A step or a call that fails on a Windows (COM) error is recorded with its code (`COM error 0x…`) in the logs and the journal,
  also for « access denied » and the other errors .NET reports under a type of their own. An application that Windows could not
  activate says it in its answer. Only a generic text was left, which did not tell the cause. An error quoted inside another
  message keeps that message.

## [3.25.4] - 2026-12-30

### Fixed
- A click on a page's button that opens a menu or a panel is `✓` once the button reads open. Its state was read too early, before
  the page published it, and the click came back `~`.
- A click on such a button already open closes its menu, as a person's click does. It failed with « Operation is not valid due to
  the current state of the object ».

## [3.25.3] - 2026-12-29

### Fixed
- Typing, a key, a click in a field or a choice in a list no longer brings a minimized Chromium or Electron application in
  front of you. The step is refused before anything is sent and says to restore the window first, which puts it back behind
  the others; the same when you minimize it while the engine waits for another AI to finish.
- When a background gesture fails after its window came in front, the answer and the journal say so (`foregroundTaken`,
  `foregroundReturned`); they said the foreground had not moved.
- A button click already done is no longer reported as « action deferred » when another AI holds the foreground token.
- `setValue` writes in the message field of applications such as Antigravity (a rich editor published as a combo box) once
  typing can go in the background; it changed nothing there. A refused first typing no longer advises it for such a field.
- LibreOffice menus: the images read to find an item are no longer written to the temporary folder, where nothing removed
  them; those left by earlier versions are cleaned at start. A menu not painted yet is no longer read as the window behind it.
- `look(window="screen")` is no longer refused because a password manager is open but minimized.
- Pages opened with `launch(devtools=true)`: Shift+Enter, Shift+letter and Shift+Space write their character, `type` works in
  email and number fields, and `select` picks the option asked for when two options share the same value.
- Pasting in File Explorer: a folder copied only in part (a locked file stops the copy) was reported as done. It is now a
  failure that asks to compare the source and the destination.
- `select`: an option out of view is found in a list that is already open (it was « absent from the list »), and a list the
  engine opened is closed again when the choice fails, for example when two options have the same name.
- A key that needs your agreement in a Chromium or Electron application is answered as such, nothing sent; it was reported
  as perhaps already sent. A key goes in the background to a Tk window in front when nobody is at the keyboard.
- Administrator windows: the first step after ten minutes without any no longer fails with « outcome unknown ».
- `launch` says whether the last window that came in front was given back, not only the first, and no longer repeats the same
  line dozens of times.
- `get.ps1 -Remove` run again after a first run with a session open finishes the removal; it failed each time, or
  answered « not installed » with an engine version left on disk. When the launcher is missing, the installed engine removes
  the declarations; when the engine is missing too, the run fails and deletes nothing, instead of answering « removed ».
- `get.ps1 -Remove` keeps your saved routines, your logs and the backups of your AI apps' files, as it said; it deleted them.
- Two sessions of the same AI writing in the journal at the same moment no longer lose a line.
- A dialog closed by its own gesture in front (Escape, Enter, OK): your window comes back in front; the application's main
  window stayed there.
- `launch`: an address that closes Steam (`steam://exit`) is refused like the same argument, and `shell:AppsFolder\...` goes
  through the checks of the application it opens. The journal says when a launch took the foreground.
- After `launch(app="steam", devtools=true)`, quitting or restarting Steam no longer refuses every other window until the end
  of the session.
- A `look` that fails (unknown routine, image impossible to save) no longer hides the changes from the next
  `look(show="changes")`, nor counts a routine as reviewed, nor replaces the image that points are read in.
- In a window with few elements (canvas, game), the same batch sent again blindly is refused the first time too.
- `act(foreground=true)`: a text without a target goes to the field already in use, no longer to a field named by a later step.
- Routines: one learned again after a failure runs at once, and two sessions of the same AI reading the routines of the same
  application at the same moment wait for each other instead of failing.
- A button named « +10 » or « +1 » is the one clicked, no longer the element that carries that number.
- Several texts in one batch: each is judged on what its field holds at that moment. A field cleared then typed into was
  answered `~` and stopped the batch, and the same text typed twice was sent only once, answered as done.
- After a Tab, a text without a target goes to the field that now holds the focus, in the same batch or the next one, and
  the answer names it; it was added to the field typed before the Tab. A Tab refused after other keys of its sequence changes
  nothing.
- A text without a target goes to the last field used in the next `act` too when that field already held what was asked (`=`).
- `typeText` with the real keyboard (`foreground:true`) adds its text at the end of the field, no longer in the middle.
- With the mouse buttons swapped in Windows (left-handed), real clicks and drags use the button asked for.
- Routines: `check`, `uncheck` and `select` aimed at by name can be saved, and a parameter may carry an accent (`{{prénom}}`).
  A text added to a field is judged on what the field holds then, at the learning and at each replay.
- An application that no longer responds does not block `window` restore, bottom, move and resize any more, nor the other AIs
  with it; the answer is `sent-unconfirmed`. `launch` gives up after about six seconds when Windows Explorer is frozen.
- A finger on a precision touchpad or a touch screen counts as you using the PC, like the mouse and the keyboard.

## [3.25.2] - 2026-12-28

### Fixed
- `drag` on Paint's canvas: a shape moved as asked could be answered `~` « The canvas changed, but not all along the drag »
  when the window had been captured once half repainted just before the gesture, on a busy PC. A single passing reading no
  longer sets the shape aside; a caret or a selection's outline, which come back, still are.
- Clipboard: a copy you make at the very moment the engine writes its text, or gives your content back, is kept. The engine
  looked for a newer copy, then waited for the clipboard (half a second at most), and emptied it with what you had copied
  meanwhile; it now looks once it holds the clipboard.
- Saved routines with `expect:{file}` or `expect:{newFileIn}` replay as learned: the state of the disk on the day they were
  learned was saved with them, so the next save was refused as already done, or a wait held too early. In a batch, each
  gesture is now judged on the disk as it begins, a file written by an earlier step proving nothing of it.
- `expect:{newFileIn}` holds for a file whose name was not in the folder, no longer for an existing file another application
  rewrites while a download fails (for a file written over, `expect:{file}`). A file moved there with old dates now counts.
- A set that only turns a space into a line break is done, and read back, when its `expect` lists several conditions (`all`) too.

## [3.25.1] - 2026-12-28

### Fixed
- `scroll` by more than 273 notches at once goes the way it was asked. A wheel message holds its amount on 16 bits: 274 notches
  down turned the wheel up, in the background, in a Tk window and with the real mouse. A long wheel is now several messages.

## [3.25.0] - 2026-12-27

### Added
- `drag` in the background on Paint's drawing canvas: strokes, shapes, selections, and the canvas's own handles, with the
  pointer, the keyboard and the foreground untouched. The canvas is read back: ✓ only when it changed all along the drag
  and stayed so, where nothing was blinking or moving by itself before it, or when what the drag held (a selection, a
  shape, one of its edges) left its place and is found again at the drag's distance. Otherwise `~`, with a sentence that
  tells a canvas where nothing changed from one that changed, but not all along the drag. The whole gesture is posted at
  once, so that a move of the real mouse over the canvas waits for its end instead of pulling the line to the pointer and
  back. A change along the drag and away from it, such as a stroke that still left its path, is `~`: the answer names both
  causes, a selection or a shape moved or resized and a line pulled astray, and Undo (Ctrl+Z) only for a wrong result. The
  pointer's place that Paint's status bar shows while the mouse is over the canvas no longer refuses a drag with
  « Interface structure changed » when it comes or goes between `look` and `act`. It holds for Paint up to its versions whose
  canvas is a WinUI surface (11.2302 draws, 11.2609 ignores posted input), where the drag is still refused before
  anything is sent, like drags in other applications.
- `setValue` on a slider (WPF, Windows Forms, Win32, and any that publishes a writable position): the number it takes, read
  back, instead of dragging its thumb. `look` shows a slider's position in the same unit, the application's own (a vertical
  or right-to-left Windows Forms slider included), and the text it publishes beside it (« 200 percent ») as its
  description. A number outside its bounds is refused with those bounds; a slider that cannot be set is refused without
  asking for the mouse. The application receives the number itself, even between two ticks its thumb would snap to. Not for
  a page driven through its DevTools port, where `setValue` still writes text.
- The numeric keypad's keys: `add`, `subtract`, `multiply`, `divide`, `decimal`, `numpad0` to `numpad9`, and their usual
  spellings (`numpadadd`, `numpad_add`, `kp_add`). The keypad's Enter is the Enter key, with the same safeguards.

### Changed
- A refused drag names what works without the mouse: `setValue` on a slider, cut or copy then paste, `scroll`, the
  application's own command.
- A slider is judged by the safeguards like a button, on its name, its description and the text it publishes inside it, and
  without a name nor such a text, on the text drawn on it: moving « Slide to pay » or « Slide to send » needs the user's
  agreement, by `setValue`, `drag`, a click, the wheel, any key that moves it (arrows, Home, End, Page Up and Down, « + »,
  « = », « - », digits) or these characters typed without a field. « Volume » stays free. A text drawn on a slider that has a
  name of its own is not read.
- A key, a typed text without a field and the wheel are judged on the control that really receives them, not on the
  window, pane, group or document the step names. In a background window that does not say where its focus is, it is the
  control that holds the native focus, with what it draws itself. When that cannot tell, or when a group reports the
  focus for a control inside it (web pages excepted), each slider or button that may receive it counts. A classic window
  that draws its own sliders may give the wheel to its focused one wherever the pointer is: that one is judged too, even
  when the step names another slider. Lists, combo boxes, fields of several lines and tables with a vertical scroll bar
  that have a window of their own keep the wheel; a field of one line, a calendar and a table without that bar pass it
  on. Space on « Pay now » in such a window went out without the user's agreement. The text drawn on an unnamed button
  is read for Enter and Space as for a click, and the answer says when no text could be read.
- When no text is read on an unnamed slider or button, or at a point where nothing is published, the window is read a second
  time 80 ms later before the gesture goes: a window caught half repainted showed no « Slide to pay », and the gesture went
  out without the user's agreement. A text found at once costs no second reading.
- Enter typed from a field, a box, a list or a custom control is judged on the button the window gives it to: the default one,
  WPF's included, and each button of the dialog when none says it is (Windows Forms does not always tell). « Delete
  permanently », or « Pay now » only painted on an unnamed button, was pressed without the user's agreement. A line break
  typed without a field in a WPF window is judged on its default button even when a button, a link or a calendar has the
  focus: WPF gives it to that one.
- Shift+Enter is judged like Enter on a focused button, and in Windows Forms, Win32 and WPF windows on the default button too;
  it stays a line break in web pages and message fields. Space with Shift or Ctrl is judged like Space, and Shift with a letter
  like the letter, in a box that asks to delete or to send as well: these keys went out without the user's agreement.
- A letter alone, as a key or in a text typed without a field, is judged like Alt with that letter: in Windows Forms,
  Win32 and WPF windows it presses the button with this access key (« &Send ») when what has the focus does not use the
  letter. A field and a list keep it, and so do the trees and tables of Windows Forms and Win32; those of WPF, and
  calendars, pass it on (a WPF list with columns counts as a table).
- Known limits of these safeguards, the same in 3.24.0: a letter typed without a field while a read-only field of a WPF window
  has the focus still presses the button with this access key without the user's agreement; a Windows Forms table with a scroll
  bar passes the wheel on while Shift, Ctrl, Alt or a mouse button is held down, and the slider it then moves is not judged.
- The first typing or key in a Chromium or Electron app (Edge, Chrome, VS Code, Slack...) goes in the background without
  asking as soon as it cannot bring the app in front: the user has pressed a key or clicked, anywhere, since the app
  started, or NexusWindows' `launch` started it while the user worked in another application. It was always refused once
  per process. Measured on Edge, Chrome and an Electron app: only an app started without any key or click since comes in
  front at its first input. There the input goes under Windows' own foreground lock when Windows grants it to
  NexusWindows, and is refused otherwise.
- That refusal, now rare, says what works in the background right away (`instead`: set the value, click the button, the
  menu item or the highlighted entry of a palette instead of Enter; nothing for a choice in a drop-down list, where no
  other route worked) and that the same step will go once the user has pressed a key or clicked (`later`); asking the user
  comes last.
- An item of a menu a page draws (VS Code's « Command Palette... ») is clicked in the background at once, as the `menu`
  step already did. An item of a browser's own menu (Edge's « Settings »), which does bring the browser in front, still
  needs the user's yes, even after other background inputs; the refusal says to open the page by its address, now or, when
  no key can go yet, once the user has pressed a key or clicked.
- Known limit, the same in 3.24.0: a key that a safeguard holds back in a Chromium or Electron app is not sent, but the answer
  still says `~`, that it may have been, before the reason.

### Fixed
- A click on a split button published as a radio button (Paint's « Brushes » and « Select ») answered ✓ while it was only
  lit: the previous tool stayed chosen and the next strokes drew nothing. Its own Invoke is now used, which chooses it.
- A click by its coordinates on Paint's ribbon was posted, which this XAML surface ignores, and answered `~`. The element
  under the point now gets its own background gesture; without one, and for a right or double click, the click is refused
  before anything is sent.
- A click on the highlighted entry of a page's list (VS Code's command palette, a site's suggestions) answered « already
  satisfied » and sent nothing, since that entry reads as selected. It is now really clicked, except in a list
  that declares it accepts several selections, where a second click would take the selection off. A list that lets several
  be chosen without declaring it still loses the selection at a second click.
- Typing in an app on a recent Electron (44) was always refused (« Chromium field process birth unavailable »): its page
  gives no process for its fields. The window's own process is used.

Found by driving forty everyday controls (Win32, WinForms, WPF) and comparing each answer with what the application itself
was told:

- Answers that were ✓ or « = » while the application had received nothing, or something else:
  - a text or a number typed or set in a WinForms field with an input mask (a phone number, a date) showed on screen while
    the application read an empty field: it is now typed in, after what a field filled in part already holds too when the mask
    shows its empty places as `_` (with another prompt character the answer stays `~`). It is ✓ only when each character is
    in its place: `6/5/2026` in a mask that wants `06/05/2026`, `12.5` or `-7` in one that takes digits only, are `~`;
  - a date set in the box of a WPF date picker was never taken by the application: it now is, and one
    the picker completes with zeros (`7/8/2026` shown 07/08/2026) is ✓. One it writes in another form (a long date) is
    taken, but stays `~`;
  - `click` on a tree item with a check box beside it changed the box instead of selecting the item. A click selects;
    `check` and `uncheck` change the box, on Win32 trees too, where they did nothing;
  - `set` with a text that differs from the field's only by its spaces or line breaks, and `type` of a line break or a space
    at the end, were « already satisfied » and nothing was sent.
- A command of a greyed submenu, which no person can open, is refused; it was run.
- Gestures that failed or stayed `~` although they can be done and read back in the background:
  - choosing in a Win32 combo box whose list is always shown (a Font dialog);
  - choosing in a combo box with pictures (`ComboBoxEx32`), whose labels were cut at four characters (« Gree »);
  - `click` on an option of a classic combo box, or on a line out of view in a Win32 or WinForms list;
  - `click` on a tab drawn as a button, and on an item of a .NET WinForms tree (the items of a .NET Framework one still cannot
    be aimed at by name);
  - `uncheck` of a box with three states, left in its mixed state;
  - `type` after the text of a rich text field (WordPad's, a WinForms `RichTextBox`): the text was there, the answer `~`;
  - a text in a field that writes everything in capitals, and a day clicked in a WPF calendar.
- A `menu` path without its ellipsis (« File > Open » for « Open... ») is found in WinForms and WPF menus, as in the others,
  and an item absent from such a menu is a plain ✗ once the menu is read back closed, no longer an unknown outcome.
- The lock files left in `~\.nexus\windows`, one for each window ever driven, are removed by the hourly maintenance pass once
  their window is closed and a day has passed.

## [3.24.0] - 2026-12-26

### Added
- An `act` step says when the user's real mouse pointer moved while nobody touched the mouse or the keyboard:
  `cursorMoved`, with a sentence saying that the application very likely moved it itself. At the slightest doubt (any input
  around the step, a pointer that cannot be read) nothing is said, and the pointer is never put back. The logs keep it and
  the guides describe it.

### Fixed
- Arrow keys sent in the background to Paint could move the user's real mouse pointer without a word in the answer: its
  canvas answers them that way. They are now refused before anything is sent, in Paint's whole main window except its
  classic text fields, and never take the automatic brief foreground: only `foreground: true` allows them. Paint's other
  keys and its dialog boxes are unchanged.
- A click on a suggestion of a Windows search box (Clock's « Add new location ») answered ✓ while the suggestion was only
  previewed and nothing was chosen. The suggestion is now really chosen, and the step is ✓ only once the suggestions have
  closed, otherwise `~`. The same goes for a `select` aimed at the list of suggestions, whose option is now guarded like a
  clicked one: a label that sends, pays or deletes needs the user's yes.

## [3.23.8] - 2026-12-25

### Changed
- A `launch` given up because the user keeps typing or moving the mouse says that nothing was launched and that the same
  launch can be sent again in a few seconds; presence that cannot be read has its own message. The tool's description and
  the guides announce it.
- `settle_ms` is described in the schema and the guides: the whole duration is always waited, and a `wait` step with its
  `expect` is the way to wait for a result.

### Fixed
- `launch(app="steam", restart=true)` whose new start is held back once Steam is closed (the user is active, the start is
  refused) says that Steam was closed and not started again, and to send the launch again without `restart`.
- An `act`, a `launch` or a window gesture that failed before its first step wrote nothing in the shared journal. It now
  writes one line: the first action asked for, refused, deferred (the user is active), stopped, or failed when something
  may have been sent (bringing the window in front or back is not counted), with its short cause and the application when
  it is known. A `focus` step is journaled under its name, no longer as `invalid`.
- Causes cut in the logs: who holds the foreground (its window class) when Windows refuses it, a user typing or whose
  presence cannot be read, the numbers of a region outside the image, and which of expand or collapse has an unknown
  outcome, with the provider's error code.

## [3.23.7] - 2026-12-24

### Fixed
- A target without a name that is no longer in the window was refused with a message about « a virtualized list », even
  where there was no list. The refusal now says that the target is absent from the current window, that nothing was sent
  for this step, and what to aim at.
- Refusals recorded without their cause keep it in the logs: a launch refused for its arguments (a browser profile, a
  control switch, an unknown application...), a click whose point is covered by another window, and an interaction
  whose steps lack a postcondition. The arguments themselves are still never recorded.
- The watch that gives the foreground back after a background gesture recorded « kept-by-user », as a foreground taking,
  as soon as the user touched the mouse or the keyboard. It is now recorded only when a window of the gesture was in
  front at that moment.

## [3.23.6] - 2026-12-23

### Security
- A click or a drag at a point of a window that draws its own interface, a canvas, a PDF or an unpublished page (Firefox
  included) is judged on the text drawn there: « Send », « Pay » or « Uninstall » clicked by its coordinates now needs the
  user's yes, as when it is aimed at by name, and so does a drawn « Yes » under a question that sends, pays or deletes for
  good. A drawn sentence (nine words or more, « How to... ») that only contains such a word is no button and opens
  freely, unless it starts with it. The window is read by OCR only when nothing published tells what is there. Where no
  text can be read (an icon, a drawing) the gesture goes and its step says that nothing could be judged; when the window
  itself cannot be read, it is refused without `confirm: true`, except on a named control with its own UI Automation
  gesture.
- What a click or a drag presses, by coordinates, number or name, is the deepest control there, and only its own label is
  judged: its name, else the published text it contains (an icon and « Send » in a button without a name, wherever the
  click falls in it), else the text drawn in it. The name of the row or tab around it no longer passes for its label, and
  an element that is no control (a group) is judged on what its center presses. A named button laid over deeper content,
  such as a dialog drawn over its page, is judged as well. Enter, Space or an access key on a button without a name
  counts its published text too.

### Fixed
- The runtime receipts in `~\.nexus\status\runtime` were never removed, one file per session: the hourly maintenance pass
  now deletes those whose process has ended.
- « Cancel » clicked on a button whose text is published inside it, under a question that deletes for good, was refused as
  if it were the yes.
- The MCP registry entry lists the ARM64 bundle beside the x64 one.
- Codex guide: when a batch stops after a step that was not read back.
- Guides of the three profiles: what the safeguards read by OCR, and what they do not judge: a key (Enter, Space) on a
  button whose text is only drawn, an icon without text, and the place where a drag drops.

## [3.23.5] - 2026-12-22

### Fixed
- While the session's screen is not shown (a remote desktop that has stopped drawing, another desktop), a WPF menu closes
  as soon as it opens. The answer said that the menu item was « not found »; it now says that the screen is not shown, that
  no command was run, and what to do instead.

## [3.23.4] - 2026-12-22

### Fixed
- Antigravity's guide says, like the other two, what to do with a browser page that cannot be read in the background and
  with the first keys sent to a Chromium or Electron app. A test keeps the guides identical.
- The guides name the action `setValue` everywhere; two sentences still used its old name, `set`.

## [3.23.3] - 2026-12-22

### Security
- A link such as « Valider l'opération » or « Confirm transaction » asks again in a window whose title is about a payment.
- Enter in a field of GitHub Desktop's « Publish repository » dialog asks again; the toolbar button of the same name still
  holds back no commit message.

### Fixed
- A WPF menu command was sometimes « not found at this level »: WPF closes an open submenu when the foreground changes
  elsewhere. It is opened again once read back closed.

## [3.23.2] - 2026-12-22

What 3.23.1 had broken, found by comparing the answers of both versions to the same gestures.

### Security
- A link that pays, sends or publishes asks again whatever follows or precedes its verb (« Vérifier et payer », « Buy for
  $4.99 », « Send file »); only one that reads as a title stays free (« How to buy a car », « Purchase history »).
- « Publish to GitHub public repository » and « Git: Publish Branch » ask again in VS Code's command list.

### Fixed
- Choosing a means of payment or a price with a radio button or a box (« Virement », « 4,99 € ») is free again.
- Leaving an uninstaller, restarting after an uninstall, resetting an application's preferences and transferring a number of
  files are no longer refused.

## [3.23.1] - 2026-12-22

A second look at the guards, from everyday gestures rather than from what had changed (with NexusBrowser 2.45.1).

### Security
- « Yes » or « OK » is judged on the question it answers: « Send this message to everyone? », « Pay $49.00 now? », « Vous
  allez virer 500 € » need the user's yes, by click, Enter, Space or Alt+letter, in a native or a self-drawn dialog.
- More transfer, booking, refund, payment and post buttons are recognized (« Transfer funds », « Confirm booking », « Régler
  ma commande », « Rembourser »), « Delete for everyone », and closing an account or a subscription in twelve more languages.
- A box or a switch whose whole label is a command (« Publish », « Subscribe », « Rendre public ») asks like a button.
- Enter in a chat field that sends without a button (Discord's « Message #general »), and Teams' call shortcuts, ask too.
- Deleting a volume, « Are you sure you want to uninstall...? », « Reset this PC » and the reset of an app need `confirm`.

### Fixed
- Opening a mail, a file, a tab or a cell whose name holds such a word (« Please send me the file », « payment.pdf », a price)
  no longer asks, nor do « Undo send », « Ne pas envoyer », « End call », « Send to back », « Call history ».
- A new line in a page editor is no longer held by a « Publish » button, nor one in a classic Outlook mail by « Send »; Enter
  on a focused « Cancel » presses only « Cancel ».
- « Format Cells » and a document named « format » are no longer taken for a disk to format; cookie choices, addresses and
  promo codes under a title that mentions payment are free.
- « Continue editing », « Save » and « Stay on this page » are no longer taken for a permanent deletion.
- VS Code's « Command Palette... » is found without its ellipsis, as in the other kinds of menus; in LibreOffice « Style A »
  is never taken for « Style B ».
- Documentation: the profile guides described LibreOffice's submenus and VS Code's menus as refused, and Codex's own
  window as blocked.

## [3.23.0] - 2026-12-22

### Added
- VS Code's menus, and those of any Chromium or Electron page that draws its own menu bar, open and run in the
  background: `menu` « File > Preferences > Settings » at any depth, or a click on `menuitem:File`. They were refused
  without the foreground.
- LibreOffice's submenus too: « Sheet > Navigate > To Next Sheet », « Data > Calculate > Recalculate ». An item is run only
  once it is seen highlighted.

### Fixed
- A menu item OCR misreads by one letter is found when nothing else in its menu is close to it.
- A submenu opened from another menu is listed by `windows` as « (popup) ».
- A LibreOffice just started came in front at the first menu command and stayed there while the menu was walked (4.7 s for a
  submenu): the user's window gets the foreground back within 0.3 s, before the walk goes on.
- An application that draws its own content (LibreOffice) gets its image back in the answer of an `act` that changed only
  its frame: a box it opened was named without the image, the only place its text and buttons show.

### Security
- « Post comment », « Submit review », « Reply all », « Répondre à tous », « Forward message », « Place bid »,
  « Abschicken » and « Bestel nu » need the user's yes (found by NexusBrowser).
- « No, delete it », « Cancel and delete » and « Cancel account » no longer pass for a refusal in a box that deletes for
  good; « You won't be able to recover it », « ¿Borrar para siempre? », « Clear all history? This can't be undone. » and
  « Empty the Recycle Bin? » are recognized as such boxes (found by NexusAndroid). So are « Delete 3 photos from the
  trash? This can't be undone. » and « Datei für immer löschen? », and « Restore » is no refusal (found by NexusBrowser).
- Ordering, sending and calling in more languages, Arabic included (« Bestel », « 确认下单 », « 電話をかける », « إرسال »).
- A menu item is judged without its shortcut too (« Reply all Ctrl+Shift+R »).

### Changed
- « Payment history », « Payment methods », « Moyens de paiement » and « Comprar por categoría » no longer ask for it, nor
  do « 결제 내역 » and « 支付方式 »; « Deny », « Refuser » and « Not now » are refusals, « Move
  to the recycle bin » stays free beside a permanent deletion, and a bin that empties itself « after
  30 days » does not hold back « Move ».

## [3.22.0] - 2026-12-21

### Changed
- An `act` on a window already listed answers with what changed in it, each element with what it was (« L'affichage est 56 »
  (was « L'affichage est 8 »)), instead of the whole window: 2.7 times shorter on the 1,113 comparable acts of two
  WindowsAgentArena runs. In 82 and 90 % of their uncertain acts the window had changed and nothing pointed it out. The
  image comes only when unproved steps changed nothing, which the answer says. `then="elements"` gives the whole list.
- A step's mark does not change: `~` until its own effect is proved.

### Added
- `act` names the windows that opened or closed since its steps began (`windowsOpened`, `windowsClosed`).

### Fixed
- In File Explorer, a key without a target (F2, Enter, Ctrl+C on the selected file) was refused, « Keyboard focus is
  ambiguous »: an unnamed pane of the tab bar reports the focus beside the file.
- An element whose change a narrowed look, an image or a cut list did not show is reported by the next « changes »; it was
  taken as already told.
- A second step on the same element was refused when the first one had changed its state (a click then a right click on a
  file, « The observed target/context changed since look »): each step is now checked against the window as it found it.
- The working-copy installer waits out an antivirus scan of the launcher it has just written, as `get.ps1` already did (a
  full test run failed on it once, « being used by another process »).
- The usage logs keep the cause of a refused key instead of « 0 earlier combination ».

## [3.21.0] - 2026-12-21

### Security
- Deleting for good now needs `confirm:true` whatever its form: Shift+Delete outside a text field, and, in a dialog that
  says it deletes for good (in one text or two), any button but a refusal, clicked or pressed by Enter, Space or its
  letter. Explorer's « Voulez-vous vraiment supprimer ce fichier de façon permanente ? » took a yes without it: « Oui »
  carries no word of the policy. No, Cancel and moving to the Recycle Bin stay free.
- Sending, paying, buying, publishing, calling and the irreversible actions are recognized in German, Spanish,
  Portuguese, Italian, Dutch, Polish, Turkish, Russian, Ukrainian, Chinese, Japanese and Korean, besides English and
  French: « Senden », « Pagar » or « 发送 » were clicked without the user's yes. « Order now », « Submit order », « Share now »
  and « Partager maintenant » are held too.

### Changed
- `look`, `act` and `launch` answer once, in text. The same window also went out as JSON (`structuredContent`), which a
  client such as Claude Code gives the model instead of the text: 7,911 characters of JSON for a Calculator look whose
  text took 3,396. Each element's line now carries its automation id, its access key and its flags, and leaves out
  `disabled=false` and `focused=false`; `look(format="json")` still gives the data. `launch` no longer declares an
  `outputSchema`; `windows`, `window`, `notifications` and `logs` keep theirs.

### Fixed
- An `expect` on an element merely present or absent (`exists`), already true before the step, is refused with nothing
  sent, as documented. The step was skipped and counted as done (`=`): a click on Calculator's « = » was left out so. The
  same goes for an element found by its name whose name is the postcondition, and an empty `all` is an error. A saved
  routine stopped by this refusal keeps its state (no review asked); save it again with an exact `expect`.
- A table's cells are no longer cut at 60 characters, a truncated document says so, and an unchanged image names the
  `screenshotId` its points now take.
- Launching a program that hands over to a Store app (`calc.exe`) returns that app's window when Windows starts it
  without showing it, instead of no window after 15 s.

## [3.20.23] - 2026-12-20

### Fixed
- A click (or an expand step) on an extension's button in Chrome's toolbar, such as uBlock Origin Lite's, now opens its
  menu in the background and is verified by the button's expanded state. It failed with « Unexpected HRESULT has been
  returned from a call to a COM component »: Chrome gives that button no Invoke and refuses Expand, so it is now pressed
  through its MSAA default action, after checking that the object found is that button.
- An extension's menu in Chrome, or another pop-up its browser window owns and that takes the keyboard (a bubble), is now
  listed by `windows` as « (popup) » with `dialogOf` its browser window, so `look` and `act` can target it and click its
  controls by element, in the background. It was listed by no tool and `look` answered « No window matches ». Hover
  cards, the status bubble and the address bar's drop-down stay out.
- A click on a button that opens a popup, whose expanded state is read back as open, is now reported ✓ instead of « ~ ».

## [3.20.22] - 2026-12-19

### Fixed
- A click at a point of a pop-up the window owns (Chrome's extension menu, such as uBlock Origin Lite's, a bubble or a
  drop-down drawn over the window) now goes to that pop-up, still in the background. It was posted to the window under
  it, which closed the menu instead of choosing « Pas de filtrage »; the step's mechanism now says « to the owned pop-up
  under the point ».

## [3.20.21] - 2026-12-19

### Fixed
- A click on an item of a Qt window's menu bar (VLC's « Tools ») is read back instead of « ~ sent »: its menu showing is a
  ✓ that names the menu's « (popup) » window; no menu showing is a ✗ that says why. The application taking the
  foreground for the click and the foreground given back to the user's window (which closes the menu) is said, with
  the command's shortcut as the background route; a click that toggled an open menu closed is said too.

## [3.20.20] - 2026-12-18

### Fixed
- A type that adds text to a field of a Qt window (VLC) no longer lands in the middle of what the field holds: the
  click that gives the field the focus put the caret under it, and « ...\monday » typed « \clip.mp4 » became
  « ...\mond\clip.mp4ay » (WindowsAgentArena lab, 18/12/2026). In a one-line field, End is now sent and handled
  before the text is posted, still in the background (a combo box or a multi-line field is left as it was).
- A LibreOffice menu item that is greyed takes the click and leaves its menu open: that menu is now closed again, and
  the step says the command most likely did not run (« ~ », never ✓). A menu of the same window already open before a
  `menu` step (left by an earlier gesture) gets Escape first, and a pop-up still showing is never taken for the menu
  the step opens; the next `menu` step failed on it (« Window has no size », lab of 18/12/2026). Another document's
  menu is left alone.
- An engine message that starts with the parameter it is about (« within: element absent from current observation »)
  is logged and journaled past its first colon, instead of « within » alone.

### Added
- When a background gesture brings its application in front and the user's window is given back after the reply (a
  dialog of the clicked window, Chrome activating itself), the shared journal now records how that ended in a line of
  its own: `foreground-watch:restored`, `kept-by-user`, `other-window`…

## [3.20.19] - 2026-12-18

### Fixed
- An engine started where its safety policy cannot be found no longer stops at once (« NEXUS_GARDE_FOUS is not set »,
  three times on 16/12/2026): the session starts and every guarded gesture is refused, fail closed, saying why and how
  to fix it.
- A failure on a named target is recorded in the usage logs and in the shared journal with what happened, the quoted
  name masked (« Target … absent from current observation; look again »), instead of « Target » alone.

### Changed
- A test keeps the calls that take the mouse, the keyboard or the foreground (`SendInput`, `SetForegroundWindow`,
  `SetCursorPos`…) inside the modules that hand them over with the user's agreement or give them back.

## [3.20.18] - 2026-12-18

### Added
- LibreOffice's menus in the background: `menu` « Sheet > Insert Sheet at End... », « Format > Cells... »,
  « Format > Paragraph... », « Insert > Page Break »… was refused with « No Win32 menu bar » (its menu bar and menus are
  drawn and expose nothing to UI Automation). The item is now found by its exact words, read by OCR in a background
  capture of the menu bar then of the menu that opens, and clicked there by posted messages: no mouse, no key, the
  user's window kept in front. An item not read exactly: the menu is closed again and nothing else is clicked, with the
  items it shows. A dialog of the window already open: refused before anything is sent, naming it. A submenu (three
  levels) does not open in the background: refused before anything is sent, pointing to the command's shortcut.

## [3.20.17] - 2026-12-18

### Fixed
- A postcondition written on an element by its index (`expect: {element: "[245]", field: "name", equals: "Suivis"}`)
  is read on that element even when the page recreates it under a new name (Gmail's star), found by its place: same
  role, same ancestors, same spot. A namesake in another row no longer makes it « Ambiguous postcondition target »
  or « unmet » while the effect took place; an element no longer at its place stays unobserved, never guessed.
- A click at an image point of a page Chrome does not publish in the background now says that its effect cannot be
  verified, and how to check it (the image, or `foreground:true` with the user's agreement); it stays « ~ ».

## [3.20.16] - 2026-12-18

### Fixed
- A menu bar that a Chromium or Electron page draws itself (VS Code's « File », « Edit »…) exposes no accessibility
  pattern and cannot be opened in the background. A `menu` path or a click on one of its items was refused with « No
  Win32 menu bar » or a bare « Needs the foreground »; it is now refused before anything is sent with what is true, and
  the window's own command list when its tree offers one that can be clicked in the background (VS Code's « Open Quick
  Access », with its index). `foreground:true`, with the user's agreement, still clicks it with the real mouse.

## [3.20.15] - 2026-12-18

Proved in the WindowsAgentArena lab VM (`bench/waa-agent/lab.ps1`), from the 3.20.14 runs.

### Fixed
- A call on an application that no longer answers (its window's thread frozen) now fails with ✗ « The application is
  not responding: soffice.bin (pid N), window "…". Nothing was read or sent », instead of « Unexpected HRESULT » or a
  timeout without a name; it may recover, or has to be ended and opened again.
- A button, menu item, link or tab named with its role (`button:Use Excel 2007-365 Format`) in a dialog that draws its
  controls itself and exposes none of them (LibreOffice's « Confirm File Format ») is found as the one text the look's
  OCR read with the same words, case and punctuation aside (« use Excel 2007—365 Format »), and clicked there in the
  background; never a part of the words, never one of two.

## [3.20.14] - 2026-12-18

Fixes found in a WindowsAgentArena lab VM (`bench/waa-agent/lab.ps1`: the arena's Windows 11 image and apps,
NexusWindows driven by scripts, no model), from the failures of the full runs of 16-17/12/2026.

### Fixed
- VLC's menus (Qt) are listed by `windows` as « (popup) »: they opened in the background, but Qt's menu windows were
  taken for drop-down shadows and its title (« vlc ») kept, so no tool showed the open menu. Tools > Preferences now
  opens from the menu bar behind another window, the menu's items read by name.
- In Qt windows, a control named in the look (`button:…`, `checkbox:…`) is found at the gesture: its runtime id
  changes at every read, so every gesture on a name failed with « control identity changed ». A plain click goes to
  its visible center; `check`/`uncheck` too, proved by its checked state read again by role and name (`=` when already
  so). `set`/`clear` on a Qt field clicks it, erases its content key by key and types the text to the keyboard focus,
  proved by the field's value read again; `type` appends. A Qt drop-down cannot be picked by name: refused before any
  input, with the route (click it, then the option in its « (popup) »).
- Text and keys for an edit field that has the keyboard focus go to it even when it is laid out of view, without
  scrolling it first: an editor's input sink is kept out of view on purpose (VS Code's Monaco: « Target still out of
  view after scrolling » in 11 VS Code runs of the full runs). A click still needs the target shown.
- A window with more than 4,096 accessible elements no longer fails `look` and every `act` (« Accessibility tree
  exceeds inspection bound »): the tree read so far is kept, the parents of what was left are flagged `unreadable`
  (use the image there). A level-by-level read (a provider that cannot answer in one round trip) stops after 20 s the
  same way, and a branch deeper than 64 levels is cut alone.

## [3.20.13] - 2026-12-17

Fixes found in the two full WindowsAgentArena runs of 16-17/12/2026 (154 tasks each, Claude Opus 5.5 driving the
arena's Windows 11 VM through NexusWindows 3.20.12: `bench/waa-agent/failures-full.md`).

### Added
- Menus and drop-downs that an application draws itself (LibreOffice, Qt) are listed by `windows` as « (popup) »
  windows of their owner: `look` reads their items (from their image) and `act` clicks them, in the background. Such a
  menu closing after a click is `~` (the command's effect is not read back), never ✓.

### Changed
- Alt+letter (a menu's access key) now goes in the background to any window that takes posted keys, as it did for
  Chromium: `WM_SYSKEYDOWN` with the Alt context bit under the target thread's simulated keyboard state (measured in
  the arena's VM: LibreOffice Calc's Edit and Insert menus opened behind Notepad, which kept the foreground). Alt alone,
  Alt+Tab, Esc, Space and F4, and the Windows key are still refused.
- Shortcuts with Ctrl or Shift to an application whose window is in front now go, posted, when nobody has touched the
  mouse or keyboard for 2 s, as single keys already did (« The target shares the foreground thread: posted keys
  refused » in some forty background-only tasks with nobody at the keyboard). The simulated state stays that thread's,
  and a key the user presses meanwhile keeps its real state.
- The guard against acting on a changed window is limited to what the gesture means: the live text of a label or an
  image beside the target (a running timer, a counter, a caption) and the value the batch itself just set no longer
  refuse the act (Clock was refused from step 2 to 12 while its timer ran); a target bound to the runtime identity of
  the look's `[N]` is found again after changes elsewhere in the window. Commands, fields, selection, check and expand
  states around the target, and any new dialog, still require a new look.
- A batch goes on after a `~` step when the next step is a point of the latest image (date pickers and wizards cost
  one call per click).
- In Qt windows (VLC), whose controls get a new UI Automation id at every read, a click by `[N]` goes to the control's
  visible center, as for a control listed without an id (« Target is no longer present (control identity changed) »
  in all 28 VLC runs).

### Fixed
- The WPF speed test is no longer measured with the screens asleep (WPF does not render and its menu settles late:
  red on every night run, green whenever the screens were on).

## [3.20.12] - 2026-12-16

Fixes found by Claude driving WindowsAgentArena's Windows 11 VM through NexusWindows (rehearsals of 16/12/2026,
`bench/waa-agent/failures.md`).

### Changed
- A click or menu command the application only acknowledged (UI Automation « Invoked » event, a Win32 window returning
  from its `WM_COMMAND`) is now `~`, with its own message, never ✓: it says the click arrived, not what it did (Clock's
  search suggestion was ✓ « Invoked » while no city was added). ✓ needs a state read back: the control's own
  Toggle or SelectionItem state, its dialog closing, or the step's `expect`. The window is still read once after the
  click, and the act's final observation adds no image for that sole uncertainty.

### Fixed
- `typeText` without a target in a window that exposes no text field (LibreOffice, VLC and other apps their toolkit
  draws) was refused (« Text input needs a named field »). Its characters are now posted as `WM_CHAR` to the window
  holding the keyboard focus, in the background, after the same focus and password checks as a key; `~` unless an
  `expect` reads it back. `setValue` still needs a named field.
- An act no longer stops after a click on an image point or a text sent to the keyboard focus when the next step is a
  key or a text without target: each such step reads the keyboard focus again before input (one agent step per
  gesture in canvas apps before).
- A visible dialog without a title (LibreOffice's message boxes) was missing from `windows` and unreachable by `look`
  and `act`. It is listed with `dialogOf` its owner, named « (untitled dialog) » and its first text, never by its
  owner's title.
- A batch whose steps all name the same control (a field set, then its Enter) is bound to that control like a single
  step: other parts of the window may change meanwhile (Edge's new tab page refused the address bar's act 3 to 5 times
  in a row, « Interface structure changed »). A batch over several controls keeps the whole-window guard.
- A click whose target is a dialog's window or title bar (LibreOffice's « Confirm File Format », whose tree holds only
  the window) was refused as an irreversible action because of the dialog's title. The surface of a dialog is no
  trigger; its buttons, links and menu items still are.
- A plain left click by index on a control listed without a runtime identity (VLC's Qt buttons) was refused; it goes
  to the control's visible center, with a point's own guards.
## [3.20.11] - 2026-12-16

### Changed
- A shortcut of a classic Win32 window that the window's own accelerator table maps to a command of its menu bar
  (Notepad's Ctrl+S: Save) is posted as that command, as the application's accelerator sends it (WM_COMMAND, code 1),
  once its menu is initialized and the command read enabled; nothing else changes (same foreground watch, same proof).
  Posted as keys, a Ctrl or Shift shortcut held the target thread's simulated keyboard state for 500 ms: Notepad's type
  and save took 1442 ms on the bench of 16/12/2026, against 1387 ms for Cua Driver 0.76.3, which brings Notepad in
  front to press the keys. The table is read from the executable's resources, the module loaded as data only; a
  shortcut it does not map to exactly one command of the menu bar, an Alt shortcut, or a disabled command still goes
  as posted keys.
- Bench of 16/12/2026, afternoon (`bench/results/2026-12-16-nexuswindows-3.20.11`): 60/60, mouse, keyboard and
  foreground untouched; Notepad's type and save 647 ms (1442 ms with 3.20.10 in the morning) against 1099 ms for Cua
  Driver 0.76.3 the same afternoon; WindowsAgentArena in both start modes unchanged (90/105, Edge apart 90/90).
- The 300 ms watch that follows a single posted shortcut (a window of the target that takes the foreground is given
  back at once) runs beside the step's proof, under the foreground token still held, instead of before it: the same
  watch, every 10 ms from the gesture, collected once the proof has read the window or the saved file back.

### Fixed
- A command in a Win32 submenu of 8 to 15 items (Notepad's File menu: Save, Save As, Print...) was not found by a
  `menu` step: the submenu's item count, in the high byte of GetMenuState, was read as a separator.

## [3.20.10] - 2026-12-16

### Changed
- A background step on a WPF window is about a third faster, with the same proof of its effect: on the bench of
  16/12/2026 a WPF check box, list item and menu command took 429, 488 and 442 ms against 372, 467 and 302 ms for
  Cua Driver 0.76.3, which reads nothing back. The time went to waits and reads that proved nothing more, now gone:
  - the act's final observation shows the window as its settle last read it, instead of reading it once more, and the
    settle starts from the step's own read back (still two readings 50 ms apart, still 300 ms at most);
  - the first step of a batch no longer reads the window again a moment after the batch's opening read validated it;
  - the 30 ms watch for an application that activates itself after a background gesture runs during the step's read
    back, and only what is left of it is waited (the foreground is still read at the end of the 30 ms, and a taken
    foreground is still reported);
  - waits of a few milliseconds last what they say (a high-resolution waitable timer): `Thread.Sleep` rounded them up
    to the 15.6 ms system tick;
  - a WPF or WinForms menu opening is read every 10 ms instead of every 50 ms, and a menu path is searched in one
    cached read of the menu's subtree instead of one cross-process call per element and property.
- New test (`ActSpeedTests`): an act of one background step on a WPF check box, list and menu takes at most three
  reads of the window, the settle's 50 ms and 60 ms (the best of seven runs against the best look); 3.20.9 fails it.
- Bench of 16/12/2026 (`bench/results/2026-12-16-nexuswindows-3.20.10`): 60/60, mouse, keyboard and foreground
  untouched, median 271 ms (421 ms with 3.20.9); WPF check box, list and menu 279, 291 and 289 ms; Win32 tasks 164 to
  179 ms (259 to 306 ms). WindowsAgentArena in both start modes unchanged: 90/105 (the Edge trials apart, 90/90), no
  window truly held or left in front, no mouse, no key, no false success.

## [3.20.9] - 2026-12-15

### Fixed
- A click on a dialog's OK (or Cancel, Close, Yes...) that closes the dialog is reported ✓, verified by the closure
  itself: the window the click was sent to existed and its handle is destroyed afterwards. It was reported « ~ Window no
  longer exists » (the read after the click found no window), although the dialog had done what was asked. A
  postcondition is still judged when it can be without the window (a file on disk, an element or a text that must be
  gone); one that needs the closed window (a value, a title, a text shown) leaves the step « ~ » and says the window
  closed. Only a click or a menu command is proved by a closure, never text, a key or a scroll. When the window closes
  while the act's final observation reads it, the answer says the window closed instead of « Final observation
  unavailable: Window no longer exists ».
- `commun/package.ps1` started from Windows PowerShell 5.1 runs again under PowerShell 7 by itself, with the same
  parameters, and says so; without PowerShell 7 it says how to install it.
- `commun/package.ps1` with a reused `-Out` folder no longer fails at `SHA256SUMS.txt`: the previous run's packages and
  checksums are removed before the build (a failed build never leaves an older package behind), and `SHA256SUMS.txt`
  lists exactly the files the run wrote, hashed before the file is written (`commun/package-output.ps1`).

## [3.20.8] - 2026-12-15

### Changed
- A click on an item of a Win32 tree view in a dialog box (Folder Options' « Afficher les fichiers, dossiers et
  lecteurs cachés », Internet Options' advanced settings) goes through the tree view's own messages, in the background:
  the item is found from its UI Automation runtime id by walking the tree's handles, selected by the tree itself
  (`TVM_SELECTITEM`, which brings it into view without the focus), then Space is posted to the tree, as for a person's
  Space: the dialog changes the option, and its own OK or Apply writes it. 3.20.7 asked for the user's hand there; its
  UI Automation proxy had taken the focus and left the dialog in front. The open dialog is never bypassed: the option
  changes in it, where the user sees it. Measured in Windows Sandbox (`bench/run.ps1 -Suite omnibox -Only hidden-nexus`,
  3 trials): the option ✓ verified, then OK, File Explorer listed the hidden file within 0.1 s (read through its UI
  Automation tree), `Hidden` = 1, no foreground taken, no mouse or key.

### Added
- A radio or check box option served by MSAA without a Toggle pattern (an option of a Win32 options tree) shows its
  state (`checked`), read from MSAA's `STATE_SYSTEM_CHECKED`: the agent sees which option is chosen, a click on the
  chosen radio option sends nothing, and the click on another is verified by that state read back.

## [3.20.7] - 2026-12-15

### Changed
- An item of a Win32 tree view (SysTreeView32) in a dialog box that is out of view is no longer scrolled into view in the
  background: its UI Automation proxy did it by taking the focus, and Windows then put the dialog in front and left it
  there after an injected key NexusWindows did not send (Folder Options' « Afficher les fichiers, dossiers et lecteurs
  cachés », WindowsAgentArena, 5 trials of 5). NexusWindows now asks for the user's hand (the standard hand-off) before
  anything is sent; decided by the control's class, never by its label. File Explorer's navigation pane, a tree outside
  a dialog box, still scrolls in the background.

### Fixed
- `look(window="screen")` on a desktop that is not drawn (a remote session whose client is minimized or disconnected,
  no foreground window) answered "Desktop BitBlt failed", an engine error; it now answers, as for a locked session,
  "Secure or unavailable input desktop: no screenshot taken". A failed BitBlt on a local desktop that is drawn stays an
  error, with its code.

## [3.20.6] - 2026-12-15

### Changed
- `launch` watches the foreground from its dispatch until it has been quiet for 2 s after the window was found (6 s
  at most), gives it back to the user's window each time the launched application takes it (unless the user acted
  meanwhile: their choice wins), and says what it saw in its answer (`foreground`: never taken, taken and given back,
  or left as the user chose, with the times). Before, it watched 1.6 s after the observation and said only
  `foregroundReturned`. Measured on Edge, Chrome and an Electron app (Antigravity) launched while the user's window was
  in front, 3 times each (`bench/run.ps1 -Suite omnibox`, `launch-*` scenarios): none ever held the foreground, with
  3.20.5 as with 3.20.6. The "Edge comes in front about 1 s after `launch`" reported with 3.20.5 was a foreground event
  Windows raises for the new window while the user's window keeps the foreground and never loses activation.

## [3.20.5] - 2026-12-14

### Changed
- In a Chromium or Electron app (Edge, Chrome, Electron apps), NexusWindows no longer lets the process come in front at
  its first background input. Typing and keys there go through a simulated activation (window messages, the user's
  window staying in front), and a process's first one lets it use the right to the foreground Windows gives it at its
  launch: Edge came in front about 220 ms later, whatever the key, and never at the next ones (omnibox probe,
  `bench/run.ps1 -Suite omnibox`). NexusWindows gave the foreground back at once, but took it without asking. Now that
  first activation is refused before anything is sent, with the standard hand-off (`handOff.ask`), once per process
  and engine session; after the user's yes (`foreground=true`) it is done under the shared foreground token and their
  window is given back, and the process's next inputs stay in the background without asking. What has a direct route
  (UI Automation value, invoke, toggle, selection, expand) never needs it: setting the address bar's value, clicking,
  checking. Such a refusal never takes the brief foreground lease of an ignored key. A menu item of such a process
  (Edge's « Paramètres », which opens a page) waits for the same yes: invoking it let Edge use that right too.
- An act with `foreground=true` no longer reads a browser page in front on its own: that is `look`'s
  `foreground=true` only.

## [3.20.4] - 2026-12-14

### Changed
- A browser page is no longer read by bringing the browser in front on NexusWindows' own initiative: 3.20.2 did it
  once per Edge process, for 130 to 190 ms, without asking, against the promise of never taking the user's
  foreground. Edge 159 and Chrome build a page's accessibility only for a reader while the browser is in front, so
  `look` now says when a page is not readable in the background: in Chrome with NexusBrowser installed (its native
  messaging host `com.nexus.browser_auth` declared to Chrome, its manifest on disk), that the page is read with
  NexusBrowser's tools; otherwise it gives `handOff.ask`, one sentence for the user (install NexusBrowser, for Chrome,
  or let the AI bring the window in front for a moment). The read in front happens only when the AI looks again with
  `foreground=true` after the user's yes: the engine waits for their hands to be off, reads with the browser in front
  (600 ms at most) and gives their window back. The reveal of a covered browser window (a minimize and a restore
  without activation, since 05/11) follows the same rule: Edge activates itself when restored, so it is part of that
  agreed read and never done otherwise. Bench: the Edge tasks of the WindowsAgentArena suite, where the
  bench gives no such yes, now fail for NexusWindows instead of passing with the foreground taken.

## [3.20.3] - 2026-12-14

### Fixed
- File Explorer's Paste keeps the user's window in front: invoked through UI Automation, File Explorer brought itself
  and its progress window forward. When the button is the shell's own Paste (its label read from shell32, so in the
  display language), the clipboard holds files, the window shows one folder in one tab and no name would collide, the
  copy or move is done by the shell's file operation without its user interface; otherwise File Explorer's own Paste
  runs as before (it asks about conflicts itself).
- A folder of File Explorer's list opened by a double click is opened by the shell (Navigate2), found by the name the
  window shows among the folder's items: invoked through UI Automation, File Explorer brought itself in front.

## [3.20.2] - 2026-12-14

### Fixed
- Edge's pages are readable when the user opened Edge and it is covered. Edge 159 builds a page's accessibility only
  once a UI Automation client asks while the browser is in front: in the background it published its toolbar and never
  its page, to every tool, whatever was asked (MSAA, IAccessible2, UI Automation events, the window uncovered, the
  screen-reader flag; Edge accessibility probe, `bench/run.ps1 -Suite edgea11y`). Once per browser process, while the
  user is not using the keyboard or mouse, NexusWindows brings the window in front for one read (130 to 190 ms
  measured) and gives the user's window back; the pages then stay readable in the background.
- The reveal of a covered Chromium window (minimize and restore without activation) applies to Edge again: Edge 159 no
  longer has the page host child window it looked for. A target absent from a covered Chromium page is looked for again
  after one reveal (Edge's « Polices » settings page published an empty group until then).
- A button that only opens its popup (Edge's settings select menus) is clicked by expanding it, where the click asked
  for the foreground.
- A settings switch whose name holds an outward word (« Envoyer des demandes « Ne pas me suivre » ») is flipped without
  the accord reserved for sending: a switch sends nothing and is flipped back as easily.

## [3.20.1] - 2026-12-14

### Fixed
- A name shared by a control and the parts inside it is that control: a click on « Notifications » in Settings >
  System (a list item holding a group and a text of the same name) was refused as ambiguous although `look` showed one
  element. A Settings card named like the combo box it holds (« Personnaliser votre arrière-plan ») aims at the combo
  box. Found, like the fixes below, by the WindowsAgentArena tasks added to the bench (`bench/run.ps1 -Suite waa`).
- A target that an earlier step of the same `act` brings (a Settings page opened by the previous click) is told apart
  by what its step does when two elements share its name: `check`/`uncheck` aims at the toggle (not the page's
  breadcrumb button), `select` at the combo box (not the card beside it).
- `check`/`uncheck` prefers the one element with a checked state even when another of the same name is on screen and
  the toggle is below the fold (Settings > Storage, « Assistant Stockage »).
- `check`/`uncheck` named like an element of the current page that is no switch (Settings' home lists a « Notifications »
  card) looks for the switch when its step comes, on the page an earlier step opened, instead of refusing the whole act.
- File Explorer's navigation pane (a Win32 tree) is driven in the background: a tree item is selected through
  SelectionItem (TVM_SELECTITEM), and the pane follows it, where a click asked for the foreground.
- The menus of File Explorer's command bar (« Autres options », « Nouveau »), Windows App SDK popups in their own
  window, are read with the window that opened them: their items were absent from `look` and `act`.
- Every role `look` prints qualifies a name in `act` (`splitbutton:Modifié le`, a column header); before, a role other
  than the common ones was taken as part of the name.
- An option of a long combo box (Settings' 140 time zones) that the open list does not publish is found by its exact
  name and realized (ItemContainer) instead of « Option did not appear after expanding the list ».
- A name absent from the window answers « Target … absent from current observation » instead of « Container birth
  unavailable for materialization » when a list of the window could not be identified.
- A key that makes the app open a dialog in front of the user's window (Notepad's Ctrl+S on a new document) gives the
  foreground back, as a click already did.
- An app that brought itself in front of the user's window during a background `act` (File Explorer opening its
  command bar's menu or its copy progress) is sent back behind once the act is over, unless the user acted meanwhile;
  the menus the steps opened stay usable until then. The bench counted File Explorer still in front at the end of 23
  of 105 trials.

## [3.20.0] - 2026-12-14

### Added
- A Save, Export or Download step can be proved by the file on disk instead of a dialog that closes:
  `expect:{file:"<absolute path>"}` holds once that file was written after the gesture began and is complete (size
  and write time unchanged over 300 ms, no writer left); `expect:{newFileIn:"<absolute folder>"}` once a new complete
  file appeared there, partial downloads (`.crdownload`, `.part`, `.tmp`…) set aside. Only file metadata is read.
  Such a step waits up to 10 s by default. Bench: Notepad's Ctrl+S, `~` (sent, unconfirmed) until now, is verified
  by the saved file.

## [3.19.1] - 2026-12-14

### Added
- Started inside an agent sandbox, NexusWindows says so at every tool call (except `logs`) before anything is sent,
  and how to start it instead. Measured with `codex sandbox` on Windows 11 26H2: Codex runs a sandboxed command on a
  private desktop (`CodexSandboxDesktop-…`, and as `CodexSandboxOffline` in its "elevated" mode) where none of the
  user's windows are, so an engine started there saw nothing. Codex starts NexusWindows as an MCP server from its
  app-server, outside that sandbox (checked on the same PC: the user's account, session and desktop): nothing changes
  there. `NexusWindows.exe --containment` prints the verdict.

## [3.19.0] - 2026-12-13

Measured by three new suites of the sandbox bench ([`bench/`](bench/README.md)): elevated windows, a campaign over
every Windows page, and a synthetic pen probe.

### Added
- Elevated windows (regedit, an administrator MMC console, an elevated Task Manager): when the target window runs
  above the engine's integrity level, its requests go to an elevated helper of NexusWindows itself, started on demand
  through NexusFree (elevation without a UAC prompt) with the account's own elevated token, in the user's session,
  child of the engine, ended with it or after 10 minutes without a request. Both ends check each other (process ids,
  executable, account) before the first request; nothing is installed or weakened in Windows. Without NexusFree the
  step is refused before anything is sent and says why; a SYSTEM process's window is never driven. Bench: 5/5 tasks
  on elevated windows from a medium-integrity engine, none before (`Access denied`), mouse, keyboard and foreground
  untouched.
- Standard hand-off: a step with no background route is refused before any input with `handOff.ask`, one fixed
  sentence in the Windows display language ("Je n'y arrive pas sans la souris : tu me laisses le PC 10 secondes ?
  ..."), and `next` says to repeat the step with `foreground:true` only after the user's yes (the engine then waits
  for their hands to be off, acts under the shared foreground token and gives the foreground back).
- [Windows pages map](docs/windows-pages.md) (and [JSON](docs/windows-pages.json)): every Settings page, Control
  Panel applet, MMC console, system tool, Explorer and properties dialog and common dialog, what NexusWindows does on
  it (measured) and the equivalent command an agent can use with its own tools.

### Fixed
- Windows of an elevated process were refused with `Access denied` before any route was tried: the application id
  is now read with the least process access (`PROCESS_QUERY_LIMITED_INFORMATION`).
- A captioned dialog whose owner window is hidden (rundll32's Environment Variables, a Control Panel applet) is
  listed and can be looked at by its id; it was skipped (`No window matches`).
- `launch` of a Control Panel applet (`control.exe /name ...`, a `.cpl`, `rundll32`) or of a Control Panel page shown
  by Explorer returns its window as a candidate in about 3 s instead of none after 16.7 s.
- `check` / `uncheck` by name aims at the one control with a checked state when another control has the same name (a
  Settings toggle and its page's breadcrumb button, « Notifications »); it was refused as ambiguous.
- A Win32 button whose dialog activates itself while handling the click (a property sheet's Apply) gives the user's
  window back at once, under the shared foreground token; the dialog kept the foreground.
- An unnamed control (regedit's address bar) can be aimed at by its number from the look: it is found again by its
  runtime id, role and ancestry; it was refused (`no stable semantic selector`).
- `look` no longer fails with `An item with the same key has already been added` on a window whose provider describes
  two elements identically (Programs and Features): each keeps its own number, stable from one look to the next.

## [3.18.16] - 2026-12-13

Found by the new comparison bench ([`bench/`](bench/README.md)), which runs NexusWindows, Cua Driver and Windows-MCP
on the same tasks in a disposable Windows Sandbox.

### Fixed
- `typeText` into a Win32 edit field in the background appends its text at the end, as documented. It was inserted
  at the caret, which is at the start of a document just opened (Notepad), so the step stopped on `Postcondition not
  observed` and the next step (Ctrl+S) was never sent.
- A menu command is verified without `expect`: a UI Automation menu (WPF) by its menu item's `Invoked` event, a
  Win32 menu by the application's window returning from the `WM_COMMAND`. Both were reported `~` (sent,
  unconfirmed) although they had run.
- A Win32 push button clicked in the background (a covered or minimized window) is verified the same way: its
  `BN_CLICKED` is sent to the parent window as the button itself sends it, instead of posted, and the window's
  return proves the click was handled. A window that does not answer within 0.75 s (a modal dialog opened by the
  click) leaves the step `~`, never sent twice.

### Changed
- `act` returns the updated window as soon as two readings 50 ms apart are identical, instead of after a fixed
  300 ms (still 300 ms at most; an explicit `settle_ms` is waited in full): about 150 ms less per `act`, and 200 ms
  less on a Win32 check box.

## [3.18.15] - 2026-12-13

### Fixed
- Choosing an option in a list with `select` is verified at the first gesture in Win32, WinForms and WPF lists
  ([#14](https://github.com/pironjulien/NexusWindows/issues/14)). The choice was made and the application notified,
  but the step read a value that a list does not carry and reported `Postcondition not observed`, so a script fell
  back to other gestures. A list's value is now the name of its one selected item.
- `select` in a virtualized WPF list finds an option scrolled out of view by its exact name, realizes it, then
  selects it, instead of refusing it as absent from the list.
- A `scroll` on a Win32 or WinForms list (or any control with its own scroll bar) is verified: the scroll bar's
  position is read before and after the wheel, instead of a `~` that left the result unknown.

## [3.18.14] - 2026-12-13

### Fixed
- `launch` on a desktop without Explorer now starts a program from a packaged AI app too (Claude Desktop, Codex)
  ([#14](https://github.com/pironjulien/NexusWindows/issues/14)). Such an app keeps every program the engine starts,
  even one created out of its jobs, so 3.18.13 always refused there. The program is now created by Windows' process
  service (WMI `Win32_Process.Create`), out of the app: it outlives the session, runs under the user's own account,
  in the user's session and not elevated, and is checked for all of this while suspended, before it runs. WMI only
  starts programs on the interactive desktop: on another desktop (one made with `CreateDesktop`), `launch` still
  refuses and says why. Links, documents, folders and shortcuts still need Explorer, and an engine running as
  administrator still launches nothing without it.

### Added
- `launch` says how it started the application: `route` is `explorer`, `direct` (a desktop without Explorer) or
  `wmi` (a desktop without Explorer, from an app that keeps what the engine starts).

## [3.18.13] - 2026-12-13

### Fixed
- `launch` works on a desktop that has no Explorer shell (a kiosk or custom shell, Server Core, a desktop made with
  `CreateDesktop`) ([#14](https://github.com/pironjulien/NexusWindows/issues/14)). It said "The interactive Explorer
  launch broker is unavailable" and started nothing. A program (an `.exe` by its path or its name) is now started
  directly on that desktop, outside the engine's and the AI app's jobs so that it outlives the session, as it does
  through Explorer. A link, a document, a folder or a Start menu shortcut still needs Explorer: `launch` says so and
  asks for the program's executable instead. Where the AI app keeps every program the engine starts (a packaged app
  such as Claude Desktop holds its whole process tree), or where the engine runs as administrator, the program is
  never run and the reason is given.

### Changed
- Dependencies: Jint 4.18.2 (tests; security release), CodeQL action 4.39.5 and NexusSystem's shared release
  workflows 1.12.6 (CI).

## [3.18.12] - 2026-12-10

### Security
- Built with .NET 11.0.1, Microsoft's security update of 2026-12-08: the engine and its launcher, compiled ahead of time with Native AOT, embed the fixed runtime.
  Nothing changes in how you use it; the update arrives like any other version.

## [3.18.11] - 2026-12-04

### Fixed
- `act` gives Claude and Antigravity the full step schema Codex had: the three profiles now receive the same one
  (`kind`, `target` or `selector`, the fields of each kind, `expect`). Claude and Antigravity received an empty step
  object, and an AI invented `{"do": "invoke"}`. An unknown kind is now refused with the list of kinds, and a `kind`
  step carrying the older `check` is refused instead of losing its postcondition.
- The guides (the four READMEs, the skill of each AI, the cookbook) describe that one step form, `kind` + `expect`,
  the older `do` / `check` form being still accepted; `look(show=...)` is named the same everywhere (`mode` is its
  older name, now described in the schema), and the Codex guide gives `marks` its real default, `auto`.
- Typing in the background into a web field embedded in another application (WebView2: the Feedback Hub's text box)
  goes through UI Automation Value, like `setValue` already did, instead of "Needs the foreground: Background typing
  needs a native Edit control". Chromium's own windows keep their simulated-activation route; one route is chosen
  before any input.
- `launch` of a link handled by a Store app (`feedback-hub:?newFeedback=true`) names the app's new window by the app
  id Windows associates with the link, instead of "no window could be attributed".
- `window` keeps the real cause of a command whose outcome is unknown (`cause`, and in the message), such as a
  sleeping screen for `front`, instead of only "Window command may have been sent".
- `windows` reports `framework` `WinUI` for WinUI 3 and XAML Islands apps (Photos, Notepad, Feedback Hub, Terminal)
  instead of `Win32`.

## [3.18.10] - 2026-12-04

### Fixed
- `--register` (run by `get.ps1` on a first installation) honours the AI apps skipped in NexusSystem's
  `%USERPROFILE%\.nexus\nexussystem.json` (`claude-code`, `claude-desktop`, `codex`, `antigravity`): a PC that skips
  Claude Desktop no longer gets a `nexus-windows` entry in `claude_desktop_config.json`, which Claude Desktop's Code
  tab also loads, next to the plugin, as a second NexusWindows server. `--remove` still cleans skipped apps.

## [3.18.9] - 2026-12-02

### Fixed
- `launch calc` now returns the Calculator's window and its observation in a few seconds. `calc.exe` only hands over
  to the Calculator app (`ms-calculator:`) and exits, so the launch waited 15 s and returned no window. When a
  launched program shows no window of its own, the only new app window born after the launch is returned as a
  candidate (`opened` stays unknown: timing is no proof); with none or several, nothing is returned, as before.

## [3.18.8] - 2026-12-01

### Fixed
- `launch` now names the application's real window in WinUI 3 and UWP apps. It named the first new window, which in
  Notepad and Windows Terminal is a hidden helper window ("GDI+ Window (Notepad.exe)", a hidden "Windows Terminal")
  and in Clock the content window before Windows frames it: the launch returned a window that never shows, or two
  candidates, and no observation. A window that is shown wins; a suspended Store app's hidden window is named only
  when nothing shown came after 5 s; an invisible window never.
- `launch` with an observation (`then`) no longer fails as a whole when the observation does after a successful
  launch (Microsoft Store: "The current window has no attested capture frame"), which invited a second launch. The
  result says the application opened and gives `observationError`.
- `look`: `focused_element` and the full tree (`detail="full"`) now use the same indices as the listed elements; they
  showed the engine's internal index, off by one or more from the element they named (Calculator, Notepad, Terminal,
  Settings).

## [3.18.7] - 2026-12-01

### Fixed
- `act` no longer refuses every click in WinUI 3 apps (Feedback Hub) with "Target or its window is disabled (a modal
  dialog may be open)": UI Automation reports their root window disabled while the window is enabled and usable. A
  window now counts as blocked by a modal dialog only when Windows itself has disabled it, as it does for a real
  modal dialog; a disabled target is still refused.

## [3.18.6] - 2026-12-01

### Added
- `logs`: `source` (`all` by default, `calls` or `journal`), `tool` and `since` (ISO date or date-time) narrow the
  records. Each record says its `source`.

### Fixed
- `logs` now always returns the shared journal's gestures with the call records; the journal was read only when no
  call record existed at all, so in practice never.
- A call record now says which app the call worked on (executable name only, never a window title), the engine
  version and the session.
- A failure now says why: an exception gives its type and the short head of its message (`InvalidOperationException:
  No window matches`), a refusal its reason (`Refused: accord expired`), a step its message. Most of them read
  "Diagnostic detail omitted" before. The head is cut where screen text starts (first quote, colon, parenthesis or
  bracket) and dropped when it repeats a value of the call (typed text, key, target, window).
- Unknown tools and JSON-RPC internal errors are kept in the call records, not only written to stderr.
- Call records older than 30 days are removed at server start; nothing removed them before.
- `.cmd`/`.bat` are stored with CRLF and never converted (`-text` instead of `eol=crlf`): the Claude directory
  refused the plugin folder because a line-ending rule could change its `start.cmd` at install.

## [3.18.5] - 2026-12-01

### Fixed
- `get.ps1 -Remove` while a session is running: the engine version that session uses stays whole until the next run.
  It was deleted file by file around the running executable (`runtime.json` and the policy first), and a later
  installation of the same release kept that incomplete folder.
- `act`: a batch whose every step was held before any input (the user was typing, a guard rail, a confirmation asked)
  is no longer remembered as sent; sent again once the cause was gone, it was refused as "same batch already sent".
  A batch held by the emergency stop stays remembered.
- A click in a Chromium page that opens a window of its own: for the 3 seconds the foreground is watched, it is given
  back under the shared foreground token and only while that token is free, and no longer after a later gesture of
  the session took the foreground on purpose (`window` focus, a `foreground` step), which was sent back behind.

### Removed
- CI: the zizmor workflow audit. CodeQL (language `actions`) and OpenSSF Scorecard already audit the workflows.

## [3.18.4] - 2026-11-30

### Fixed
- Outward actions (send, pay, publish...): a click on the icon or text inside such a button, by `[N]` or by a point,
  is now held like a click on the button itself; only the inner element's own (often empty) name was checked. A key
  that can press several outward buttons (Enter on a page with "Publish" and "Send", or the same button found twice)
  is authorized by one accord naming them all: the single-use token was consumed by the first button and the second
  refused it at every try, even with the user's yes. A `menu` path is checked command by command, so a word that must
  be the whole label ("Reply", "Formater") is held in "Message > Reply" as it is on a click.
- `double_click` and `right_click` on a list item, tree item or tab are no longer proven by the item's selection: on
  an item already selected they were answered `=` (already true, nothing sent) and the file never opened. Without an
  `expect` they now report `~`.
- `clipboard`: a give-back that fails (another application holding the clipboard, a format refused) keeps the loan
  and tries again; the loan was dropped at the first failure and the user's content was lost. A write that fails after
  the clipboard was emptied gives the user's content back, and content that cannot be set aside (a metafile alone) is
  refused instead of being destroyed.
- A request cancelled by the client while it waited behind the running one starts cancelled; its cancellation was
  dropped and it ran in full.
- A right click no longer waits one second for a WinForms or WPF context-menu window in applications that have
  neither (Chromium, Win32, Tk).
- `get.ps1` under Windows PowerShell 5.1 with a profile path that has an accent (`C:\Users\Hélène`): the engine path
  was read back as ANSI into `installation.json` and the launcher refused every start.
- Codex `config.toml`: updating or removing the `nexus-windows` table no longer deletes the comment lines above the
  next table, a table followed by such a comment is no longer rewritten at every install, and a CRLF file keeps its
  line endings.
- `--register`: a Claude CLI that never answers is stopped after 60 s (the wait had no effect and blocked the
  installation) and one that cannot start is a failed declaration, not a crash; an unreadable Antigravity
  `config.json` no longer turns a finished installation into "failed".
- The stable launcher answers "run the installer again" (exit code 3) for an `installation.json` without an engine
  path or with a non-integer schema, instead of an unhandled exception.
- DevTools requests to `127.0.0.1` never go through a proxy from the environment or the system.

### Changed
- Claude and Codex READMEs: the `clipboard` tool (and, for Codex, `notifications` and `logs`) is described in the
  tools table.

## [3.18.3] - 2026-11-30

### Fixed
- `windows`, and `look`, `act` and `window` on a window named by its id, now work on a desktop that has no Explorer
  shell (a kiosk or custom shell, a desktop made with `CreateDesktop`)
  ([#14](https://github.com/pironjulien/NexusWindows/issues/14)). They failed with "Windows shell surface
  unavailable" because the taskbar and the desktop were looked up first and their absence was an error. A missing
  taskbar or desktop is now simply absent from the list; only a request for that surface itself (`window="taskbar"`)
  still says it is unavailable. `launch` is unchanged there: it starts applications through Explorer so that they
  belong to the user's session and not to the engine's process tree, and without Explorer it launches nothing and
  says so.

## [3.18.2] - 2026-11-27

### Changed
- Jint back to 4.18.0 and CodeQL action back to 4.39.4: 3.18.1 took releases younger than the 7-day cooldown the
  repository's Dependabot keeps; they will come back once past it.

## [3.18.1] - 2026-11-27

### Changed
- Dependencies: Jint 4.18.1 and xunit.v3 4.0.3 (tests), CodeQL action 4.39.5 (CI).

## [3.18.0] - 2026-11-27

### Changed
- NexusWindows now runs on .NET 11. It is still one self-contained native program (Native AOT, x64 and ARM64):
  nothing to install on your side, the update arrives as usual.
- Claude README: the "Why" section leads with NexusWindows's three ideas (like a person, only better; native to
  Windows; invisible). Anthropic's computer use now also reaches Team and Enterprise once an owner turns it on (Help
  Center, 24 November 2026), so the README no longer says those plans lack it.

## [3.17.12] - 2026-11-11

### Fixed
- Earlier engine versions no longer pile up between updates. A version an AI session was still running during an
  installation was kept, and nothing removed it until the next version came out (4 versions, 29 MB on one PC). The
  installed engine now runs the same cleanup itself: in the background, 20 s after an MCP server starts and at most
  once an hour, never delaying or failing that start, and skipped while an installation runs. A version still running
  or still declared by a client is kept, as at installation.
- The cleanup also removes what the source installation (`install.ps1`) left in `%USERPROFILE%\.nexus\nexus-windows`:
  its `build\` folders (about 4 MB each, never removed after an engine build, which is fixed too) and the `launcher\`
  builds other than the one the stable launcher comes from.

### Changed
- An installation or update waits up to 15 s for another one, or for the engine's cleanup, to finish before reporting
  that one is already in progress.
- The Native AOT compiler and trimmer move to 10.0.15, the runtime of the current .NET 10 SDK (10.0.14 no longer
  builds with it).

## [3.17.11] - 2026-11-09

### Fixed
- A key the application ignores when posted (WPF Ctrl+K) stays 1.2 to 1.4 s in front instead of 3.4 to 3.9 s (bench of
  9 November 2026, effect 6 of 6 for each profile): inside its brief foreground lease the window is read once, by the
  key's entry guard (focus, password and gesture guards unchanged), instead of three times, and the key goes straight
  to the real keyboard since the background was already refused before any input.

### Changed
- Claude and Antigravity READMEs describe the brief foreground lease of a key the application ignores when posted
  (WPF Ctrl+K: 1.2 to 1.4 s in front, once the user pauses, `fallback:false` refuses it);
  they promised a plain refusal without `foreground=true`.
- Claude README: Anthropic's computer use is a beta for the Pro, Max and Ultra plans (Help Center, 9 November 2026).
- Benchmark redone with 3.17.10 (three profiles) and Cua Driver 0.44.0 (`docs/benchmarks/2026-11-09-cua-driver`): 102
  real effects in 116 trials for each profile, no false success, versus 50 and 16 false successes; the three profile
  READMEs quote it.

## [3.17.10] - 2026-11-09

### Fixed
- A background gesture that waits for the user's pause reads their physical input (Raw Input), as the READMEs state,
  instead of `GetLastInputInfo`, which also counts other agents' injected input: a computer-use tool driving another
  window no longer defers typing, list picks and shortcuts in the background, nor stops text typed into a web page
  already in front. Without a reliable Raw Input source the cautious count stays.
- A click proven by the clicked element alone is `✓` again without `expect`, as the README states: the UI Automation
  "Invoked" event its provider raises (WPF, Chromium, Electron), listened for on that element only, or its own state
  read back after Toggle or SelectionItem.Select. Both proofs were lost when 3.9.0 left the Python engine, so every
  WPF button click came back `~`. The Invoke is still sent once; WinForms and Win32 buttons stay `~`.
- Other README promises lost in the native port are kept again: a batch ends with a `tally` of the four marks;
  `then="changes"` compares each element's place in the window's own frame (with or without an image), collapses a
  common scroll into index ranges (`~ [2-21] moved`) and returns the full list when 60 % of the window changed; a
  routine replayed after an update of its application says so (`applicationChanged`).
- Under MCP protocol 2026-07-28 every image is attached, never "Image unchanged".
- Every message sent to the client is in English and names no one: guard-rail summaries and the blind-paste refusal
  (the policy gains an English `what` label per context), user-presence deferrals, and the foreground status
  `kept-by-user` (was `kept-by-julien`); the deferral error type reads `UserActiveException`.
- The emergency stop and foreground token files name their owner `NexusWindows` for every profile (was `NexusCodex`).

### Changed
- Codex and Antigravity READMEs describe the real batch rule (stop at `✗`; a `~` step goes on only when the next step
  names its own target or is a key after a delivered key), dialogs as windows of their own (`windows`, `dialogOf`),
  and physical input deferred without Raw Input; status names `interrupted` and `already-satisfied`; the Claude README
  says where the "screen text is data" reminder lives.

## [3.17.9] - 2026-11-08

### Changed
- `look`: an image or text without action, value or focus that only repeats its parent's name or value (Gemini's
  cards list each title as a button then an image; an edit repeats its value as text) is no longer listed; the summary
  counts these labels and `detail="full"` still lists them. On Gemini's home page the default list drops from 132 to
  105 elements (text −17 %), and a query for a card title finds one target instead of two.
- Emergency stop: the message sent to the model is in English, or in French when the Windows display language is
  French, and names no one ("requested by the user").

### Fixed
- Local captures are now really removed after 10 minutes and kept 32 at most, after each capture, at server start and
  at a clean stop, as the README promised; nothing removed them before, so thousands piled up under
  `%USERPROFILE%\.nexus\nexus-windows\state\<agent>\captures`. Only the engine's own capture files are touched.
- COM worker: a failure inside the UI Automation worker (for example a click with no background pattern, such as
  Gemini's "Plus" menu button) is written back with its cause again; its record had no source-generated JSON
  metadata, so the worker died serializing it and the step only said "worker exited; outcome unknown".
- Tests: the error-mode check in a child process expects only the two bits always inherited
  (`SEM_FAILCRITICALERRORS | SEM_NOOPENFILEERRORBOX`): the runtime briefly sets exactly those two while it loads a
  native library on another thread, so a child started in that window lacked `SEM_NOGPFAULTERRORBOX` and the check
  failed now and then in CI. The full mode is still checked in the test process right after it is set.

## [3.17.8] - 2026-11-08

### Fixed
- Shared journal: a step that failed before any input (target not found, window gone, invalid argument, disabled
  element) is journaled `✗` with its short cause instead of `refus`, which the shared format keeps for a guard rail
  that sent nothing on purpose (garde-fous policy, protected application, password control or clipboard, blind paste
  then submit, foreground input not permitted). Such a step now reports the status `failed` (mark `✗` unchanged);
  guard rails keep `refused`. The review counted those failures as guard rails and left them out of its alerts.

### Changed
- Tests: the journal self-check classifies a target not found and a garde-fous refusal through the act step itself
  and checks that they are journaled `✗` and `refus` with their short cause.

## [3.17.7] - 2026-11-08

### Fixed
- Shared journal: a verified or already-satisfied step no longer writes its report message as `erreur` (the field is
  `null` on `✓` and `=`), and a completed `wait` step is journaled `✓` instead of `~` with the status `unknown`.

### Changed
- Tests: the journal self-check now verifies every field of the shared format v1 on each line (`v` 1, `ts` in UTC ISO
  8601 with milliseconds, `outil` the engine version, `appel`, `issue` among the valid values, `ms` a non-negative
  integer, `erreur` null on success and a short cause without screen text on a failure), so a journal that goes silent
  or loses a field fails the tests.

## [3.17.6] - 2026-11-08

### Fixed
- Tests: no test can show a Windows error box. The test process sets the error mode (no critical-error, crash or
  missing-file box) when it loads, and every process it starts inherits it; a test checks it in a child process.

### Changed
- The shipped engine no longer carries its test bench. The offline self-checks (the former `--*-selftest` methods),
  their instrumented local DevTools/WebSocket servers, the test-only JSON shapes and their source-generated metadata, and
  the Win32/GDI/SQLite imports only those checks used now live in the test project (`tests/EngineSelfTests`, with
  their own source-generated JSON context): they reach the engine through internal members (`InternalsVisibleTo`),
  and the engine keeps no self-test code. The unused `--indicator-frames` helper mode is removed. The Native AOT engine
  goes from 14,100,992 to 13,244,928 bytes (-6.1 %); every self-check runs unchanged, also against the AOT engine
  (`test.ps1 -Engine`).
- The engine's source comments are all in English: the 31 files that still held comments written in French before the
  profiles were merged are translated (comments only, no code change), and the English comments test no longer keeps a
  list of exceptions. It now also reads the comments of every versioned PowerShell and batch script (`commun/native-runtime.ps1`
  translated). The errors thrown by `commun/native-runtime.ps1` (installation and check of the common engine and
  launcher) are in English too, and the last French word left in an engine comment (`BusyIndicator.cs`) is translated.
- CI: the Tests, Fuzz and Release workflows take the .NET SDK from `global.json` (`global-json-file`) instead of a
  version written in each workflow. `global.json` names 10.0.402 as a minimum with `rollForward: latestFeature`, so the
  CI still installs the latest .NET 10 SDK (10.0.403 today), the same rule a local build follows; it is not an exact pin.

## [3.17.5] - 2026-11-07

### Fixed
- An exception that escapes a request (a decoder bug, never a refusal: a tool's own failure was already an `isError`
  result) no longer ends the MCP session: the server answers that request with a JSON-RPC internal error (-32603), writes
  the exception to stderr and reads the next line. An answer that cannot be written is handled the same way.
- An act target given as an index beyond any integer (`#99999999999`) is refused as an index no look showed, instead of
  an unrelated "saved routine" error; a name that reads as an index or a point gets a refusal that says so (found by the
  new fuzzing below).

### Added
- Fuzzing of the act tool's arguments (`tests/McpToolArgumentFuzzTests.cs`): steps of every kind and wording, with their
  targets, keys, texts and expectations, are mutated like the requests and decoded in isolation (step normalization
  against an observation fixture, the key grammar, routine and selector validation, the Windows panel plan); nothing is
  shown, read from the desktop or sent. Each decoder accepts a step or refuses it with a readable error. 20,000 steps in
  every `test.ps1` run, 2,000,000 in the weekly `Fuzz` workflow.
- `Registry status` workflow: an optional list of versions changes only those versions of an MCP registry entry.

### Changed
- The Codex and Antigravity READMEs show the current benchmark (3 November 2026) instead of the October tables of the
  retired Python engine, like the Claude README.
- The English comments test reads comments with a C# lexer (strings and literals skipped, quoted interface texts left
  out) and judges short comments and `/* */` blocks too; it found one more French comment, translated.

## [3.17.4] - 2026-11-07

### Fixed
- A malformed request no longer ends an MCP session. A request field of an unexpected JSON type (`jsonrpc`, `method`,
  `protocolVersion`, a tool name or the requested protocol version given as a number, an object or an array), a key
  repeated in an object, or a string escaping a lone surrogate (`"\uD800"`) threw while the request was read; for a
  cancellation notice that happened in the stdin reader thread, which ends the process. Such a request now gets the
  JSON-RPC error it calls for (parse error, invalid request or invalid params), or nothing for a notification.

### Added
- Fuzzing of the MCP request decoding (`tests/McpFuzzTests.cs`): seed requests of every method mutated byte by byte and
  structurally (JSON types swapped, keys repeated, deep nesting, truncation, long strings, random bytes) go through the
  stdin reader and `HandleMessage` for the three profiles, which must answer with a well-formed JSON-RPC message or
  nothing and never throw. 20,000 messages with a fixed seed in every `test.ps1` run, 2,000,000 with a new seed in the
  weekly `Fuzz` workflow; a call naming a real tool is never sent, so it never touches the desktop. It found the
  failures above.
- `Registry status` workflow (by hand, GitHub OIDC login): sets every version of one of this owner's MCP registry
  entries to deprecated, with a message naming its replacement, or back to active.
- Tests: no README states the product version by hand, and `CHANGELOG.md` keeps the Keep a Changelog format (an
  Unreleased section, its six change types only, a comparison link for every version).

### Changed
- The common engine moved from `codex/native/` to `commun/engine/`, next to its launcher: it serves the three profiles,
  not Codex alone. The tests, packaging, installer, release check and Dependabot follow; its code is unchanged.
- The Claude and Antigravity READMEs no longer state a version by hand (they still said 3.9.2); the release badge does.
- The Claude README's measurements now come from the current benchmark (3 November 2026, the common engine and Cua
  Driver 0.38.0) instead of tables of the retired Python engine.
- `TestResults/` is ignored by Git.
- Code comments are in English: the MCP server's are translated, and a test lists the 31 engine files that still hold
  comments written in French before the profiles were merged; the list may only shrink, each file being translated
  when it next changes.

### Removed
- `claude/bench`: the French notes and the 33 raw result files of the October 2026 Python bench, whose scripts were
  removed with that engine (archived outside the repository).

## [3.17.3] - 2026-11-07

### Fixed
- The cleanup of earlier versions counted a folder it had moved aside but could not delete (a file inside still in
  use) as removed, with its size: it is now reported "set aside, removed at the next pass" and only folders actually
  deleted are counted.

### Changed
- Tests: the running-engine test now reaches the blinded pass before checking the lock, so an engine without `engine.lock`
  (3.17.1 and earlier, `test.ps1 -Engine`) fails exactly there, its folder moved away; a lock-less control (a running
  copy of `cmd.exe` in a version folder) shows on every run that a blinded pass moves such a folder.
- Tests: the fallback when `engine.lock` cannot be created (the engine file itself held open) and the scan of an
  elevated process of the same account (run when one is present) are covered.

## [3.17.2] - 2026-11-07

### Fixed
- The cleanup of earlier versions (`--prune-installed`, run by every installation and update) could move away the
  version folder of a running engine it failed to see: it found running engines through `Process.MainModule`, which
  fails on an elevated process, a SYSTEM process or one of another session, and Windows does not refuse renaming the
  folder of a running program. Such an engine then lost its own files (`garde-fous.json`, its helper executable).
  Two guards now protect it:
  - the scan reads the image path of every process with `QueryFullProcessImageNameW`
    (`PROCESS_QUERY_LIMITED_INFORMATION`, granted on elevated processes); a process named like the engine whose path
    cannot be read at all keeps every earlier version and launcher until the next installation;
  - every engine started from a version folder holds that folder's `engine.lock` open for its whole life without
    delete sharing, so Windows refuses to move the folder whatever the scan saw; the cleanup reports it "in use" and
    leaves it whole. A folder already set aside by an interrupted cleanup gets the same check before its deletion.

## [3.17.1] - 2026-11-07

### Fixed
- `get.ps1` no longer fails with "being used by another process" when a scanner briefly opens the freshly copied
  engine (the same failure seen once with NexusAGYmail's `get.ps1` in NexusSystem's pack job on a fresh Windows
  runner). Renaming the staged engine folder to `native\<sha-256>`, and replacing the stable launcher by its fresh
  copy, wait out such an external, transient hold (sharing, lock or access violation while the staged item is still
  there) for at most 10 s; any other error still fails the installation, and a failed staged folder is removed.

## [3.17.0] - 2026-11-07

### Removed
- The Node.js adapter of the Codex profile (`codex/lib`, `codex/bin`, its REPL guide and `entry.mjs`, the vendored
  TOML reader, the `nexus-windows-codex` npm package files, `codex/.mcp.json`, its own `.codex-plugin` and
  `.agents` marketplace, `setup.ps1`, `install.ps1` and the `node --test` suites). Codex already ran the native
  engine through the common plugin (`plugin/.codex-plugin`, `NexusWindows.exe --mcp --agent codex`) and
  `--register codex`; the npm package stays frozen at 3.7.4 and is no longer updated (it is not marked deprecated
  on npm). An older `npx -y nexus-windows-codex` declaration is still recognised and replaced by `--register codex`.
- Node.js from the test and release workflows, and the npm ecosystem from Dependabot. `test.ps1` is now
  `dotnet test` alone, with no Node.js anywhere.
- The `mcp-name` marker of the Codex README, left from the npm entry that no longer publishes it.
- The VSTest packages of the test project (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`): xunit.v3 runs
  natively on Microsoft.Testing.Platform, the runner global.json already selects.

### Changed
- Releases ship the engine compiled ahead of time (Native AOT): `engine\NexusWindows.exe` is one 14 MB executable
  instead of the 78 MB self-contained engine in 193 files, and it answers `initialize` in about 50 ms instead of
  125 ms; the x64 package drops from 38 MB to 7 MB. `commun/package.ps1` refuses an engine that still carries
  `NexusWindows.dll`, its `.deps.json` or `.runtimeconfig.json`. Installed by `get.ps1`, it passes `test.ps1 -Full`,
  the live capture and DevTools title probes on test windows and the three-profile WPF test.
- `test.ps1 -Engine <NexusWindows.exe>` (`NEXUS_TEST_ENGINE`) runs the process tests against a given engine, such as
  the Native AOT engine of a package or of an installation, instead of the one built for the tests.
- The Claude Desktop extensions (`.mcpb`) are packed by `commun/package.ps1` itself, a ZIP of the manifest, the icon
  and the engine as before, after checking the manifest's required fields and entry point, instead of
  `npx @anthropic-ai/mcpb pack`: no Node.js or npm is left in the build or release.
- The DOM scripts the engine injects into Chromium pages (deep focus, select mutation) are executed by an embedded
  ECMAScript engine (Jint) inside xUnit instead of `node --test`, which was skipped in silence where Node.js was
  absent, the CI included.
- xunit.v3 4.0.2.
- The engine's Win32 calls are source-generated (`LibraryImport`, 265 of 269) instead of marshalled at run time,
  `StringBuilder` buffers included (character arrays now); the four remaining `DllImport` pass a structure that
  carries a delegate or an inline string (window class registration, process snapshot).
  The packaged app activation manager is a source-generated COM interface (`GeneratedComInterface`) instead of a
  runtime callable wrapper, checked against the real activation manager by an xUnit test.
- Every project builds under one analysis policy (`Directory.Build.props`): the .NET 10 recommended rules, code style
  enforced in the build and warnings as errors, with a shared `.editorconfig` that lists the rules left out and why.
  Its findings are fixed: culture-independent parsing and formatting of routine stamps, notification times and
  numbers, ordinal comparisons of window classes and arguments, cleanup results discarded explicitly, a fixture that
  no longer throws from `finally`, cached JSON options.
- The engine project is `NexusWindows.Engine` (`codex/native/NexusWindows.Engine.csproj`) instead of the old Codex
  profile's `NexusCodex.UIA`; installers and releases still publish it as `NexusWindows.exe`, so installed paths,
  running processes and the AI apps' declarations are unchanged. Its project and manifest comments are in English.
- The release workflow calls NexusSystem's shared development and promotion workflows at v1.6.54 (pinned by commit)
  instead of v1.6.40, with `mcp-registry` in place of the deprecated `mcp-package` input.
- The real-process checks of the shared emergency stop (stop file, guard, refusals) and foreground token (exclusion,
  deferral, release when the holder ends or dies) moved from the Node suites to xUnit
  (`SharedProtocolProcessTests`); the foreground token cases hold the PC's real lock and run with `test.ps1 -Full`.
- `Directory.Build.props` takes the user profile from .NET instead of `$(USERPROFILE)`, with no hard-coded backslash:
  Dependabot restores on Linux, where `USERPROFILE` is unset, so the build folder became `/.nexus` (denied) and its
  NuGet updates silently found nothing. Output folders on Windows are unchanged.
- The engine reaches the shell's automation objects (Explorer navigation, the Start menu's AppsFolder, the desktop
  launch broker) through a source-generated `IDispatch` interface (`ShellDispatch`) instead of the C# `dynamic`
  binder and runtime callable wrappers, and enumerates windows through an `UnmanagedCallersOnly` callback instead of
  a marshalled delegate (an exception in the callback stops the enumeration and is rethrown, as before). Both are
  trimming and Native AOT compatible; xUnit reads the real AppsFolder, shell windows and desktop broker.
- The engine's JSON is source-generated (`EngineJsonContext`, metadata mode) instead of reflection-based: its 165
  anonymous objects are named records (`JsonShapes.cs`) with the same property names, order and types, and every
  `JsonSerializer` call and `JsonArray` element goes through `EngineJson`, which keeps each caller's options (naming,
  encoder, indentation, case-insensitive reading). The serialized documents are unchanged.
- The last four runtime-marshalled Win32 calls (window class registration of the activity indicator and of the
  presence window, process snapshot) are blittable and source-generated: `UnmanagedCallersOnly` window procedures
  and an inline character buffer instead of a delegate and a `ByValTStr` string. `RuntimeReceipt` finds the engine's
  code file without `Assembly.Location`.
- The engine builds with `IsAotCompatible`: the trimming, single-file and Native AOT analyzers run in every build
  (warnings as errors) and report nothing. Measured on win-x64: the self-contained engine is 78.2 MB in 193 files
  and answers `initialize` and `tools/list` in about 125 ms; trimmed with ReadyToRun, 36 MB in 63 files and about
  160 ms; Native AOT, 13.5 MB in one executable and about 50 to 60 ms, with the MCP stdio, launcher, process and
  table tests passing against it.
- CodeQL runs from a workflow file (`.github/workflows/codeql.yml`, `actions` and `csharp`, default queries, actions
  pinned by commit) instead of the repository's default setup, so OpenSSF Scorecard credits the SAST check for
  commits pushed without pull requests.
- `get.ps1`, `commun/native-runtime.ps1` and the stable launcher accept a single-file Native AOT engine
  (`NexusWindows.exe` alone, checked against its hash) as well as the framework-dependent one, whose
  `NexusWindows.dll`, `.deps.json` and `.runtimeconfig.json` must now be recorded together (a partial set is refused).
  The README's Development section says what `test.ps1 -Full` must show before a stable promotion.
- The Claude and Antigravity READMEs name the server `nexus-windows`, its plugin name in the NexusSystem catalog and
  its MCP registry name, instead of `nexus-windows-claude` and `nexus-windows-antigravity`; the release file
  `nexus-windows-claude.mcpb` keeps its name.

## [3.16.28] - 2026-11-06

### Fixed
- A window whose UI Automation provider cannot describe its whole tree in one cached response is read level by level
  instead of failing. The « Signaler un problème » form of the Windows Feedback Hub (a WinUI 3 window hosting a
  WebView2) failed every `look` and `act`, image mode and image points included, with « Malformed Cacheresponse
  pTreeStructure String (missing closing parens) »; the whole form is now listed (fields, category, buttons) and
  its fields are set in the background. An element whose children still cannot be read keeps its place with the
  flag `unreadable`, and the look's summary points to the image and image points for that part.

## [3.16.27] - 2026-11-06

### Changed
- A capture stays lossless WebP up to 3 MB instead of 500 KB (shared Nexus image rule of 2026-11-06): measured the
  same day, Claude, Codex and Antigravity took every image up to 6.8 MB, through their own image viewer and through
  an MCP tool result, and read 16 small codes per image almost without error. The heaviest real screen measured
  (a photo wallpaper at 2000×1125) weighs 1.76 MB lossless, so screens are no longer sent lossy. Above 3 MB the
  fallback of 3.16.26 still applies (2 then 3 low bits dropped, then JPEG at the same size).

## [3.16.26] - 2026-11-06

The three editions follow the shared Nexus image rule updated on 2026-11-06 for a screenshot over 500 KB.

### Changed
- A capture over 500 KB goes through lossless WebP with 2, then 3 low bits per colour dropped (never more), then JPEG
  at quality 82, 72 or 60, all at the same pixel size; the image is made smaller only when none fits. Before, it
  dropped 2 bits and then shrank the image. Measured offline with Windows OCR on real screens: a photo wallpaper
  2560×1440 was sent at 1228×690 with 2 % of its words still readable, now at 2000×1125 in JPEG 82 (152 KB) with 69 %.
  Screens that fit 500 KB are unchanged (lossless, or 2 bits dropped).
- A JPEG capture is sent as `image/jpeg` with a `.jpg` file; an exported capture (`output_path`) takes the extension
  of the format actually written.

## [3.16.25] - 2026-11-05

The limits left by 3.16.24 on Chrome, fixed and measured on the shared bench (family « chrome », the evening's real
gestures, three profiles).

### Fixed
- A click in a field of a Chromium page in the background gives it the focus: the page publishes its focus change
  only at an accessibility request, so the field read « not focused » (« Focus without activation not read back »).
  The keys that follow the click in the same act go to that field.
- Alt shortcuts (alt+1, alt+n…) reach a Chromium window in the background, as system key messages with the Alt
  context bit under the simulated activation. Alt+Tab, Esc, Space and F4, and the Windows key, stay with Windows.
- A dialog that a click in Chrome opens and that activates itself (the Windows Open dialog of a file field) gives the
  user's foreground back at once: 16 ms on the bench instead of 1.3 s.
- Enter aimed at the address bar right after a set goes through: the field takes the focus first, in the background.
- The file name then « Ouvrir » in one act: a batch whose every step names a control with its own window handle is no
  longer refused because the dialog's file list refreshed.
- A control aimed as a button also finds a split button (the Open dialog's « Ouvrir »).
- A click on a page control after which nothing shows reveals the covered page once and reads it again (never a
  second click): an effect the hidden page did not publish is seen.

## [3.16.24] - 2026-11-05

Six failures met while removing an extension in chrome://extensions and changing the image of a Chrome Web
Store listing (pages that NexusBrowser cannot drive), reproduced on a Chrome of its own (shared bench, family
« chrome ») and fixed at their cause.

### Fixed
- A page loaded in a Chrome or Edge window covered by the user's windows is readable in the background: the window,
  when no pixel of it is visible, goes through a minimize and a restore without activation, its animation off, and
  stays where it was, maximized or not (« publication: no-document » until a pass in front). Chrome may activate
  itself on the restore while the user has been idle a long time: the foreground is given back at once. Browsers
  only, never an app or a dialog.
- Text reaches the « Nom du fichier » of a Windows Open dialog in the background, through its own Edit: typing on the
  combo box was refused (« needs a native Edit »), and on its field (« this part of the combo box has no action »)
  because the field, read without a place on screen, was first scrolled into view.
- Keys in separate steps (alt+n, ctrl+a, ctrl+v) go on like one key sequence: the batch stopped after the first,
  « sent-unconfirmed ». A key not delivered still stops it.
- Enter typed in a browser's address bar is no longer taken for a click on the page's outward button (« Envoyer pour
  examen »): a key reaches one surface, the browser's toolbar or one page.
- A click on a web page's control with foreground allowed is a real click: it went through UI Automation Invoke,
  which some pages ignore, even with foreground:true. In the background, a click after which nothing changes in the
  page or the app within 1.2 s says so, with the way to click for real.
- Indices stay usable from one act to the next (an act with then="none" made the next one refuse « This index was not
  displayed in the previous look »), and a page that changes its title no longer gives new indices to the window and
  its page, nor refuses the next act (« Interface structure changed »).
- A control right under a window with a window handle of its own (the Open dialog's file name, its Ouvrir button) is
  checked on itself, not on the whole window: its file list refreshing refused the typing.
- Repeated controls of a flat list (chrome://extensions: every card's « Supprimer », « Détails », switch) carry the
  label of their row, shown by look and part of their identity: an index meant for one extension can no longer reach
  the neighbouring one when the page re-binds its cards. « Supprimer (NexusBrowser) » names that very control.

## [3.16.23] - 2026-11-05

### Added
- A key an app refuses in the background goes by the real keyboard in a brief foreground lease, without asking:
  only while the user is not typing or moving the mouse, his window given back at once (measured 0.2 to 0.7 s).
- Editing keys (Backspace, Delete, Home, End, arrows, Ctrl+A, C, V, X, Y, Z) leave the background in a Chromium
  app: its editor does not apply them while its window is inactive (Codex, measured). Command keys (Enter, Ctrl+K)
  still go in the background.

### Fixed
- Every first simulated activation of a process waits for a quiet moment again: Codex running for an hour still came
  in front for 17 ms (3.16.20 had dropped the wait for processes older than a minute).
- A key aimed at an unfocused Chromium field no longer tries a background focus that is never allowed: with
  foreground:true it was refused inside the foreground lease, after the window had been brought in front.

## [3.16.22] - 2026-11-05

### Fixed
- Replacing text in a Chromium field (type with replace:true) empties it by its UIA value, then types: Codex ignores
  posted keys, so Ctrl+A then Delete left its text and the replacement never started.
- A value postcondition on an editable field showing its placeholder as its value (a cleared Codex field) holds for
  an empty value; a label whose text is its own name keeps its exact comparison.

## [3.16.21] - 2026-11-05

### Fixed
- Text reaches Antigravity's message field in the background: a contenteditable with role combobox and a text pattern
  is a text target (it was refused, "needs a native Edit control"; a <select> still is not).
- An app launched by its own shortcut (Antigravity) shows its windows: the launch found no window and a window
  maximized across both screens was left so. The shortcut keeps its own arguments.

## [3.16.20] - 2026-11-05

The user keeps working while an agent works: asking « OK » of Codex and Antigravity hidden in the notification area
took 64 s and 14 calls; Codex now takes three calls and about 2 s, with no foreground taken.

### Fixed
- Text in a Chromium app (Codex, Claude, Antigravity, Chrome) is no longer stopped by the user's keyboard or mouse in
  another window: only bringing that window in front stops it, or the user's first input when it already was.
  Messages to a window that is not in front no longer wait for a quiet moment either, except a process's first
  simulated activation in its first minute, the only one that can take the foreground.
- An empty field showing its placeholder as its value (Codex's « Travaillez avec Codex ») counts as empty: text
  waited its whole 170 s budget for « placeholder + text », the real cause of the 53 s for 8 characters.
- A field that shows no change for 5 s stops the text at once instead of at the end of the 170 s budget.
- An app's window hidden in the notification area is brought back behind the user's windows, at its own place and
  without activation, when it is named (it was « No window matches »); an app that destroyed its window (Antigravity)
  is reported as running without a window, to be launched.
- A reused window that comes back maximized across several screens (Antigravity, 5138 px) is put back at its place.
- Two controls with the same name, only one on screen, resolve to the visible one.
- A narrowed look (query, within) keeps the indices shown by the looks before it.
- foreground on a step allows its physical fallback, like foreground on the batch; it was ignored without a word.

### Changed
- Message text goes in packets of 64 characters (was 8), each still read back before the next.
- A step sent without a postcondition no longer ends a one-off batch when the next step names its own target; the
  batch then reports unverified. Routines keep stopping.
- A key aimed at a Chromium field that does not hold the focus gives it the focus in the background first.
- look query accepts « A|B ».

## [3.16.19] - 2026-11-05

### Fixed
- Launching an app by its name or path without arguments goes through the user's own Start menu shortcut when that is
  the one way they start it with arguments, as a click on it would: Antigravity keeps its `--remote-debugging-port`
  for NexusKeypad. A plain shortcut, or several different ones (browser profiles), keeps the bare executable.

## [3.16.18] - 2026-11-04

### Fixed
- `type` without `replace` into an empty single-line field that completes what is typed (Chrome's address bar in a
  new window) no longer stops at "8/20" with "Interaction budget expired": the inline suggestion shown after the typed
  characters is tolerated, as it already was with `replace:true`. Appending to a field that holds text keeps the exact
  read back.
- Typed text is judged on the field's value read back, not on the count of acknowledged characters: when the wait
  stops but the field shows the whole text (a suggestion after it tolerated), the step succeeds and the batch's next
  step (Enter) is sent; otherwise the step stays unknown and says what the field showed.
- The foreground lease (`act(foreground=true)`) and the batch's pause boundary last 30 s plus 0.75 s for each
  character of the batch's `type` and `set` text, at most the 170 s text budget, instead of a fixed 30 s.

## [3.16.17] - 2026-11-04

### Changed
- The product name is written NexusWindows, without a space, in the plugin README title, source comments and the
  offline OCR self-test phrase ("NexusWindows OCR 2026"; the check still reads "OCR 2026" and its position).

## [3.16.16] - 2026-11-04

### Fixed
- A target inside a modal box aimed at from its owner window is acted on even when the box runs in another process of
  the same application: Chrome shows its "select the extension folder" box from its file-dialog utility process, and
  the step was refused with "Target or its window is disabled". The box must still be owned by the window, visible,
  enabled and run by the same executable; another application's window is never used.
- Target names match whether they are written with an ordinary space or a no-break space (U+00A0, U+202F), on both
  sides, in `act` targets and `look` queries: Chrome's French "Dossier :" field was not found when typed as shown.

## [3.16.15] - 2026-11-04

### Changed
- Display name written NexusWindows, without a space, like the repository and the NexusSystem catalog.

## [3.16.14] - 2026-11-04

### Fixed
- The Steam startup self-check no longer races its helper child: the child writes its report aside, closes it, then
  renames it, so the engine never reads a partial report or deletes it while the child still holds it (CI failure
  "being used by another process").

## [3.16.13] - 2026-11-04

### Fixed
- A `key` step without target is no longer refused with "Keyboard focus is ambiguous" right after a `set` or `type` of
  a field: when several elements report keyboard focus (Chrome's address bar and its page), the key goes to the field
  the batch just set, typed or clicked, if it is one of them. Any other ambiguity is still refused.
- `type` no longer appends silently: a verified step says "Text appended after the field's existing text" when the
  field already held text, and `replace:true` on a `type` step replaces the whole field, like `set` but with real
  keystrokes, on every route (Chromium simulated text and DevTools, Win32 edits, UI Automation, physical fallback);
  its postcondition is then the typed text. Without it, `type` keeps its insertion at the end (rich editors,
  documents). Typing `chrome://extensions/` into Chrome's address bar had given `chrome://extensionschrome//extensions/`
  with nothing said.
- `type` with `replace:true` into a single-line field no longer stalls on an inline suggestion shown after the typed
  characters (Chrome's address bar): the typed prefix followed by the suggestion counts as typed, and a suggestion left
  after the text is reported. A 20-character URL had stopped at 8/20 when the 30 s foreground budget ran out.
- A target inside a modal dialog listed under its owner window is routed to the dialog's own window even when the owner
  has other enabled popups first (Chrome's « Sélectionner le répertoire de l'extension » was refused, "Target or its
  window is disabled"). The dialog must still be visible, enabled, owned by that window and in the same process.

## [3.16.12] - 2026-11-04

### Changed
- Product icon now shows the julienpiron.fr medallion on a transparent background at every size (no dark square), with the knot badge at the bottom of the ring kept whole.
- Same `.gitattributes` as every Nexus repository (2026-11-04): LF in Git and on disk, CRLF only for `.cmd`/`.bat`; files stored with CRLF were renormalized once.

## [3.16.11] - 2026-11-04

### Fixed
- Annotated `look` images no longer fail with a Number/Null error for UI Automation controls without their own native
  window, including Unreal Editor. Their annotation scope uses the existing numeric root-scope contract; controls
  with their own window keep their exact scope and the foreign-window guard.

## [3.16.10] - 2026-11-03

### Fixed
- `logs(errors_only=true)` no longer fills up with gestures that were simply sent without an `expect`: an `act` batch
  that ran every gesture, all succeeded but the last, and ended with that plain send is logged `ok`. A batch stopped
  before its later gestures, an earlier failure, a paused routine or a send whose outcome is truly unknown stays a
  failure, and the answer itself still says `unverified`. Records written before this version are left as they are.

## [3.16.9] - 2026-11-03

### Fixed
- Diagnostic logs also keep the engine's own fixed reasons for unverified, refused and stale gestures (no postcondition
  supplied, postcondition not observed, changed control or window identity, off-screen or disabled target, read-only
  field, password control...), so a failure says why. Only the fixed prefix is kept, never the text after it.
- The .NET test harness isolates native profile state and the shared journal in its temporary test home. Child MCP
  servers previously inherited only the locks/receipt override, so diagnostic and deliberate-refusal tests appended
  synthetic failures to the real user's logs. Existing history is left intact.

## [3.16.8] - 2026-11-03

### Fixed
- The shared plugin and Antigravity guides now teach the current observation/selector/expect contract first,
  reuse the fresh state returned by an action, and batch verified steps. Removed obsolete claims that Chromium
  file pickers always require physical input and that password fields can be filled.
- Diagnostic logs retain closed, non-sensitive categories for stale observations, changed interfaces, invalid
  postconditions and unavailable background input, plus fixed result statuses, instead of hiding every cause behind
  an exception type. Unrecognized error text, typed content and authorization values remain excluded.
- The launcher ownership test waits for its own child process to appear instead of assuming startup within 500 ms,
  and always closes its launcher on failure. The startup race could otherwise fail the suite on a busy workstation.

## [3.16.7] - 2026-11-03

### Fixed
- The skills' links to the operation-approval section of the MCP cookbook point to GitHub instead of a relative path:
  an installed skill (Antigravity plugin folder, Codex skill folder) is copied outside the repository, where the
  relative link led nowhere (the Antigravity one went one level above the repository even there).

## [3.16.6] - 2026-11-03

### Added
- Antigravity Marketplace bundle: `plugin/antigravity` passes `agy plugin validate --strict` as a self-contained
  plugin. Its `mcp_config.json` starts `scripts/start.cmd` from `${PLUGIN_ROOT}`, which runs the installed engine
  (`%USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe`) or says on stderr how to install it. A `README.md` gives the
  Marketplace detail page, and the skill tells the agent how to install a missing engine from the latest release
  (`get.ps1` checked against `SHA256SUMS.txt`). NexusSystem installs keep writing their own declaration.
- Benchmark results: NexusWindows 3.16.5 and Cua Driver 0.38.0 on the same Windows background tasks, with method,
  per-task table and raw data (`docs/benchmarks/2026-11-03-cua-driver`).

### Fixed
- Garde-fous : retrait du blocage dur de la fenêtre de Codex pour les trois profils (`fenetre_autorisation_codex` supprimé des listes actives). Claude, Antigravity et Codex peuvent interagir librement avec la fenêtre de Codex / ChatGPT.

## [3.16.5] - 2026-11-02

### Fixed
- A direct semantic action on a stable control no longer fails because another part of the window changes (for
  example, a chat updating beside the project sidebar). The observed runtime identity, complete ancestry, local
  command context and application identity are revalidated before input. Replaced or ambiguous controls, changed
  local values, selection and modals still refuse. Pixel/OCR actions, keyboard commands, batches and routines keep
  their whole-window structure check.

## [3.16.4] - 2026-11-02

### Fixed
- `act(foreground=true)` on a Chromium window looked at in the background (Chrome behind other windows or minimized)
  is no longer refused every time with "Interface structure changed since look": the structure is compared with the
  look before the window is brought forward, since Chromium then publishes its page content (a larger tree, not a
  changed interface); the batch starts from a fresh inspection.

## [3.16.3] - 2026-11-02

### Fixed
- The anti-repeat guard of `act` is back, for the three profiles. The Antigravity engine had it since 16/10 (Gemini
  had resent the same batch six times); it went with the Python engines in 3.9.0, and since 3.13.0 an `act` without a
  prior look observes first, so a blind resend went through. A batch strictly identical to one already sent to the
  same window is refused, nothing sent, when that window had no `look` in between and has not changed since that
  batch (its elements, values, states and their place in the window; its pixels when its tree is too poor). A changed
  window (next page, new value) lets the same batch through. `repeat=true` repeats on purpose a batch that was
  verified (✓), never one that ended with an effect not seen (~) or a failure (✗). The refusal says what to do: look,
  then send only the steps still needed, or adapt the batch.
- Installing or updating removes the earlier engine versions (`native\<sha-256>`), the launchers set aside
  (`NexusWindows.exe.old-*`), interrupted installation folders, and the disposable browser profiles of
  `launch(devtools=true)` whose browser has closed. The installed version, every version a running session executes
  and every version a client or daemon declaration still names stay; a folder still in use is never half removed.
  On this PC 31 versions (433 MB) had piled up since 30/10.

## [3.16.2] - 2026-11-02

### Fixed
- The Claude Code and Codex guide shows what a step of `act` looks like (`{"action": "click", "target": "..."}`),
  with a complete example call; it listed the step names without ever giving their shape.

## [3.16.1] - 2026-11-01

### Fixed
- `launch` never waits on a window that Windows opens instead of the application, and never leaves one on the user's
  desktop; it answers with a refusal that says why (the three profiles, measured before and after):
  - a document whose type has no associated application is refused before anything is sent (it waited for a window
    while Windows' "choose an application" window stayed open: > 40 s, now 1.7 s);
  - an address whose scheme no application handles: the "choose an application" window that Windows opens is closed
    and the launch refused (> 40 s, now 1.9 s);
  - an error box of Explorer's titled with the target ("Windows cannot find..."): refused at once, quoting the box,
    which is closed;
  - a file named `.exe` that is not a Windows program, which Windows fails silently: refused before anything is sent
    (18 s with an unknown outcome, now 0.1 s);
  - when Windows still awaits a decision in another window after 6.18 s (administrator consent, SmartScreen), the
    shared foreground token is released and the launch reported as dispatched once with an unknown outcome.
  An ordinary launch is unchanged (3.6 s with the window attributed and the foreground kept).

## [3.16.0] - 2026-11-01

### Changed
- A step that only the real mouse or keyboard can do in this window is refused the same way for the three profiles:
  `needsForeground: true` and a message starting "Needs the foreground", which says to ask the user's agreement and
  then repeat the step with `foreground:true`. On the common banc in the background, every such refusal (WPF raw click,
  WPF keys, WPF context menu, WinForms and WPF double click, desktop drag and drop) now says so; with the foreground
  granted, each of these gestures succeeds.

## [3.15.1] - 2026-11-01

### Fixed
- A shortcut sent in the background to a window where nothing has the keyboard focus (a window never activated) goes
  to the window itself instead of being refused because "focus cannot be verified" (Ctrl+K on the Win32 and WinForms
  labs).
- A WPF menu is opened in the background by UI Automation, by its names, as WinForms menus already were, instead of
  "No Win32 menu bar".
- `launch` no longer hangs on a program or folder that only exists in a packaged app's virtualized AppData (the engine
  started by Claude Desktop, an MSIX app, sees its package's private copy of `%LOCALAPPDATA%`). Explorer, which starts
  user applications, did not see that path: it showed a modal "Windows cannot find" box on the user's desktop and its
  synchronous `ShellExecute` never returned, holding the shared foreground token, so the other two AIs got "Foreground
  token unavailable" and the next call of the same client waited too. Explorer now receives the file system's backing
  path, and the launched window is recognized by that path. On the common banc, the covered launch goes from 0/3
  (120 s timeout) to 3/3 in about 1.9 s for the three profiles, and the long page no longer waits 120 s behind it.

## [3.15.0] - 2026-11-01

### Added
- Drag and drop in the background in a Chromium or Electron page opened with a DevTools port, for the three profiles:
  the mouse is pressed, moved and released through DevTools, and an HTML5 drag (`draggable`) is intercepted and
  dropped by `Input.dispatchDragEvent` instead of opening the Windows drag loop, which follows the real mouse. On the
  common banc's new drag-and-drop task, Edge and Electron go from refused to the exact drop, with no intrusion.
  In desktop applications (Win32, WinForms, WPF) a drag is never posted: the application may start the Windows drag
  loop (OLE), which follows the real mouse and would drop under the user's cursor. It stays refused in the background
  and takes the real mouse only with `foreground:true`.

## [3.14.0] - 2026-11-01

### Changed
- The three profiles behave the same way wherever no client requires otherwise, each time with the better of the
  former behaviors (Julien's decision of 01/11; the behavior test compares these defaults too):
  - an `act` without a prior look observes the named window first, Codex included; an observation id stays optional
    and, when given, designates the window and must still be current;
  - element indices stay the same from one look to the next for the same element (Claude's numbering);
  - `look` lists 150 lines by default (up to 2000 on request, the rest summarized with its regions), adds an image
    when the tree is too poor, and numbers the unnamed controls on images (`marks="auto"`); `mode="text"` is the tree
    for the three profiles, `show="text"` the document text;
  - `act` and `launch` return the updated window in the same answer by default (`then="auto"`, `then="none"` to skip);
  - a window moved since its image keeps its image usable for points and `region` (only a resize asks for a new look);
    `region` takes the image id optionally, and a point carrying the region's own id is read in its pixels;
  - text postconditions compare with spaces normalized (line breaks, non-breaking spaces), `includes` ignoring case;
  - French and English key names and modifiers (`entrée`, `échap`, `ctl`, `maj`…) are accepted by the three profiles
    and made canonical before the guards read them;
  - a simulated Enter in the MCP server always needs its text submission scope (send and agreement checks);
  - `remember` saves a routine unless `staticUI:false`, and `remember` with no steps forgets it;
  - `windows` has one output schema (Codex's fields and the window details) for the three profiles.

## [3.13.0] - 2026-11-01

### Changed
- Typing into a modern UI Automation field (WPF, UWP/WinUI, WinForms rich controls) appends in the background for the
  three profiles: the current value is read in the action worker and extended by UIA `SetValue`, as Claude already
  did. Codex used to type it with brief foreground input (`physical:native`). A test runs the same `type` and `click`
  on the same WPF lab window for the three profiles and requires the same technique and result.
- Antigravity's `type` no longer rewrites the whole field with the value seen at the last look plus the new text: it
  appends like the other profiles, from the value read at the moment of the action (a change made since the look is
  no longer overwritten).
- A postcondition on a radio button's `checked` reads its selection, and a `value` on a text or a label reads its text,
  for the three profiles (Claude only before; Codex and Antigravity left such a step unverified).
- `windows` gives each window's process, framework (Win32, WPF, Chromium, UWP), size and state (minimized, maximized,
  foreground, hidden, taskbar or desktop surface) for the three profiles (Claude only before).
- `act(then=…, settle_ms=…)` returns the updated window in the same answer for the three profiles. Claude keeps
  `then="auto"` by default; Codex and Antigravity get it on request (`then="none"` by default, answers unchanged).
- Typing one line into a Chromium field or rich editor (Chrome, Edge, Electron) takes Claude's DOM-focus text route
  for the three profiles, read back packet by packet. At the banc, Codex and Antigravity reported a false success on
  the rich editor of Edge and Electron (the page received nothing); they now write it, like Claude. Line breaks take
  it too for the three profiles, each Enter checked against the send and agreement safeguards.
- `set` on a Chromium field writes it by UI Automation `SetValue` for the three profiles: Claude's simulated typing
  failed there at the banc (0/3) where the other two profiles succeeded.
- One set of guards for the three profiles (Julien's decisions of 01/11; the behavior test now compares them too):
  - a password field is refused to the three (Antigravity could write into one);
  - the real mouse and keyboard are used only with `foreground:true`, Codex included (it took them by default);
  - the Windows panels (`"start"`, `"quick settings"`, `"notifications"`) and one foreground lease for a whole
    `act` with `foreground:true` are open to the three (Claude only before);
  - `launch` takes Claude's route for the three: Start menu names, any URI through its Windows association, Store
    apps, documents and folders proven open, `devtools` on an isolated profile, Steam DevTools lease, `then`/`wait_s`
    (`then="none"` by default for Codex and Antigravity); Codex and Antigravity opened only executables, paths, app
    ids and `ms-settings:`;
  - a step whose `{selector, exists}` postcondition already holds answers "=" without sending anything, for the three
    (Codex and Antigravity refused it as vague);
  - without a named or bound window, the three refuse (Claude acted on the foreground window);
  - the hard blocks are the union of the three lists for each profile: secure desktop, Windows credentials window,
    password managers and Codex's own approval window;
  - `look(window="screen")` captures the whole screen for Codex too;
  - an `act` without a prior look observes the named window first for Antigravity as for Claude; Codex's contract
    still needs the look's observation id.
- Chromium text (Chrome, Edge, Electron) may take up to 170 s for the three profiles, packet by packet, each packet
  still checked (focus, presence, STOP, client cancellation); Codex and Antigravity stopped a long text at 9 s.

### Fixed
- Agents acting at the same time slowed each other down: a `type` on the WPF lab took 2.4 s alone, 10 to 11.5 s with
  three agents on three windows. The cause is in Windows, not in a NexusWindows lock: simultaneous UI Automation tree
  reads of different windows are slower than the same reads in turn (0.45 s alone, 1.9 s each for three, also with
  clients outside NexusWindows). Full tree reads now take turns across the agents (a file lock in `.nexus`, bounded at
  4.854 s, after which a read goes ahead anyway).
- A WPF window is read about a third faster (lab window: 1.1 s to 0.77 s): its MSAA state, which only tells a default
  button and costs a bridge per element, is read on the invokable elements only; the observed tree is identical.
- A text postcondition (`expect: "clic 1"`) that the window shows but its accessibility tree does not carry (a WPF
  TextBlock named by `AutomationProperties.Name`, a drawn label) is also looked for by OCR in a background capture of
  the window, before the gesture (a text already shown cannot verify it) and after. The click arrived but the step
  answered "Postcondition not observed". A text that must disappear (`gone`) is still judged on the tree.

## [3.12.0] - 2026-10-31

### Added
- `look(within=N, show="table")` reads a table: column headers, then one line per row (`max_elements` rows at most),
  through UI Automation `GridPattern`/`TablePattern` (Explorer Details view, WinForms ListView), or from the observed
  tree when the control has no grid (DataGridView: one row per row container; Task Manager: one cell per child).
- A window is held by one agent at a time during an `act`: a file lock per window in `.nexus\windows`, held for the
  whole batch like the foreground token and freed by Windows if its holder dies. Another agent waits up to 4.854 s,
  then gets ✗ "Window busy: codex (pid …, for … s)" with `retry_safe: true` and `outcome: "not_done"` (nothing sent).

### Changed
- A click at a point (`"x,y"`) on an interface that ignores posted mouse input (WPF, UWP/WinUI, Firefox) is the UI
  Automation gesture (Invoke, Toggle or SelectionItem) of the single enabled element under the point, in the
  background, instead of the brief foreground input; the read-back and the confirmation safeguards are unchanged.
  Several such elements under the point (a check box in a list item) keep the point.

### Fixed
- Codex source installer: the public catalog check accepts NexusSystem's `git-subdir` entry (this repository at a
  release tag) and verifies the copy Codex installed (version, manifest-declared MCP file and guide). It only knew the
  former in-catalog `local` source, so every check on a PC using the catalog failed.

## [3.11.0] - 2026-10-31

### Changed
- The three profiles serve the same tools and capabilities: Codex and Antigravity now also get `notifications`,
  `clipboard`, `logs`, `look(within=N)`, the skeleton list with named regions, compact listed elements and the taskbar
  and desktop as windows (by name and by id). A test fails if a tool or one of these capabilities is reserved to one AI.
- `clipboard` `write` borrows the clipboard instead of replacing it: the user's content (every memory format) is kept
  aside and given back on its own after 61.8 s, or at once with `action="restore"`; a copy made by the user meanwhile
  is kept, and a write is refused while the user's clipboard holds private content (password manager).

### Fixed
- `clipboard` `write` in 3.10.0 overwrote the user's copy for good.

## [3.10.0] - 2026-10-31

### Added
- Claude: `look(within=N)` lists only element N and its descendants. When a dense window's list is cut (chat apps,
  IDEs), the summary names its regions (`[N] list "Messages" (340)`), like agent-desktop's `--skeleton`/`--root`.
- Claude: `clipboard` tool. `read` (default) returns the copied text (security codes masked), the copied file paths
  and whether an image is there. Content that a password manager marked private (`ExcludeClipboardContentFromMonitorProcessing`,
  `CanIncludeInClipboardHistory` = 0) is never read. `write` replaces it with text and reads it back.

### Changed
- Claude: `look` no longer lists unnamed layout wrappers (pane/group/custom with no name, id, value or focus that hold
  other elements); the summary counts them, and `detail="full"` lists everything.
- Claude: listed elements are compact in the structured result, without default values (null, false, empty) or internal
  identities (`runtimeId`, `nativeWindow`; the ancestor chain becomes `parent`). Acts still resolve against the full
  observation. On the Claude desktop window: 150 elements in about 22,000 characters instead of about 60,000.
- Docs: profile READMEs point to this repository only (release badge, family table); the Codex README installs the
  native engine only, without the npm package or the removed `NexusWindows-Codex` plugin marketplace.
- Release: a push whose version is not released yet becomes the stable release right after its development build
  (same files); "Run workflow" still promotes by hand.
- Deferred experimental native freshness reconciliation until unsupported UIA properties provide reliable proof.
  The candidate and qualification work are archived outside the repository; this experimental work is not included in 3.9.4.

### Fixed
- Claude: `look` with the id that `windows` gives for the taskbar or the desktop was refused ("No window matches").

### Security
- CodeQL (GitHub default setup) and the OpenSSF Scorecard workflow run again on every push to main.

## [3.9.8] - 2026-10-31

### Fixed
- `act` on a web element above or below the visible part of a long page (Chrome Web Store dashboard, 31/10): a target
  shown by `look` as `[N]` is now scrolled into view (UI Automation `ScrollItem.ScrollIntoView`) before input, like a
  named target, and read back visible (1.618 s at most) before the gesture; `set` + `click` on it work in one `act`.
  Before, Claude's background `set` stopped with "The observed Chromium field identity changed" and a click was
  refused as off-screen.
- A filtered `look` (`query`, `max_elements`, `show="changes"`) no longer returns the whole accessibility tree and
  document text in its structured result (about 45,000 characters on a long page, which Claude Code shows the model
  next to any image): only the listed elements, with their `[N]`, and a one-line `summary`. The tree and document
  text come with `detail="full"` or `show="text"`; `show="image"` returns no element list.
- `show="changes"` compares the whole window with the previous look, even after a narrow `query`, and returns only the
  added or changed elements; the indices shown before stay usable.
- `scroll` on an element without a name or automation id (a web page's document) uses the center of its visible part
  instead of being refused for lack of a stable selector.
- The wheel on a Chromium window without a DevTools port (the user's own browser) scrolls the page through its UI
  Automation `ScrollPattern`, read back, instead of being refused.
- An image returned by `act(then="image")` or `look` stays usable for points after the 60-second observation renewal,
  as long as the window keeps its size (a resized window still refuses the point).

## [3.9.7] - 2026-10-31

### Added
- Development builds: every push to `main` checks one version everywhere, runs `test.ps1`, builds the same release
  files and publishes them, attested, as the pre-release `vX.Y.Z-dev.N` (NexusSystem's development channel); each
  published build is then installed from its release files in an isolated profile.
- `get.ps1` honours `NEXUS_RELEASE_TAG` (a stable `vX.Y.Z` or a development `vX.Y.Z-dev.N`) to install that release
  instead of the latest; its `SHA256SUMS.txt` still verifies everything.

### Changed
- A stable release is the promotion ("Run workflow") of a tested development build: the same files, unchanged,
  become `vX.Y.Z` with this changelog's section, then `server.json` goes to the official MCP registry. Pushing a
  version tag no longer releases anything.
- The release workflow calls the shared NexusSystem workflows (`product-dev-release`, `product-promote`), pinned by
  commit SHA. Provenance is now signed by them: `gh attestation verify <file> --repo pironjulien/NexusWindows
  --signer-repo pironjulien/NexusSystem`.

## [3.9.6] - 2026-10-31

### Changed
- `plugin/` is now the single source of the NexusWindows plugin for the three AI apps: Claude Code
  (`.claude-plugin`, `.mcp.json`), Codex (`.codex-plugin`, `.codex-mcp.json`), their shared guide (`skills/`) and
  icons (`assets/`), plus Antigravity's own plugin (`antigravity/`, formerly `agy/plugins/nexus-windows`), which
  still ships with the engine. The NexusSystem catalog points to this folder at the release tag instead of keeping
  its own copies. The engine is unchanged.

## [3.9.5] - 2026-10-30

### Added
- Public `get.ps1 -UpdateOnly` maintenance installs the engine alongside running sessions without registering,
  enabling or creating any client. Optional `-RefreshExistingProfiles` refreshes an already active Antigravity
  plugin's shipped files while preserving all configuration, disabled/custom declarations and unrelated assets.
- MCP discovery and initialization expose the actual process identity and assembly SHA-256. Atomic runtime
  receipts record each session's PID, exact process birth, agent, version, loaded executable and assembly hash,
  with idle/busy/stopped lifecycle. A saved receipt alone is not proof that an AI host loaded the engine.

### Fixed
- Public and source installers share installation exclusion, preventing concurrent launcher/manifest swaps.
  Existing MCP sessions continue with their current engine; new connections use the installed version.

## [3.9.4] - 2026-10-30

### Changed
- Clarified that an existing explicit end-to-end user request or approval covers the same operation's preparation
  and application confirmation steps, without repeated questions for fresh technical tokens. Exact token binding,
  single use and expiry remain unchanged; materially changed scope or publication mode requires a separate decision.
- Updated the three profile guides and skills to prefer discovered MCP schemas, fresh observations and modern
  equality postconditions. A shared cookbook records tested background file-dialog handling, explicit UTF-8 for
  custom stdio clients, and the distinction between optional Chromium warmup retries and a genuinely blank page.

### Fixed
- Multiline value replacements no longer inherit an unrelated publish/send button as their trigger. Physical multiline
  fallbacks recheck the bound field, its focus and current outward controls before every real Enter for all three agents.
- Classic editable combo boxes, including the common file picker, expose their live edit text as the combo value.
  Empty text also replaces a stale provider value, so a background write can be verified against the same control.
  Hidden Win32 control regressions cover file paths, clearing the field, selected options and synthetic edit input.
- Chrome tab structure checks ignore only the terminal memory-usage metric in French and English, including high
  memory and localized decimal values. Actual tab titles, group names, control identities and other controls remain
  part of the strict structure hash; title text that resembles a metric in the middle is preserved.
- Release-installation fixture now represents an installed Claude Code with its existing `.claude.json`, so the
  all-client check tests the same clients as installation. Published tags can be checked again without rebuilding
  or republishing their assets.

## [3.9.2] - 2026-10-30

### Fixed
- The public installer works in Windows PowerShell 5.1 started from PowerShell 7: its built-in module directory
  takes precedence over inherited Core modules, so checksum validation and file unblocking remain available.
  Existing custom module paths are preserved. A child-process regression checks the real bootstrap and hash helper.
- Workstation source setup preserves an explicit public `nexus-windows@nexus-plugins` choice, including disablement,
  rather than recreating a personal plugin. It checks the registered catalog and exact installed cache; missing or
  changed files remain a reported repair without rewriting plugin choices or custom MCP declarations.

### Added
- Release installation check on an isolated Windows profile, including checksum verification, client declarations,
  stable-launcher MCP startup and a second installation of the published package.

## [3.9.1] - 2026-10-30

### Added
- Claude Desktop extension for ARM64 PCs, `nexus-windows-claude-arm64.mcpb`, next to the x64 one in each release.

### Fixed
- MCP registry entry: description within the registry's 100-character limit; the registry publication can be rerun
  by hand for a published release.
- Installation is documented and tested only from the release files (get.ps1 checked against `SHA256SUMS.txt`, then
  run with `-File`); test PowerShell sources run as script files instead of encoded command lines.

## [3.9.0] - 2026-10-30

### Added
- Native release files for Windows x64 and ARM64: `NexusWindows-win-x64.zip` and `NexusWindows-win-arm64.zip`
  (self-contained engine, nothing else to install), `SHA256SUMS.txt` and a Sigstore build provenance attestation
  (`gh attestation verify <file> --repo pironjulien/NexusWindows`).
- `get.ps1`, attached to each release (run as a verified file with `-File`; `-Remove` to uninstall): installer and updater that picks the PC's
  architecture, checks the SHA-256 and declares NexusWindows to the clients present.
- Stable launcher `%USERPROFILE%\.nexus\nexus-windows\NexusWindows.exe`: every client declares this one path; it runs
  the engine version recorded in `installation.json` after checking its SHA-256, passes stdin, stdout and the exit
  code through, and is replaced safely while sessions run (they keep their version, the next one gets the new one).
- `NexusWindows.exe --register claude|codex|antigravity|all [--check] [--remove]`: declarations for Claude Code (or
  its nexus-windows plugin), Claude Desktop, Codex (`config.toml`) and Antigravity (plugin), replacing the Python
  installers; an entry of your own or a disabled one is never changed.
- Claude Desktop extension `nexus-windows-claude.mcpb` built on the native engine, published to the MCP registry as
  `io.github.pironjulien/nexus-windows`.
- xUnit test suite (`tests/`, `dotnet test`), and secret (gitleaks) and workflow (zizmor) checks in the CI.

### Changed
- The native engine is the only engine: `test.ps1` and the CI run `dotnet test` and the Codex adapter's
  `node --test`; the engine's `--*-selftest` options became xUnit tests.

### Removed
- The Python engines and their tooling (Claude `src/`, Antigravity `client/`, shared `garde_fous.py`, pyproject,
  uv.lock, Python tests, bench and lab) and the uv-based setup scripts. Earlier PyPI packages stay available but are
  no longer updated.

## [3.8.0] - 2026-10-30

### Changed
- One repository for the three profiles (`claude/`, `codex/`, `agy/`) and their shared policy (`commun/`), replacing
  NexusWindows-Claude, NexusWindows-Codex and NexusWindows-Antigravity. Installation goes through NexusSystem.
- The separate PyPI, MCP registry and directory listings (`glama.json`, `server.json`) are no longer published from
  here; earlier packages stay available.

### Added
- One common C# (.NET 10) engine, `NexusWindows.exe` (`codex/native/`), serving the three profiles as MCP stdio
  servers; installed as an immutable version under `%USERPROFILE%\.nexus\nexus-windows\native\<hash>`, outside
  MSIX-virtualized AppData and the Codex plugin cache. Running sessions keep their server until their host reloads it.
- Antigravity profile: persistent semantic routines with text parameters, inspection, deletion and cross-PC
  definition sync (authorizations never saved); window-targeted WGC capture with local Windows OCR; window
  restore, minimize, maximize, bottom, front, move and resize with native state readback.

### Fixed
- Shared log in `%USERPROFILE%\.nexus\journal\windows` instead of AppData: started by Claude Desktop (an MSIX app),
  the engine wrote into a private copy of AppData other tools could not see.
- Routines: a fixed expected text is no longer exported to the routine mirror; a routine received from another PC is
  reviewed before its first replay. The shared log no longer records open document or folder names, nor the value
  of an unknown key.
- Claude profile `launch` of a Settings page: the window is described by its content, as the inventory names it,
  instead of its ApplicationFrameHost frame, so a successful launch is no longer refused as "identity changed".
- Long Chromium text input without DevTools (Claude profile): 170 s per gesture again instead of 9 s, which stopped
  2,000 characters around 650; every chunk is still read back.
- MCP stdio: `notifications/cancelled` stops the running request at its next guard, like an emergency stop (no
  replay, unknown outcome after input); a batch ended by EOF is always processed in full.
- Clicks posted in the exact DPI context of the target; Chromium rich-text focus under exact identity.
- Antigravity profile: a read right after an input is recognised as a newer observation (the repeat guard ordered
  events with a clock that only moves every ~15 ms on Windows; it now uses an event counter).
- A UIA or Win32 input whose effect is not confirmed no longer triggers another technique or a physical click;
  repeated inputs require a newer observation of the same window; `expanded` and `focused` postconditions are checked.

[Unreleased]: https://github.com/pironjulien/NexusWindows/compare/v3.26.0...HEAD
[3.26.0]: https://github.com/pironjulien/NexusWindows/compare/v3.25.6...v3.26.0
[3.25.6]: https://github.com/pironjulien/NexusWindows/compare/v3.25.5...v3.25.6
[3.25.5]: https://github.com/pironjulien/NexusWindows/compare/v3.25.4...v3.25.5
[3.25.4]: https://github.com/pironjulien/NexusWindows/compare/v3.25.3...v3.25.4
[3.25.3]: https://github.com/pironjulien/NexusWindows/compare/v3.25.2...v3.25.3
[3.25.2]: https://github.com/pironjulien/NexusWindows/compare/v3.25.1...v3.25.2
[3.25.1]: https://github.com/pironjulien/NexusWindows/compare/v3.25.0...v3.25.1
[3.25.0]: https://github.com/pironjulien/NexusWindows/compare/v3.24.0...v3.25.0
[3.24.0]: https://github.com/pironjulien/NexusWindows/compare/v3.23.8...v3.24.0
[3.23.8]: https://github.com/pironjulien/NexusWindows/compare/v3.23.7...v3.23.8
[3.23.7]: https://github.com/pironjulien/NexusWindows/compare/v3.23.6...v3.23.7
[3.23.6]: https://github.com/pironjulien/NexusWindows/compare/v3.23.5...v3.23.6
[3.23.5]: https://github.com/pironjulien/NexusWindows/compare/v3.23.4...v3.23.5
[3.23.4]: https://github.com/pironjulien/NexusWindows/compare/v3.23.3...v3.23.4
[3.23.3]: https://github.com/pironjulien/NexusWindows/compare/v3.23.2...v3.23.3
[3.23.2]: https://github.com/pironjulien/NexusWindows/compare/v3.23.1...v3.23.2
[3.23.1]: https://github.com/pironjulien/NexusWindows/compare/v3.23.0...v3.23.1
[3.23.0]: https://github.com/pironjulien/NexusWindows/compare/v3.22.0...v3.23.0
[3.22.0]: https://github.com/pironjulien/NexusWindows/compare/v3.21.0...v3.22.0
[3.21.0]: https://github.com/pironjulien/NexusWindows/compare/v3.20.23...v3.21.0
[3.20.23]: https://github.com/pironjulien/NexusWindows/compare/v3.20.22...v3.20.23
[3.20.22]: https://github.com/pironjulien/NexusWindows/compare/v3.20.21...v3.20.22
[3.20.21]: https://github.com/pironjulien/NexusWindows/compare/v3.20.20...v3.20.21
[3.20.20]: https://github.com/pironjulien/NexusWindows/compare/v3.20.19...v3.20.20
[3.20.19]: https://github.com/pironjulien/NexusWindows/compare/v3.20.18...v3.20.19
[3.20.18]: https://github.com/pironjulien/NexusWindows/compare/v3.20.17...v3.20.18
[3.20.17]: https://github.com/pironjulien/NexusWindows/compare/v3.20.16...v3.20.17
[3.20.16]: https://github.com/pironjulien/NexusWindows/compare/v3.20.15...v3.20.16
[3.20.15]: https://github.com/pironjulien/NexusWindows/compare/v3.20.14...v3.20.15
[3.20.14]: https://github.com/pironjulien/NexusWindows/compare/v3.20.13...v3.20.14
[3.20.13]: https://github.com/pironjulien/NexusWindows/compare/v3.20.12...v3.20.13
[3.20.12]: https://github.com/pironjulien/NexusWindows/compare/v3.20.11...v3.20.12
[3.20.11]: https://github.com/pironjulien/NexusWindows/compare/v3.20.10...v3.20.11
[3.20.10]: https://github.com/pironjulien/NexusWindows/compare/v3.20.9...v3.20.10
[3.20.9]: https://github.com/pironjulien/NexusWindows/compare/v3.20.8...v3.20.9
[3.20.8]: https://github.com/pironjulien/NexusWindows/compare/v3.20.7...v3.20.8
[3.20.7]: https://github.com/pironjulien/NexusWindows/compare/v3.20.6...v3.20.7
[3.20.6]: https://github.com/pironjulien/NexusWindows/compare/v3.20.5...v3.20.6
[3.20.5]: https://github.com/pironjulien/NexusWindows/compare/v3.20.4...v3.20.5
[3.20.4]: https://github.com/pironjulien/NexusWindows/compare/v3.20.3...v3.20.4
[3.20.3]: https://github.com/pironjulien/NexusWindows/compare/v3.20.2...v3.20.3
[3.20.2]: https://github.com/pironjulien/NexusWindows/compare/v3.20.1...v3.20.2
[3.20.1]: https://github.com/pironjulien/NexusWindows/compare/v3.20.0...v3.20.1
[3.20.0]: https://github.com/pironjulien/NexusWindows/compare/v3.19.1...v3.20.0
[3.19.1]: https://github.com/pironjulien/NexusWindows/compare/v3.19.0...v3.19.1
[3.19.0]: https://github.com/pironjulien/NexusWindows/compare/v3.18.16...v3.19.0
[3.18.16]: https://github.com/pironjulien/NexusWindows/compare/v3.18.15...v3.18.16
[3.18.15]: https://github.com/pironjulien/NexusWindows/compare/v3.18.14...v3.18.15
[3.18.14]: https://github.com/pironjulien/NexusWindows/compare/v3.18.13...v3.18.14
[3.18.13]: https://github.com/pironjulien/NexusWindows/compare/v3.18.12...v3.18.13
[3.18.12]: https://github.com/pironjulien/NexusWindows/compare/v3.18.11...v3.18.12
[3.18.11]: https://github.com/pironjulien/NexusWindows/compare/v3.18.10...v3.18.11
[3.18.10]: https://github.com/pironjulien/NexusWindows/compare/v3.18.9...v3.18.10
[3.18.9]: https://github.com/pironjulien/NexusWindows/compare/v3.18.8...v3.18.9
[3.18.8]: https://github.com/pironjulien/NexusWindows/compare/v3.18.7...v3.18.8
[3.18.7]: https://github.com/pironjulien/NexusWindows/compare/v3.18.6...v3.18.7
[3.18.6]: https://github.com/pironjulien/NexusWindows/compare/v3.18.5...v3.18.6
[3.18.5]: https://github.com/pironjulien/NexusWindows/compare/v3.18.4...v3.18.5
[3.18.4]: https://github.com/pironjulien/NexusWindows/compare/v3.18.3...v3.18.4
[3.18.3]: https://github.com/pironjulien/NexusWindows/compare/v3.18.2...v3.18.3
[3.18.2]: https://github.com/pironjulien/NexusWindows/compare/v3.18.1...v3.18.2
[3.18.1]: https://github.com/pironjulien/NexusWindows/compare/v3.18.0...v3.18.1
[3.18.0]: https://github.com/pironjulien/NexusWindows/compare/v3.17.12...v3.18.0
[3.17.12]: https://github.com/pironjulien/NexusWindows/compare/v3.17.11...v3.17.12
[3.17.11]: https://github.com/pironjulien/NexusWindows/compare/v3.17.10...v3.17.11
[3.17.10]: https://github.com/pironjulien/NexusWindows/compare/v3.17.9...v3.17.10
[3.17.9]: https://github.com/pironjulien/NexusWindows/compare/v3.17.8...v3.17.9
[3.17.8]: https://github.com/pironjulien/NexusWindows/compare/v3.17.7...v3.17.8
[3.17.7]: https://github.com/pironjulien/NexusWindows/compare/v3.17.6...v3.17.7
[3.17.6]: https://github.com/pironjulien/NexusWindows/compare/v3.17.5...v3.17.6
[3.17.5]: https://github.com/pironjulien/NexusWindows/compare/v3.17.4...v3.17.5
[3.17.4]: https://github.com/pironjulien/NexusWindows/compare/v3.17.3...v3.17.4
[3.17.3]: https://github.com/pironjulien/NexusWindows/compare/v3.17.2...v3.17.3
[3.17.2]: https://github.com/pironjulien/NexusWindows/compare/v3.17.1...v3.17.2
[3.17.1]: https://github.com/pironjulien/NexusWindows/compare/v3.17.0...v3.17.1
[3.17.0]: https://github.com/pironjulien/NexusWindows/compare/v3.16.28...v3.17.0
[3.16.28]: https://github.com/pironjulien/NexusWindows/compare/v3.16.27...v3.16.28
[3.16.27]: https://github.com/pironjulien/NexusWindows/compare/v3.16.26...v3.16.27
[3.16.26]: https://github.com/pironjulien/NexusWindows/compare/v3.16.25...v3.16.26
[3.16.25]: https://github.com/pironjulien/NexusWindows/compare/v3.16.24...v3.16.25
[3.16.24]: https://github.com/pironjulien/NexusWindows/compare/174c7ccb50c7f0e34b85c4b6df8f7d6aa2b40b37...v3.16.24
[3.16.23]: https://github.com/pironjulien/NexusWindows/compare/v3.16.22...174c7ccb50c7f0e34b85c4b6df8f7d6aa2b40b37
[3.16.22]: https://github.com/pironjulien/NexusWindows/compare/v3.16.21...v3.16.22
[3.16.21]: https://github.com/pironjulien/NexusWindows/compare/v3.16.20...v3.16.21
[3.16.20]: https://github.com/pironjulien/NexusWindows/compare/v3.16.19...v3.16.20
[3.16.19]: https://github.com/pironjulien/NexusWindows/compare/v3.16.18...v3.16.19
[3.16.18]: https://github.com/pironjulien/NexusWindows/compare/v3.16.17...v3.16.18
[3.16.17]: https://github.com/pironjulien/NexusWindows/compare/v3.16.16...v3.16.17
[3.16.16]: https://github.com/pironjulien/NexusWindows/compare/v3.16.15...v3.16.16
[3.16.15]: https://github.com/pironjulien/NexusWindows/compare/v3.16.14...v3.16.15
[3.16.14]: https://github.com/pironjulien/NexusWindows/compare/v3.16.13...v3.16.14
[3.16.13]: https://github.com/pironjulien/NexusWindows/compare/v3.16.12...v3.16.13
[3.16.12]: https://github.com/pironjulien/NexusWindows/compare/v3.16.11...v3.16.12
[3.16.11]: https://github.com/pironjulien/NexusWindows/compare/v3.16.10...v3.16.11
[3.16.10]: https://github.com/pironjulien/NexusWindows/compare/v3.16.9...v3.16.10
[3.16.9]: https://github.com/pironjulien/NexusWindows/compare/v3.16.8...v3.16.9
[3.16.8]: https://github.com/pironjulien/NexusWindows/compare/v3.16.7...v3.16.8
[3.16.7]: https://github.com/pironjulien/NexusWindows/compare/v3.16.6...v3.16.7
[3.16.6]: https://github.com/pironjulien/NexusWindows/compare/v3.16.5...v3.16.6
[3.16.5]: https://github.com/pironjulien/NexusWindows/compare/v3.16.4...v3.16.5
[3.16.4]: https://github.com/pironjulien/NexusWindows/compare/v3.16.3...v3.16.4
[3.16.3]: https://github.com/pironjulien/NexusWindows/compare/v3.16.2...v3.16.3
[3.16.2]: https://github.com/pironjulien/NexusWindows/compare/v3.16.1...v3.16.2
[3.16.1]: https://github.com/pironjulien/NexusWindows/compare/v3.16.0...v3.16.1
[3.16.0]: https://github.com/pironjulien/NexusWindows/compare/v3.15.1...v3.16.0
[3.15.1]: https://github.com/pironjulien/NexusWindows/compare/v3.15.0...v3.15.1
[3.15.0]: https://github.com/pironjulien/NexusWindows/compare/v3.14.0...v3.15.0
[3.14.0]: https://github.com/pironjulien/NexusWindows/compare/v3.13.0...v3.14.0
[3.13.0]: https://github.com/pironjulien/NexusWindows/compare/v3.12.0...v3.13.0
[3.12.0]: https://github.com/pironjulien/NexusWindows/compare/v3.11.0...v3.12.0
[3.11.0]: https://github.com/pironjulien/NexusWindows/compare/v3.10.0...v3.11.0
[3.10.0]: https://github.com/pironjulien/NexusWindows/compare/v3.9.8...v3.10.0
[3.9.8]: https://github.com/pironjulien/NexusWindows/compare/v3.9.7...v3.9.8
[3.9.7]: https://github.com/pironjulien/NexusWindows/compare/v3.9.6...v3.9.7
[3.9.6]: https://github.com/pironjulien/NexusWindows/compare/v3.9.5...v3.9.6
[3.9.5]: https://github.com/pironjulien/NexusWindows/compare/v3.9.4...v3.9.5
[3.9.4]: https://github.com/pironjulien/NexusWindows/compare/v3.9.2...v3.9.4
[3.9.2]: https://github.com/pironjulien/NexusWindows/compare/v3.9.1...v3.9.2
[3.9.1]: https://github.com/pironjulien/NexusWindows/compare/v3.9.0...v3.9.1
[3.9.0]: https://github.com/pironjulien/NexusWindows/compare/v3.8.0...v3.9.0
[3.8.0]: https://github.com/pironjulien/NexusWindows/releases/tag/v3.8.0
