# Kampüs Erişilebilirliği VR

Bursa Uludağ Üniversitesi Mühendislik Fakültesi'nin giriş güzergâhı, gerçek çekimden **3D Gaussian Splatting** ile üretildi. Kullanıcı sahneyi tekerlekli sandalyedeki bir bireyin gözünden (115 cm) gezer. Uygulama, yapının bu kişi için uygunluğunu raporlar.

## Hızlı test (Unity gerekmez)

1. Bu sayfada **Releases** → `KampusErisim-Windows.zip` dosyasını indirin.
2. Zip'i bir klasöre çıkarın ve `KampusErisim.exe` dosyasını çalıştırın. Windows uyarı verirse **Ek bilgi → Yine de çalıştır** deyin.
3. Ana menüde **Masaüstü modunda gez** seçin.
4. **VR ile test (Quest 2 + Link kablosu):**
   - Meta Quest Link uygulamasında **Ayarlar → Genel → OpenXR Runtime: Meta** seçin.
   - Gözlükte Link'i açın.
   - EXE'de **VR ile başlat** seçin.

| Girdi | İşlev |
|---|---|
| W / S | İleri / geri |
| A / D | Hareket ederken dönüş (sandalye yerinde dönmez) |
| Fare | Bakış |
| E | Bakılan düğme / kol (erişim menzili denetimi) |
| Space | Fren |
| F1 | Ölçümler |
| F2 | Kişiye özel uygunluk raporu (TXT + JSON kaydet) |
| F3 | Ölçüm noktaları ve **kişi profili** |
| Esc | Menü |
| Quest kontrolcüsü | Sol çubuk sürüş, sağ tetik etkileşim, B sonraki nokta, sol kavrama fren |

## Projeyi çekip Unity'de açmak

1. [Git](https://git-scm.com/download/win) ve [Git LFS](https://git-lfs.com) kurun.
2. Depoyu klonlayın:
   ```
   git clone https://github.com/sguzel58/kampus-erisilebilirlik-vr.git
   ```
   Büyük splat dosyaları LFS ile otomatik iner.
3. Unity Hub → **Add** → klasörü seçin. Sürüm **6000.0.62f1** olmalı.
4. İlk açılışta Library klasörü oluşur; birkaç dakika sürer.
5. `Assets/CampusAccessibility/Scenes/MainMenu.unity` sahnesini açıp Play'e basın.
6. **Derleme:**
   - Menüden **Campus → Proje ayarlarını uygula**.
   - EXE için `Campus.Editor.BuildTools.BuildWindows`, APK için `BuildAndroid`. APK için Android Build Support modülü gerekir.

## Gezi

**Bina önü** (fotoğraftan metrik derinlik) → kapıdan giriş → **Giriş holü ve iç rampa** (video 3DGS) → koridorlar (eklenecek).

## Klasörler

| Klasör | İçerik |
|---|---|
| `Assets/CampusAccessibility` | Unity sahneleri, kodlar, planlar (`Resources/*Plan.json`), zemin ortofotoları |
| `Assets/StreamingAssets/Splats` | Gaussian Splatting modelleri (PC ve Quest sürümleri) |
| `Packages/org.nesnausk.gaussian-splatting` | aras-p Unity Gaussian Splatting v2.0.0 (MIT) |
| `Tools` | Veri hattı: kare seçimi, SfM, hizalama, temizleme, çarpışma planı, zemin ortofotosu, fotoğraftan derinlik, rapor |
| `Rapor` | Proje raporu (PDF/DOCX) |
| `GOREV_DAGILIMI_VE_SUNUM.md` | Görev dağılımı, çekim rehberi, sunum metinleri |

Ham çekim verisi (`Survey/`) ve yerel araçlar (`.work/`) boyut nedeniyle depoda yok.
