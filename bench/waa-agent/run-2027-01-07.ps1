# The WindowsAgentArena runs of 7 January 2027 (the API credit of 200 $ renewed that day), in one command, detached and
# resumable (waa-chain.ps1: the same command again resumes what is not finished):
#
#   pwsh -NoProfile -File bench\waa-agent\run-2027-01-07.ps1
#
# In order of priority, each with its own spending cap (the ledger of each run, resumes included):
#   1. a rehearsal (the 12 rehearsal tasks, normal mode): the release pinned in waa.ps1 works end to end;   5 $
#   2. the full run, strict background mode (154 tasks; 0.37 $ a task with 3.20.12): the score that carries the
#      product's promise (never the user's mouse, keyboard or screen), so it is paid for first (Julien, 17/12/2026);  65 $
#   3. the full run, normal mode (0.31 $ a task measured with 3.20.13);                                      60 $
#   4. the control run: the arena's own Navi agent, same model, no NexusWindows (0.36 $ a task measured);    65 $
# 195 $ in all, under the 200 $. A run that reaches its cap stops with its summary written; the next one starts. If the
# credit runs short, the order above is the priority: never a partial score presented as final.
param([switch]$Force)
$ErrorActionPreference = 'Stop'
if ((Get-Date) -lt [datetime]'2027-01-07' -and -not $Force) { throw 'Not before 7 January 2027 (the API credit is renewed that day).' }
$version = (Select-String -Path (Join-Path $PSScriptRoot 'waa.ps1') -Pattern "^\`$NexusVersion = '([0-9.]+)'").Matches[0].Groups[1].Value
& (Join-Path $PSScriptRoot 'waa-chain.ps1') -Start -Runs @(
    "r20-$version-normal|-Mode rehearsal -BudgetUsd 5",
    "jan-full-strict-$version|-Mode full -Strict -BudgetUsd 65",
    "jan-full-normal-$version|-Mode full -BudgetUsd 60",
    "jan-full-control|-Mode full -Control -BudgetUsd 65"
)
