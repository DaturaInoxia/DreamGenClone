$ErrorActionPreference = 'Stop'
$dir = 'D:\src\DreamGenClone\content\drama\Storylet'
$kw = '(?i)\b(knows|knowledge|aware|herself|himself|means to her|means to him|her own|his own|inside her|inside him|in her head|to herself|to himself|why she|why he)\b'
$out = @()
Get-ChildItem "$dir\*.md" | ForEach-Object {
  $text = Get-Content $_.FullName -Raw
  $m = [regex]::Match($text, '```json\s*(\{.*?\})\s*```', 'Singleline')
  if (-not $m.Success) { return }
  $j = $m.Groups[1].Value | ConvertFrom-Json
  $roles = ($j.roles | Where-Object { $_.renders } | ForEach-Object { "$($_.name)#$($_.order)" }) -join ','
  $mi = $j.contract.mustInclude
  if ($null -eq $mi) { return }
  foreach ($c in $mi) {
    if ($c -match $kw) { $out += [pscustomobject]@{File=$_.Name; Clause=$c; Roles=$roles} }
  }
}
$out | ForEach-Object { "{0} ||| {1} ||| {2}" -f $_.File, $_.Roles, $_.Clause } | Out-File D:\src\DreamGenClone\audit-class-a-sweep2.txt -Encoding utf8
"rows: $($out.Count)"