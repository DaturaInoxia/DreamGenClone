$ErrorActionPreference = 'Stop'
$dir = 'D:\src\DreamGenClone\content\drama\Storylet'
$kw = '(?i)\b(private|thinks|feel|feels|felt|wants|want|interiority|decides|decide|fears|fear|desires|desire|wonders|secret|longs)\b'
$out = @()
Get-ChildItem "$dir\*.md" | ForEach-Object {
  $f = $_.FullName
  $text = Get-Content $f -Raw
  $m = [regex]::Match($text, '```json\s*(\{.*?\})\s*```', 'Singleline')
  if (-not $m.Success) { $out += [pscustomobject]@{File=$_.Name; Error='no json'; Clause=''; Roles=''} ; return }
  try { $j = $m.Groups[1].Value | ConvertFrom-Json } catch { $out += [pscustomobject]@{File=$_.Name; Error="parse: $($_.Exception.Message)"; Clause=''; Roles=''}; return }
  $roles = ($j.roles | Where-Object { $_.renders } | ForEach-Object { "$($_.name)#$($_.order)" }) -join ','
  $mi = $j.contract.mustInclude
  if ($null -eq $mi) { return }
  foreach ($c in $mi) {
    if ($c -match $kw) {
      $out += [pscustomobject]@{File=$_.Name; Error=''; Clause=$c; Roles=$roles}
    }
  }
  # also mustNot for completeness
  $mn = $j.contract.mustNot
  if ($null -ne $mn) {
    foreach ($c in $mn) {
      if ($c -match $kw) {
        $out += [pscustomobject]@{File=$_.Name; Error=''; Clause="[mustNot] $c"; Roles=$roles}
      }
    }
  }
}
$out | ConvertTo-Csv -NoTypeInformation | Set-Content D:\src\DreamGenClone\audit-class-a.csv
"rows: $($out.Count)"
$errors = $out | Where-Object { $_.Error }
"errors: $($errors.Count)"
$errors | ForEach-Object { "$($_.File): $($_.Error)" }