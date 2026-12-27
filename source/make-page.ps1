# Fills the web page's part gallery and build log, and makes small copies of the pictures.
# Usage: make-page.ps1 -Out <folder>   (the folder then holds rotary.html, rotary.js, models and images)
param([Parameter(Mandatory)][string]$Out, [string]$Icons = '', [string]$Checks = '')
$root = Split-Path $PSScriptRoot
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force "$Out\models", "$Out\images\rotary" | Out-Null
$codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$q = New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 84L
function Save-Small($from, $to, $max) {
  $b = [Drawing.Image]::FromFile($from); $k = [Math]::Min(1.0, [double]$max / [Math]::Max($b.Width, $b.Height)); $w = [int]($b.Width * $k); $h = [int]($b.Height * $k)
  $s = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($s); $g.Clear([Drawing.Color]::White); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($b, 0, 0, $w, $h)
  $s.Save($to, $codec, $q); $g.Dispose(); $s.Dispose(); $b.Dispose(); "$w $h"
}
$enc = New-Object Text.UTF8Encoding $false
$model = [IO.File]::ReadAllText("$root\web\rotary-model.js")
$parts = foreach ($m in [regex]::Matches($model, '"id":"(\d\d)_([^"]+)","title":"([^"]+)","about":"[^"]+","mat":"[^"]+","qty":(\d+)')) {
  $id = $m.Groups[1].Value + '_' + $m.Groups[2].Value; $size = (Save-Small "$root\images\parts\$id.png" "$Out\images\rotary\$id.jpg" 360) -split ' '
  '        <li><button type="button" data-part="{0}" aria-pressed="false"><img src="images/rotary/{1}.jpg" width="{2}" height="{3}" loading="lazy" alt=""><span><b>{4}</b><small>{5}</small></span></button></li>' -f $m.Groups[2].Value, $id, $size[0], $size[1], $m.Groups[3].Value, $(if ($m.Groups[4].Value -eq '1') { 'One in the engine' } else { $m.Groups[4].Value + ' in the engine' })
}
$steps = @(
  @(1, 'rotor_5', 'The rotors', 'Bearing, gear and 25 seals and springs go into each one before anything else happens.'),
  @(2, 'step_02', 'Front side housing', 'The base of the stack, with the fixed gear, main bearing, dowels and coolant seals.'),
  @(3, 'step_03', 'First rotor housing', 'Slides down over the dowels.'),
  @(4, 'step_04', 'First rotor', 'Drops in so its gear meshes with the fixed one.'),
  @(5, 'step_05', 'Eccentric shaft', 'Goes through the rotor and into the front bearing.'),
  @(6, 'step_06', 'Intermediate housing', 'Has to slide over the second lobe to get here.'),
  @(7, 'step_07', 'Second rotor housing', 'Same part as the first.'),
  @(8, 'step_08', 'Second rotor', 'Turned around, on the opposite lobe.'),
  @(9, 'step_09', 'Rear side housing', 'Closes the engine, with its own gear and bearing.'),
  @(10, 'step_10', 'Tension bolts', 'All 17, from the back right through to the front.'),
  @(11, 'step_11', 'Flywheel and pulley', 'Plus the counterweights that stop it shaking.'),
  @(12, 'step_12', 'Spark plugs', 'Two per rotor, and it is finished.'))
$list = foreach ($s in $steps) {
  $size = (Save-Small "$root\images\assembly\$($s[1]).png" "$Out\images\rotary\$($s[1]).jpg" 760) -split ' '
  '        <li><img src="images/rotary/{0}.jpg" width="{1}" height="{2}" loading="lazy" alt="{3}"><h3>{4}. {3}</h3><p>{5}</p><button type="button" data-goto="{4}">Show this step in 3D</button></li>' -f $s[1], $size[0], $size[1], $s[2], $s[0], $s[3]
}
$page = [IO.File]::ReadAllText("$root\web\rotary.template.html").Replace('<!--PARTS-->', ($parts -join "`n")).Replace('<!--STEPS-->', ($list -join "`n")).Replace('<!--ICONS-->', $Icons).Replace('<!--CHECKS-->', $Checks)
[IO.File]::WriteAllText("$Out\rotary.html", $page, $enc)
[IO.File]::WriteAllText("$Out\models\rotary.js", $model, $enc)
Copy-Item "$root\web\rotary.js" "$Out\rotary.js"
"$($parts.Count) parts, $($list.Count) steps, page $([int]((Get-Item "$Out\rotary.html").Length / 1KB)) KB, model $([int]($model.Length / 1KB)) KB, images $([int]((Get-ChildItem "$Out\images\rotary" | Measure-Object Length -Sum).Sum / 1KB)) KB"
