# The output folder of commun/package.ps1, dot-sourced by it (Windows PowerShell 5.1 and PowerShell 7 alike).
# 15/12/2026: a reused -Out failed at SHA256SUMS.txt. Its checksums were written by a pipeline that listed the folder
# while writing into it: the previous run's SHA256SUMS.txt was read while being written over (sharing violation), and the
# previous run's packages (another architecture, a .mcpb of a run without -NoMcpb) would have been listed too.

# The files a package run writes: removed before it builds, so that a failed or partial run never leaves an older
# package beside the new ones (other files of the folder are left alone).
$PackageOutputPatterns = @('NexusWindows-*.zip', 'nexus-windows-claude*.mcpb', 'get.ps1', 'SHA256SUMS.txt')

function Clear-PackageOutput([Parameter(Mandatory)] [string]$Out) {
    foreach ($pattern in $PackageOutputPatterns) {
        Get-ChildItem -LiteralPath $Out -File -Filter $pattern -ErrorAction SilentlyContinue | Remove-Item -Force
    }
}

# SHA256SUMS.txt lists exactly the files this run wrote ("<sha256>  <name>", sorted by name), computed before the file is
# written; UTF-8 without BOM, CRLF line ends.
function Write-PackageChecksums([Parameter(Mandatory)] [string]$Out, [Parameter(Mandatory)] [string[]]$Files) {
    $names = [string[]]@($Files | ForEach-Object { Split-Path -Leaf $_ } | Where-Object { $_ -ne 'SHA256SUMS.txt' } | Sort-Object -Unique)
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $lines = foreach ($name in $names) {
            $stream = [IO.File]::OpenRead((Join-Path $Out $name))
            try { '{0}  {1}' -f ([BitConverter]::ToString($sha.ComputeHash($stream)) -replace '-').ToLowerInvariant(), $name }
            finally { $stream.Dispose() }
        }
    } finally { $sha.Dispose() }
    [IO.File]::WriteAllText((Join-Path $Out 'SHA256SUMS.txt'), (($lines | ForEach-Object { "$_`r`n" }) -join ''), (New-Object Text.UTF8Encoding $false))
}
