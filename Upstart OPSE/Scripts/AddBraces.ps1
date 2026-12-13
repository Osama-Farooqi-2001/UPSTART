# Adds { } to brace-less if / else / else if / for / foreach / while / using / lock statements in C# files.
# try/catch/finally already require braces in C# — left unchanged.

param(
    [string]$Root = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
)

$exclude = '\\(Migrations|obj|bin|node_modules|dist|Scripts\\VerifyPwdProbe|Scripts\\SetPasswordOnce)\\'

function Test-BalancedParens([string]$s) {
    $depth = 0
    $inStr = $false
    $inChar = $false
    $escape = $false
    for ($i = 0; $i -lt $s.Length; $i++) {
        $c = $s[$i]
        if ($escape) { $escape = $false; continue }
        if ($c -eq '\' -and ($inStr -or $inChar)) { $escape = $true; continue }
        if (-not $inChar -and $c -eq '"') {
            # handle verbatim @"..." roughly by toggling on "
            $inStr = -not $inStr
            continue
        }
        if ($inStr) { continue }
        if ($c -eq '''') { $inChar = -not $inChar; continue }
        if ($inChar) { continue }
        if ($c -eq '(') { $depth++ }
        elseif ($c -eq ')') {
            $depth--
            if ($depth -lt 0) { return $false }
        }
    }
    return $depth -eq 0
}

function Get-ControlMatch([string]$line) {
    $t = $line.TrimEnd()
    if ($t -match '^\s*#') { return $null }

    # Same-line: if (x) stmt;
    if ($t -match '^(?<indent>\s*)(?<kw>if|else\s+if|for|foreach|while|using|lock)\s*\((?<cond>.*)\)\s+(?<body>.+)$') {
        $kw = $Matches.kw
        $body = $Matches.body.Trim()
        $indent = $Matches.indent
        $cond = $Matches.cond
        if ($body.StartsWith('{')) { return $null }
        if ($body.StartsWith('//')) { return $null }
        if (-not (Test-BalancedParens "($cond)")) { return $null }
        return [pscustomobject]@{
            Kind = 'SameLine'
            Indent = $indent
            Keyword = ($kw -replace '\s+', ' ')
            Cond = $cond
            Body = $body
            Full = $t
        }
    }

    # else alone
    if ($t -match '^(?<indent>\s*)else\s*$') {
        return [pscustomobject]@{
            Kind = 'ElseOnly'
            Indent = $Matches.indent
            Keyword = 'else'
            Cond = $null
            Body = $null
            Full = $t
        }
    }

    # control with condition, body on next line
    if ($t -match '^(?<indent>\s*)(?<kw>if|else\s+if|for|foreach|while|using|lock)\s*\((?<cond>.*)\)\s*$') {
        $cond = $Matches.cond
        if (-not (Test-BalancedParens "($cond)")) { return $null }
        return [pscustomobject]@{
            Kind = 'NextLine'
            Indent = $Matches.indent
            Keyword = ($Matches.kw -replace '\s+', ' ')
            Cond = $cond
            Body = $null
            Full = $t
        }
    }

    return $null
}

function Get-IndentWidth([string]$indent) {
    $n = 0
    foreach ($ch in $indent.ToCharArray()) {
        if ($ch -eq "`t") { $n += 4 } else { $n++ }
    }
    return $n
}

function New-Indent([string]$like, [int]$spacesToAdd) {
    # Prefer spaces; if original used tabs only, keep spaces equivalent
    if ($like -match '^\t+$') {
        return ("`t" * [Math]::Ceiling(($like.Length * 4 + $spacesToAdd) / 4.0))
    }
    return ($like + (' ' * $spacesToAdd))
}

$files = Get-ChildItem -Path $Root -Recurse -Filter *.cs -File |
    Where-Object { $_.FullName -notmatch $exclude }

$changedFiles = 0
$totalFixes = 0

foreach ($file in $files) {
    $lines = [System.Collections.Generic.List[string]]::new()
    $raw = [IO.File]::ReadAllLines($file.FullName)
    foreach ($l in $raw) { $lines.Add($l) }

    $fixes = 0
    $i = 0
    while ($i -lt $lines.Count) {
        $m = Get-ControlMatch $lines[$i]
        if ($null -eq $m) { $i++; continue }

        if ($m.Kind -eq 'SameLine') {
            $bodyIndent = New-Indent $m.Indent 4
            $lines[$i] = "$($m.Indent)$($m.Keyword) ($($m.Cond))"
            $lines.Insert($i + 1, "$($m.Indent){")
            $lines.Insert($i + 2, "$bodyIndent$($m.Body)")
            $lines.Insert($i + 3, "$($m.Indent)}")
            $fixes++
            $i += 4
            continue
        }

        # NextLine or ElseOnly — look ahead for body
        $j = $i + 1
        while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
        if ($j -ge $lines.Count) { $i++; continue }

        $next = $lines[$j].TrimEnd()
        $nextTrim = $next.TrimStart()
        if ($nextTrim.StartsWith('{')) { $i++; continue }
        if ($nextTrim.StartsWith('#')) { $i++; continue }
        # else if already handled as its own control; bare else followed by if is "else if" malformed — leave
        if ($m.Kind -eq 'ElseOnly' -and ($nextTrim.StartsWith('if ') -or $nextTrim.StartsWith('if('))) {
            # else\nif ( → leave as-is (unusual); or treat as else { if ... } — better leave
            $i++
            continue
        }

        # Single statement body (may be multi-line only if it opens a nested braced block on same/following lines)
        $bodyIndent = New-Indent $m.Indent 4
        # Normalize body indent
        $bodyLine = $lines[$j]
        $bodyContent = $bodyLine.TrimStart()

        # If body starts a nested control without braces, we'll only wrap this one statement line.
        # If body opens `{` on a later continuation (rare for brace-less), keep simple: wrap one logical statement.
        $end = $j
        if ($bodyContent -match '^(if|else|for|foreach|while|using|lock|switch|try|do)\b' -and $bodyContent -notmatch '\{') {
            # Nested brace-less control — wrap only this line; inner fix happens on later pass
        }
        elseif ($bodyContent -match '\{' -and $bodyContent -notmatch '\}') {
            # Statement opens a block — include until matching close brace
            $depth = ([regex]::Matches($bodyContent, '\{')).Count - ([regex]::Matches($bodyContent, '\}')).Count
            $k = $j + 1
            while ($k -lt $lines.Count -and $depth -gt 0) {
                $ln = $lines[$k]
                $depth += ([regex]::Matches($ln, '\{')).Count
                $depth -= ([regex]::Matches($ln, '\}')).Count
                $end = $k
                $k++
            }
        }

        # Insert opening brace after control line
        $insertAt = $i + 1
        $lines.Insert($insertAt, "$($m.Indent){")
        $end++  # shifted
        $j++    # body shifted

        # Re-indent body lines inside the new block if they share original indent
        for ($b = $j; $b -le $end; $b++) {
            # keep relative content; ensure at least bodyIndent
            $cur = $lines[$b]
            if ($cur.Trim().Length -eq 0) { continue }
            $trimmed = $cur.TrimStart()
            $lines[$b] = "$bodyIndent$trimmed"
        }

        $lines.Insert($end + 1, "$($m.Indent)}")
        $fixes++
        $i = $end + 2
    }

    if ($fixes -gt 0) {
        # Second/third passes for nested brace-less controls now exposed
        $pass = 0
        do {
            $pass++
            $passFixes = 0
            $i = 0
            while ($i -lt $lines.Count) {
                $m = Get-ControlMatch $lines[$i]
                if ($null -eq $m) { $i++; continue }
                if ($m.Kind -eq 'SameLine') {
                    $bodyIndent = New-Indent $m.Indent 4
                    $lines[$i] = "$($m.Indent)$($m.Keyword) ($($m.Cond))"
                    $lines.Insert($i + 1, "$($m.Indent){")
                    $lines.Insert($i + 2, "$bodyIndent$($m.Body)")
                    $lines.Insert($i + 3, "$($m.Indent)}")
                    $passFixes++
                    $i += 4
                    continue
                }
                $j = $i + 1
                while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
                if ($j -ge $lines.Count) { $i++; continue }
                $nextTrim = $lines[$j].TrimStart()
                if ($nextTrim.StartsWith('{') -or $nextTrim.StartsWith('#')) { $i++; continue }
                if ($m.Kind -eq 'ElseOnly' -and ($nextTrim.StartsWith('if ') -or $nextTrim.StartsWith('if('))) { $i++; continue }

                $bodyIndent = New-Indent $m.Indent 4
                $end = $j
                $bodyContent = $nextTrim
                if ($bodyContent -match '\{' -and $bodyContent -notmatch '\}') {
                    $depth = ([regex]::Matches($bodyContent, '\{')).Count - ([regex]::Matches($bodyContent, '\}')).Count
                    $k = $j + 1
                    while ($k -lt $lines.Count -and $depth -gt 0) {
                        $ln = $lines[$k]
                        $depth += ([regex]::Matches($ln, '\{')).Count
                        $depth -= ([regex]::Matches($ln, '\}')).Count
                        $end = $k
                        $k++
                    }
                }
                $lines.Insert($i + 1, "$($m.Indent){")
                $end++; $j++
                for ($b = $j; $b -le $end; $b++) {
                    if ($lines[$b].Trim().Length -eq 0) { continue }
                    $lines[$b] = "$bodyIndent$($lines[$b].TrimStart())"
                }
                $lines.Insert($end + 1, "$($m.Indent)}")
                $passFixes++
                $i = $end + 2
            }
            $fixes += $passFixes
        } while ($passFixes -gt 0 -and $pass -lt 8)

        $utf8NoBom = New-Object System.Text.UTF8Encoding $false
        [IO.File]::WriteAllLines($file.FullName, $lines, $utf8NoBom)
        $changedFiles++
        $totalFixes += $fixes
        Write-Host ("{0}: {1} fix(es)" -f $file.FullName.Substring($Root.Length).TrimStart('\','/'), $fixes)
    }
}

Write-Host ""
Write-Host "Done. Files changed: $changedFiles; Total fixes: $totalFixes"
