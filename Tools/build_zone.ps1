# Eğitilmiş bir bölgeyi Unity'ye hazırlar: temizleme → çarpışma planı → zemin ortofotosu → kopyalama.
# Örnek: .\Tools\build_zone.ps1 -Zone K1_Koridor3 -Scene KoridorA -Title "Koridor A" -Next KoridorB -Label "Koridor B'ye geçiliyor"
param([Parameter(Mandatory)][string]$Zone, [Parameter(Mandatory)][string]$Scene, [Parameter(Mandatory)][string]$Title,
      [string]$Next = "", [string]$Label = "", [double]$StartOffset = 1.5, [double]$Lateral = 0.9)
$root = Split-Path $PSScriptRoot -Parent
$py = "$root\.work\venv\Scripts\python.exe"
$env:PYTHONIOENCODING = "utf-8"
$dir = "$root\Survey\Okul\$Zone"
$src = (Get-ChildItem "$dir\splat\*.ply" | Sort-Object Name | Select-Object -Last 1).FullName
$res = "$root\Assets\CampusAccessibility\Resources"
$sa = "$root\Assets\StreamingAssets\Splats"
# 1) ölçüm/plan girdisi: zemin temizliği yapılmamış tam splat
& $py -I "$root\Tools\clean_splat.py" $src "$dir\align.json" "$dir\plan_input.ply" | Out-Null
# 2) plan
$args2 = @("$dir\plan_input.ply", "$dir\align.json", "$res\$($Scene)Plan.json", "--splat", "Splats/$Scene.ply", "--mobile", "Splats/$($Scene)_quest.ply",
           "--lateral", $Lateral, "--floor-photo", "Floors/$Scene", "--start-offset", $StartOffset, "--zone", $Title, "--title", $Title)
if ($Next) { $args2 += @("--portal-target", $Next, "--portal-label", $Label) }
& $py -I "$root\Tools\make_plan.py" @args2
$floorY = (Get-Content "$res\$($Scene)Plan.json" -Raw | ConvertFrom-Json).spawn.y
# 3) görsel splat: zemin şeridi Gaussian'ları atılır (ortofoto ile çakışmasın)
& $py -I "$root\Tools\clean_splat.py" $src "$dir\align.json" "$sa\$Scene.ply" --mobile "$sa\$($Scene)_quest.ply" --needle 8 --floor-y $floorY --mobile-max 250000
# 4) zemin ortofotosu
& $py -I "$root\Tools\floor_ortho.py" "$dir\aligned" "$res\$($Scene)Plan.json" "$dir\floor"
New-Item -ItemType Directory -Force "$res\Floors\$Scene" | Out-Null
Copy-Item "$dir\floor\floor.jpg" "$res\Floors\$Scene\floor.jpg" -Force
Copy-Item "$dir\floor\floor.json" "$res\Floors\$Scene\info.json" -Force
"hazır: $Scene ($Zone)"
