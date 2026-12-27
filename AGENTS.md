# Development instructions

## Pitfalls

- One engine, three profiles (Claude, Codex, Antigravity): every tool and capability goes to all three, never behind a
  branch on the agent's name. `The_three_profiles_serve_the_same_tools_and_capabilities` compares the tool list and
  arguments only, not the behaviour inside a tool: search the diff for new comparisons with an agent's name before
  pushing.
- Any write into state shared with the user (clipboard, focus, foreground) is a loan returned automatically, and the
  user's newer action always wins: without clipboard history, an overwritten copy is lost for good. Test such changes
  only when the user's clipboard content no longer matters.
- Background gestures stay on native paths (UI Automation, simulated keyboard state for the app's thread, accessibility
  action at the target point). Forcing a CDP port on Chromium apps or running apps in a separate session or desktop
  were tried and rejected. CDP serves only a window that already has a debugging port, or one opened by
  `launch(devtools=true)`; the AI apps have none (the user's decision, 2026-12-16).
- Never send a second technique after a first one was sent for the same step (no double action).
- Bench results, sandboxes and VM leftovers are user files too: Recycle Bin only, as in the common profile (18/12/2026: a
  partial `bench/results` folder was deleted for good).
- Any new route that takes the foreground, the mouse or the keyboard, even briefly and as a fallback, needs Julien's
  agreement before it is published; the bench always counts it (14/12/2026: 3.20.2 read Edge pages in front unasked).
- The READMEs are the product's promise. Removing or rewriting code (an engine port, a dropped adapter) means checking
  every claim it backed, in all four READMEs and the cookbook: on 08/11/2026 ten promises (click proof, batch tally,
  scroll ranges, Codex dialog following...) were found lost since the 30/10 native port. Fix the code or the claim in
  the same change, with a test.
- Antigravity has no debugging port since NexusRelay 1.19.1: it restarts normally, and the relay and the keypad go
  through its sidecar; after a PC restart the sidecar comes back when Antigravity is started again
  (`selftest(to="antigravity")` checks it).

## Decisions

- The bench runs once before publishing a version that changes how the engine clicks, types or opens menus, and for no
  other version (guides, word lists) unless Julien asks (his decision of 22/12/2026, the exception to the common profile's
  « no benchmark without a request »). The shared bench (outside Git, linked at
  `commun\benchmarks\windows`; `RECETTES.md` lists the proven techniques and the state of each profile). It starts
  after 120 s without keyboard or mouse and stops at the user's first input; a foreground (intrusive) bench runs only
  while the user is away.
- The hand-off before the first simulated activation of a Chromium or Electron app is asked only when its window could
  really come in front (Julien's agreement of 26/12/2026, which narrows his rule of 14/12/2026: always asked). Payments,
  sendings and deletions keep their own agreement. The measured cases are in `commun/engine/LaunchRight.cs`.
- Declined, do not propose again: a COM driver for Word/Excel (they go through the UI or the docx/xlsx skills) and a
  visible agent cursor.
- Paint's new canvas (11.2609, WinUI) cannot be drawn on in the background: posted mouse and pointer messages did nothing on
  its window, its view, its content bridge and its two input windows (27/12/2026), and a synthetic pen moves the real cursor.
  The refusal and its advice (draw in a file, open it) stay; look again only when Paint or Windows changes that.
- The brief flash menus at the top left while an app is driven in the background are accepted; never move or rearrange
  real app windows to hide them (apps remember their position). Only the bench places its lab windows bottom right.
