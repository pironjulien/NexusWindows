# Development instructions

## Pitfalls

- One engine, three profiles (Claude, Codex, Antigravity): every tool and capability goes to all three, never behind an
  `Agent == "claude"` branch. `The_three_profiles_serve_the_same_tools_and_capabilities` fails when a profile misses a
  tool; search the diff for `Agent == "claude"` before pushing. About 57 older Claude-only branches remain from the
  former repositories: harmonize them when touching that code.
- Any write into state shared with the user (clipboard, focus, foreground) is a loan returned automatically, and the
  user's newer action always wins: without clipboard history, an overwritten copy is lost for good. Test such changes
  only when the user's clipboard content no longer matters.
- Background gestures stay on native paths (UI Automation, simulated keyboard state for the app's thread, accessibility
  action at the target point). Forcing a CDP port on Chromium apps or running apps in a separate session or desktop
  were tried and rejected; CDP is only for the AI apps' already-open ports, when the native path would risk the account.
- Never send a second technique after a first one was sent for the same step (no double action).
- Deleting a file or folder on the PC (bench results, sandboxes, VM leftovers, copies) always goes to the Recycle Bin:
  `[Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory` / `DeleteFile` with `SendToRecycleBin`, absolute paths
  checked first; never `Remove-Item`, `rm` or `rmdir` (18/12/2026: a partial `bench/results` folder was deleted for
  good during a long bench session). Emptying the bin or a permanent delete needs Julien's explicit request.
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

- Every improvement goes through the shared bench (outside Git, linked at `commun\benchmarks\windows`; `RECETTES.md`
  lists the proven techniques and the state of each profile). The bench starts after 120 s without keyboard or mouse
  and stops at the user's first input; a foreground (intrusive) bench runs only while the user is away.
- Declined, do not propose again: a COM driver for Word/Excel (they go through the UI or the docx/xlsx skills) and a
  visible agent cursor.
- The brief flash menus at the top left while an app is driven in the background are accepted; never move or rearrange
  real app windows to hide them (apps remember their position). Only the bench places its lab windows bottom right.
