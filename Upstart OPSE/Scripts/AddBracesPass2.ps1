# Safer second pass: only wrap when the next non-empty line is a real statement
# (not ||/&& condition continuation, not already braced).
# Also wraps same-line `if (x) return;` forms with balanced outer parens.

$root = Split-Path $PSScriptRoot -Parent
$exclude = '\\(Migrations|obj|bin|node_modules|dist)\\'

function Test-OuterParensBalanced([string]$header) {
    # header like: indent + kw + ( ... )
    $start = $header.IndexOf('(')
    if ($start -lt 0) { return $false }
    $depth = 0
    $inStr = $false
    $escape = $false
    for ($i = $start; $i -lt $header.Length; $i++) {
        $c = $header[$i]
        if ($escape) { $escape = $false; continue }
        if ($c -eq '\' -and $inStr) { $escape = $true; continue }
        if ($c -eq '"') { $inStr = -not $inStr; continue }
        if ($inStr) { continue }
        if ($c -eq '(') { $depth++ }
        elseif ($c -eq ')') {
            $depth--
            if ($depth -eq 0) {
                # anything after final close?
                return $true
            }
            if ($depth -lt 0) { return $false }
        }
    }
    return $depth -eq 0
}

function Get-FinalCloseIndex([string]$header) {
    $start = $header.IndexOf('(')
    $depth = 0
    $inStr = $false
    $escape = $false
    $last = -1
    for ($i = $start; $i -lt $header.Length; $i++) {
        $c = $header[$i]
        if ($escape) { $escape = $false; continue }
        if ($c -eq '\' -and $inStr) { $escape = $true; continue }
        if ($c -eq '"') { $inStr = -not $inStr; continue }
        if ($inStr) { continue }
        if ($c -eq '(') { $depth++ }
        elseif ($c -eq ')') {
            $depth--
            if ($depth -eq 0) { $last = $i; break }
        }
    }
    return $last
}

$files = Get-ChildItem $root -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch $exclude }
$total = 0
foreach ($file in $files) {
    $lines = [System.Collections.Generic.List[string]]::new()
    foreach ($l in [IO.File]::ReadAllLines($file.FullName)) { $lines.Add($l) }
    $fixes = 0
    $i = 0
    while ($i -lt $lines.Count) {
        $t = $lines[$i].TrimEnd()
        $trimmed = $t.TrimStart()

        # else alone
        $isElse = $trimmed -eq 'else'
        $isCtrl = $trimmed -match '^(if|else if|for|foreach|while|lock)\s*\(' -or $trimmed -match '^using\s*\('

        if (-not $isElse -and -not $isCtrl) { $i++; continue }
        if ($trimmed.Contains('{')) { $i++; continue }

        # Same-line body after final ')'
        if (-not $isElse) {
            $close = Get-FinalCloseIndex $trimmed
            if ($close -ge 0 -and $close + 1 -lt $trimmed.Length) {
                $after = $trimmed.Substring($close + 1).TrimStart()
                if ($after.Length -gt 0 -and -not $after.StartsWith('//')) {
                    $indent = ($t -replace '^(\s*).*$','$1')
                    $header = $trimmed.Substring(0, $close + 1)
                    # rebuild keyword(cond)
                    $bodyIndent = $indent + '    '
                    $lines[$i] = "$indent$header"
                    $lines.Insert($i + 1, "$indent{")
                    $lines.Insert($i + 2, "$bodyIndent$after")
                    $lines.Insert($i + 3, "$indent}")
                    $fixes++
                    $i += 4
                    continue
                }
            }
            if ($close -lt 0) { $i++; continue } # incomplete condition line
        }

        # Next-line body
        $j = $i + 1
        while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
        if ($j -ge $lines.Count) { $i++; continue }
        $body = $lines[$j].TrimStart()
        if ($body.StartsWith('{') -or $body.StartsWith('#')) { $i++; continue }
        if ($body.StartsWith('||') -or $body.StartsWith('&&') -or $body.StartsWith('?') -or $body.StartsWith(':') -or $body.StartsWith('.') -or $body.StartsWith(')')) { $i++; continue }
        if ($isElse -and ($body.StartsWith('if ') -or $body.StartsWith('if('))) { $i++; continue }

        $indent = ($t -replace '^(\s*).*$','$1')
        $bodyIndent = $indent + '    '

        # Capture multi-line statement until ';' with balanced () and {}
        $end = $j
        $paren = 0; $brace = 0; $inStr = $false; $escape = $false
        for ($k = $j; $k -lt $lines.Count; $k++) {
            $ln = $lines[$k]
            for ($c = 0; $c -lt $ln.Length; $c++) {
                $ch = $ln[$c]
                if ($escape) { $escape = $false; continue }
                if ($ch -eq '\' -and $inStr) { $escape = $true; continue }
                if ($ch -eq '"') { $inStr = -not $inStr; continue }
                if ($inStr) { continue }
                if ($ch -eq '(') { $paren++ }
                elseif ($ch -eq ')') { $paren-- }
                elseif ($ch -eq '{') { $brace++ }
                elseif ($ch -eq '}') { $brace-- }
            }
            $end = $k
            $trimRight = $ln.TrimEnd()
            if ($paren -le 0 -and $brace -le 0 -and $trimRight.EndsWith(';')) { break }
            if ($paren -le 0 -and $brace -eq 0 -and $k -gt $j -and $trimRight.EndsWith('}')) { break }
            # single-line non-call statement without needing more
            if ($k -eq $j -and $paren -le 0 -and $brace -le 0 -and $trimRight.EndsWith(';')) { break }
            if ($k -eq $j -and $paren -le 0 -and $brace -le 0 -and -not $trimRight.EndsWith('(') -and -not $trimRight.EndsWith(',') -and -not $trimRight.EndsWith('?') -and -not $trimRight.EndsWith(':')) {
                # e.g. return Forbid(); already handled by EndsWith(';')
                # e.g. continue / break without semicolon rare in C#
                if ($trimRight -match '^(continue|break|return|throw)\b' -and -not $trimRight.EndsWith(';') -and $paren -eq 0) {
                    break
                }
            }
            if ($k - $j -gt 40) { break } # safety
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
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [IO.File]::WriteAllLines($file.FullName, $lines, $utf8)
        $total += $fixes
        Write-Host "$($file.Name): $fixes"
    }
}
Write-Host "Total fixes: $total"
