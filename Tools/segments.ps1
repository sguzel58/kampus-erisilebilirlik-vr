# Videoları bölge parçalarına ayırıp her parça için kare seçimi + SfM çalıştırır (CPU).
# Sonuçlar Survey/Okul/<ad>/ altında; özet Survey/Okul/segments.log dosyasına yazılır.
$root = Split-Path $PSScriptRoot -Parent
$py = "$root\.work\venv\Scripts\python.exe"
$v0 = "C:\Users\pc\Downloads\okul\WhatsApp Video 2026-12-20 at 21.43.24.mp4"
$v1 = "C:\Users\pc\Downloads\okul\WhatsApp Video 2026-12-20 at 21.43.24 (1).mp4"
$env:PYTHONIOENCODING = "utf-8"
$segs = @(
  @{n="K0_Asansor1"; v=$v0; s=15; e=28},
  @{n="K0_Koridor1"; v=$v0; s=27; e=44},
  @{n="K0_Koridor2"; v=$v0; s=43; e=61},
  @{n="K0_Koridor3"; v=$v0; s=59; e=68},
  @{n="K1_Lobi";     v=$v1; s=0;  e=31},
  @{n="K1_Koridor1"; v=$v1; s=29; e=61},
  @{n="K1_Koridor2"; v=$v1; s=74; e=101},
  @{n="K1_Koridor3"; v=$v1; s=99; e=131}
)
$log = "$root\Survey\Okul\segments.log"
foreach ($g in $segs) {
  $dir = "$root\Survey\Okul\$($g.n)"
  if (-not (Test-Path "$dir\images")) { & $py -I "$root\Tools\extract_frames.py" $g.v "$dir\images" --fps 7 --start $g.s --end $g.e --prefix f | Out-Null }
  $res = & $py -I "$root\Tools\sfm_video.py" $dir --exhaustive 2>&1 | Where-Object { "$_" -match '^model|kayıtlı' }
  "$($g.n) [$($g.s)-$($g.e)s]: $res" | Out-File -Append -Encoding utf8 $log
}
"BITTI" | Out-File -Append -Encoding utf8 $log
