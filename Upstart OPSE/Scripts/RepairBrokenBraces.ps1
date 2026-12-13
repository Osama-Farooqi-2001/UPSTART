# Fixes AddBraces corruption where a multi-line call was split as:
#   throw new X(
# }
#       "msg");
# into a proper braced block.

$root = Split-Path $PSScriptRoot -Parent
$files = Get-ChildItem $root -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(Migrations|obj|bin|node_modules)\\' }
$fixedFiles = 0

foreach ($file in $files) {
    $text = [IO.File]::ReadAllText($file.FullName)
    $original = $text

    # Pattern: line ending with '(' then newline + indent + '}' then continuation lines until ');' or '}'
    # Move the closing brace to after the statement completes.
    $regex = [regex]'(?m)^(?<pre>[ \t]*)(?<stmt>\S.*\()\r?\n(?<badBrace>[ \t]*\})\r?\n(?<cont>(?:[ \t]+.+\r?\n)+?)(?<tail>[ \t]*\);)'
    $text = $regex.Replace($text, {
        param($m)
        $pre = $m.Groups['pre'].Value
        $stmt = $m.Groups['stmt'].Value
        $cont = $m.Groups['cont'].Value.TrimEnd("`r", "`n")
        $tail = $m.Groups['tail'].Value
        # Find the if/else opening brace indent — use pre's parent typically 4 spaces less... 
        # The bad brace indent is the control's indent; statement is inside.
        $braceIndent = $m.Groups['badBrace'].Value -replace '\}', ''
        return "$pre$stmt`r`n$cont`r`n$tail`r`n$braceIndent}"
    })

    if ($text -ne $original) {
        $utf8 = New-Object System.Text.UTF8Encoding $false
        [IO.File]::WriteAllText($file.FullName, $text, $utf8)
        $fixedFiles++
        Write-Host "Repaired $($file.FullName.Substring($root.Length).TrimStart('\','/'))"
    }
}

Write-Host "Repaired files: $fixedFiles"
