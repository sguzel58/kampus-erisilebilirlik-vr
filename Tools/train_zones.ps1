# Seçilen bölgeleri hizalar (görüntü kopyasıyla) ve Brush ile sırayla eğitir. İlerleme: Survey/Okul/train.log
param([string[]]$Zones = @("K1_Koridor3","K1_Koridor2","K1_Koridor1"), [int]$Steps = 30000)
$root = Split-Path $PSScriptRoot -Parent
$py = "$root\.work\venv\Scripts\python.exe"
$brush = "$root\.work\tools\brush\brush_app.exe"
$env:PYTHONIOENCODING = "utf-8"
$log = "$root\Survey\Okul\train.log"
foreach ($z in $Zones) {
  $dir = "$root\Survey\Okul\$z"
  & $py -I "$root\Tools\align_scene.py" $dir --up-from-motion --max-tilt 12 | Out-Null
  New-Item -ItemType Directory -Force "$dir\splat" | Out-Null
  "$z eğitim başladı $(Get-Date -Format HH:mm)" | Out-File -Append -Encoding utf8 $log
  & $brush "$dir\aligned" --total-steps $Steps --max-splats 1000000 --max-resolution 1024 --export-every $Steps --export-path "$dir\splat" | Out-Null
  "$z eğitim bitti $(Get-Date -Format HH:mm)" | Out-File -Append -Encoding utf8 $log
}
"BITTI" | Out-File -Append -Encoding utf8 $log
