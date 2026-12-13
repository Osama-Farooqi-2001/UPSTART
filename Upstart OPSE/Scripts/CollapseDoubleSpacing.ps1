# Collapse files where almost every code line is followed by a blank line
# (corruption artifact), while preserving intentional paragraph blank lines
# when two+ blanks appear... actually for fully doubled files, just remove
# every blank line that sits between two non-blank lines? No — that removes
# intentional blanks too.
#
# Heuristic: if >40% of lines are blank, treat as double-spaced and
# remove blank lines that appear as alternating empty lines.

$root = Split-Path $PSScriptRoot -Parent
$files = Get-ChildItem $root -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(Migrations|obj|bin|node_modules)\\' }
$n = 0
foreach ($file in $files) {
    $lines = [IO.File]::ReadAllLines($file.FullName)
    if ($lines.Count -lt 20) { continue }
    $blank = ($lines | Where-Object { $_.Length -eq 0 }).Count
    $ratio = $blank / [double]$lines.Count
    if ($ratio -lt 0.35) { continue }

    $out = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i].Length -eq 0) {
            # Keep a blank only if previous kept line was non-blank AND
            # the original had TWO consecutive blanks (intentional section gap),
            # OR skip single alternating blanks.
            $prevNonEmpty = $out.Count -gt 0 -and $out[$out.Count - 1].Length -gt 0
            $nextIsBlank = ($i + 1 -lt $lines.Count) -and ($lines[$i + 1].Length -eq 0)
            if ($prevNonEmpty -and $nextIsBlank) {
                # collapse multi-blank to one
                $out.Add('')
                while ($i + 1 -lt $lines.Count -and $lines[$i + 1].Length -eq 0) { $i++ }
            }
            # else skip alternating blank
            continue
        }
        $out.Add($lines[$i])
    }

    $utf8 = New-Object System.Text.UTF8Encoding $false
    [IO.File]::WriteAllLines($file.FullName, $out, $utf8)
    $n++
    Write-Host ("Collapsed {0}: blank ratio {1:p0} -> {2} lines" -f $file.Name, $ratio, $out.Count)
}
Write-Host "Collapsed files: $n"
