# Removes private data from a run's results before they are committed. The VM reaches the Internet through this PC,
# so pages read in it can show where the PC is (rehearsals r6 to r8, 16/12/2026: Edge's new tab weather named the town
# and its coordinates; the publication guard refused the push). gitleaks scans the folder with the same rules as the
# pre-push guard (default rules and the vault's private ones). In a transcript record that holds a finding, the screen
# text (tool results, the model's words, tool inputs) is replaced by a note; the step, its finish, cost, routes and the
# observer's counts stay, so summary.md is unchanged. Any other file with a finding is refused. Findings are never
# printed.
param([Parameter(Mandatory)][string]$Folder,
      [string]$Config = "$env:OneDrive\Documents\NexusSecure\publish\gitleaks-prive.toml")
$ErrorActionPreference = 'Stop'
$gitleaks = (Get-Command gitleaks -ErrorAction SilentlyContinue)?.Source
if (-not $gitleaks -or -not (Test-Path -LiteralPath $Config)) { Write-Warning 'gitleaks or the private rules are missing: results not scrubbed (the pre-push guard will check them).'; return }
$report = Join-Path ([IO.Path]::GetTempPath()) "nexus-scrub-$PID.json"
$note = '[removed before publication: private data shown by the VM (the PC''s location)]'
try
{
    for ($pass = 1; $pass -le 2; $pass++)
    {
        & $gitleaks dir $Folder --config $Config --report-path $report --report-format json --redact --no-banner --log-level error --exit-code 0 | Out-Null
        $findings = @(Get-Content -Raw -LiteralPath $report | ConvertFrom-Json)
        if ($findings.Count -eq 0) { Write-Host "Results scrubbed: nothing private left ($Folder)"; return }
        if ($pass -eq 2) { break }
        foreach ($group in $findings | Group-Object File)
        {
            $path = $group.Name
            if (-not [IO.Path]::IsPathRooted($path)) { $path = Join-Path $Folder $path }
            if (-not $path.EndsWith('nexus-transcript.jsonl')) { throw "Private data in $path (not a transcript): commit nothing from $Folder." }
            $lines = [IO.File]::ReadAllLines($path)
            foreach ($n in ($group.Group | ForEach-Object { $_.StartLine } | Sort-Object -Unique))
            {
                $record = $lines[$n - 1] | ConvertFrom-Json -AsHashtable
                $record['text'] = @()
                $record['results'] = @(@{ type = 'text'; text = $note })
                $record['tool_uses'] = @($record['tool_uses'] | ForEach-Object { @{ name = $_['name']; id = $_['id']; input = @{ removed = $note } } })
                if ($record['logs'] -is [hashtable] -and $record['logs'].ContainsKey('observed')) { $record['logs']['observed'] = @() }
                $record['scrubbed'] = $true
                $lines[$n - 1] = $record | ConvertTo-Json -Depth 30 -Compress
            }
            [IO.File]::WriteAllLines($path, $lines, [Text.UTF8Encoding]::new($false))
        }
        Write-Host ("Results scrubbed: {0} transcript records cleared of screen text" -f @($findings | ForEach-Object { "$($_.File):$($_.StartLine)" } | Sort-Object -Unique).Count)
    }
    throw "Private data still found in $Folder after scrubbing: commit nothing from it."
}
finally { Remove-Item -LiteralPath $report -ErrorAction SilentlyContinue }
