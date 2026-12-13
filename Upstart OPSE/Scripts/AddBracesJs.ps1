# Add braces to brace-less if/else/for/while in frontend JS/JSX (not node_modules/dist).

$root = Join-Path (Split-Path $PSScriptRoot -Parent) "One-Point-Solution-For-Entrepreneurs"
$exclude = '\\(node_modules|dist|build|coverage)\\'
$files = @()
$files += Get-ChildItem $root -Recurse -Include *.js,*.jsx -File | Where-Object { $_.FullName -notmatch $exclude }

function Get-FinalCloseIndex([string]$header) {
    $start = $header.IndexOf('(')
    if ($start -lt 0) { return -1 }
    $depth = 0
    $inStr = $false
    $strCh = [char]0
    $escape = $false
    for ($i = $start; $i -lt $header.Length; $i++) {
        $c = $header[$i]
        if ($escape) { $escape = $false; continue }
        if ($inStr) {
            if ($c -eq '\') { $escape = $true; continue }
            if ($c -eq $strCh) { $inStr = $false }
            continue
        }
        if ($c -eq '"' -or $c -eq "'" -or $c -eq '`') { $inStr = $true; $strCh = $c; continue }
        if ($c -eq '(') { $depth++ }
        elseif ($c -eq ')') {
            $depth--
            if ($depth -eq 0) { return $i }
        }
    }
    return -1
}

$total = 0
$changed = 0
foreach ($file in $files) {
    $lines = [System.Collections.Generic.List[string]]::new()
    foreach ($l in [IO.File]::ReadAllLines($file.FullName)) { $lines.Add($l) }
    $fixes = 0
    $i = 0
    while ($i -lt $lines.Count) {
        $t = $lines[$i].TrimEnd()
        $trimmed = $t.TrimStart()
        if ($trimmed.StartsWith('//') -or $trimmed.StartsWith('*') -or $trimmed.StartsWith('/*')) { $i++; continue }

        $isElse = $trimmed -eq 'else'
        $isCtrl = $trimmed -match '^(if|else if|for|while)\s*\('
        if (-not $isElse -and -not $isCtrl) { $i++; continue }
        if ($trimmed.Contains('{')) { $i++; continue }

        $indent = ($t -replace '^(\s*).*$', '$1')
        $bodyIndent = $indent + '  '

        if (-not $isElse) {
            $close = Get-FinalCloseIndex $trimmed
            if ($close -lt 0) { $i++; continue }
            if ($close + 1 -lt $trimmed.Length) {
                $after = $trimmed.Substring($close + 1).TrimStart()
                if ($after.Length -gt 0 -and -not $after.StartsWith('//')) {
                    $header = $trimmed.Substring(0, $close + 1)
                    $lines[$i] = "$indent$header"
                    $lines.Insert($i + 1, "$indent{")
                    $lines.Insert($i + 2, "$bodyIndent$after")
                    $lines.Insert($i + 3, "$indent}")
                    $fixes++
                    $i += 4
                    continue
                }
            }
        }

        $j = $i + 1
        while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
        if ($j -ge $lines.Count) { $i++; continue }
        $body = $lines[$j].TrimStart()
        if ($body.StartsWith('{') -or $body.StartsWith('//')) { $i++; continue }
        if ($body.StartsWith('||') -or $body.StartsWith('&&') -or $body.StartsWith('?') -or $body.StartsWith(':') -or $body.StartsWith('.') -or $body.StartsWith(')')) { $i++; continue }
        if ($isElse -and ($body.StartsWith('if ') -or $body.StartsWith('if('))) { $i++; continue }

        $end = $j
        # include block if body opens {
        if ($body.Contains('{') -and -not ($body.Contains('}'))) {
            $depth = ([regex]::Matches($body, '\{')).Count - ([regex]::Matches($body, '\}')).Count
            $k = $j + 1
            while ($k -lt $lines.Count -and $depth -gt 0) {
                $ln = $lines[$k]
                $depth += ([regex]::Matches($ln, '\{')).Count
                $depth -= ([regex]::Matches($ln, '\}')).Count
                $end = $k
                $k++
            }
        }

        $lines.Insert($i + 1, "$indent{")
        $end++; $j++
        for ($b = $j; $b -le $end; $b++) {
            if ($lines[$b].Trim().Length -eq 0) { continue }
            $lines[$b] = "$bodyIndent$($lines[$b].TrimStart())"
        }
        $lines.Insert($end + 1, "$indent}")
        $fixes++
        $i = $end + 2
    }

    if ($fixes -gt 0) {
        # nested passes
        $pass = 0
        do {
            $pass++
            $passFixes = 0
            $i = 0
            while ($i -lt $lines.Count) {
                $t = $lines[$i].TrimEnd()
                $trimmed = $t.TrimStart()
                $isElse = $trimmed -eq 'else'
                $isCtrl = $trimmed -match '^(if|else if|for|while)\s*\('
                if (-not $isElse -and -not $isCtrl) { $i++; continue }
                if ($trimmed.Contains('{')) { $i++; continue }
                $indent = ($t -replace '^(\s*).*$', '$1')
                $bodyIndent = $indent + '  '
                if (-not $isElse) {
                    $close = Get-FinalCloseIndex $trimmed
                    if ($close -ge 0 -and $close + 1 -lt $trimmed.Length) {
                        $after = $trimmed.Substring($close + 1).TrimStart()
                        if ($after.Length -gt 0 -and -not $after.StartsWith('//')) {
                            $header = $trimmed.Substring(0, $close + 1)
                            $lines[$i] = "$indent$header"
                            $lines.Insert($i + 1, "$indent{")
                            $lines.Insert($i + 2, "$bodyIndent$after")
                            $lines.Insert($i + 3, "$indent}")
                            $passFixes++
                            $i += 4
                            continue
                        }
                    }
                    if ($close -lt 0) { $i++; continue }
                }
                $j = $i + 1
                while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
                if ($j -ge $lines.Count) { $i++; continue }
                $body = $lines[$j].TrimStart()
                if ($body.StartsWith('{') -or $body.StartsWith('//')) { $i++; continue }
                if ($body.StartsWith('||') -or $body.StartsWith('&&') -or $body.StartsWith('.') -or $body.StartsWith(')')) { $i++; continue }
                if ($isElse -and ($body.StartsWith('if ') -or $body.StartsWith('if('))) { $i++; continue }
                $end = $j
                $lines.Insert($i + 1, "$indent{")
                $end++; $j++
                for ($b = $j; $b -le $end; $b++) {
                    if ($lines[$b].Trim().Length -eq 0) { continue }
                    $lines[$b] = "$bodyIndent$($lines[$b].TrimStart())"
                }
                $lines.Insert($end + 1, "$indent}")
                $passFixes++
                $i = $end + 2
            }
            $fixes += $passFixes
        } while ($passFixes -gt 0 -and $pass -lt 6)

        $utf8 = New-Object System.Text.UTF8Encoding $false
        [IO.File]::WriteAllLines($file.FullName, $lines, $utf8)
        $changed++
        $total += $fixes
        $rel = $file.FullName.Substring($root.Length).TrimStart('\', '/')
        Write-Host "$rel : $fixes"
    }
}
Write-Host "JS/JSX files changed: $changed; fixes: $total"
