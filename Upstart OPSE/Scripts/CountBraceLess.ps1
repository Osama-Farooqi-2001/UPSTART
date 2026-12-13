$root = Split-Path $PSScriptRoot -Parent
$files = Get-ChildItem $root -Recurse -Filter *.cs | Where-Object { $_.FullName -notmatch '\\(Migrations|obj|bin|node_modules)\\' }
$remain = 0
foreach ($f in $files) {
  $lines = [IO.File]::ReadAllLines($f.FullName)
  for ($i = 0; $i -lt $lines.Count; $i++) {
    $t = $lines[$i].TrimEnd()
    $isElse = $t -match '^\s*else\s*$'
    $isCtrl = $t -match '^\s*(if|else if|for|foreach|while|using|lock)\s*\('
    if (-not $isElse -and -not $isCtrl) { continue }
    if ($t.Contains('{')) { continue }

    if ($t -match '\)\s+\S' -and $t -notmatch '\)\s*//') {
      $remain++
      if ($remain -le 25) { Write-Host "SAME $($f.Name):$($i+1) $t" }
      continue
    }

    if ($isElse -or $t -match '\)\s*$') {
      $j = $i + 1
      while ($j -lt $lines.Count -and [string]::IsNullOrWhiteSpace($lines[$j])) { $j++ }
      if ($j -ge $lines.Count) { continue }
      $n = $lines[$j].TrimStart()
      if ($n.StartsWith('{') -or $n.StartsWith('#')) { continue }
      if ($isElse -and ($n.StartsWith('if ') -or $n.StartsWith('if('))) { continue }
      $remain++
      if ($remain -le 25) { Write-Host "NEXT $($f.Name):$($i+1) -> $n" }
    }
  }
}
Write-Host "Remaining candidates: $remain"
