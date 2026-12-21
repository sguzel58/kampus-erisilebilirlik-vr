"""Proje raporu (DOCX) üretir; Word ile PDF'e çevrilir.
Kullanım: python Tools/make_report.py <Rapor klasörü>   (şekiller <Rapor>/sekiller altında)
Sarı vurgulu alanlar grup tarafından doldurulacaktır (grup no, üyeler, özgeçmiş, YouTube linki).
"""
import sys
from pathlib import Path
from docx import Document
from docx.shared import Cm, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_COLOR_INDEX
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

out = Path(sys.argv[1]); fig = out / "sekiller"
d = Document()
st = d.styles["Normal"]; st.font.name = "Calibri"; st.font.size = Pt(11)
st.element.rPr.rFonts.set(qn("w:eastAsia"), "Calibri")
for s in d.sections:
    s.left_margin = s.right_margin = Cm(2.2); s.top_margin = s.bottom_margin = Cm(2)

def para(text="", bold=False, size=None, align=None, color=None, italic=False, space=6):
    p = d.add_paragraph(); p.paragraph_format.space_after = Pt(space)
    if align: p.alignment = align
    r = p.add_run(text); r.bold = bold; r.italic = italic
    if size: r.font.size = Pt(size)
    if color: r.font.color.rgb = RGBColor(*color)
    return p
def fill(p, text):   # sarı yer tutucu
    r = p.add_run(text); r.font.highlight_color = WD_COLOR_INDEX.YELLOW; return r
def h(text, level=1): d.add_heading(text, level)
def bullets(items):
    for t in items:
        p = d.add_paragraph(style="List Bullet"); p.paragraph_format.space_after = Pt(2)
        if isinstance(t, tuple):
            r = p.add_run(t[0]); r.bold = True; p.add_run(t[1])
        else: p.add_run(t)
def image(name, caption, width=16):
    f = fig / name
    if not f.exists(): return
    d.add_picture(str(f), width=Cm(width)); d.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
    para(caption, italic=True, size=9, align=WD_ALIGN_PARAGRAPH.CENTER, color=(90, 90, 90))
def table(rows, widths=None, header=True):
    t = d.add_table(rows=len(rows), cols=len(rows[0])); t.style = "Light Grid Accent 1"; t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, row in enumerate(rows):
        for j, v in enumerate(row):
            c = t.cell(i, j); c.text = ""; r = c.paragraphs[0].add_run(str(v)); r.font.size = Pt(9.5)
            if header and i == 0: r.bold = True
            if widths: c.width = Cm(widths[j])
    d.add_paragraph()

# ---------------- Kapak ----------------
para("BURSA ULUDAĞ ÜNİVERSİTESİ • MÜHENDİSLİK FAKÜLTESİ", bold=True, size=11, align=WD_ALIGN_PARAGRAPH.CENTER, color=(0, 90, 110))
para("Sanal ve Artırılmış Gerçeklik • Final Projesi", size=11, align=WD_ALIGN_PARAGRAPH.CENTER)
para("", space=40)
para("Tekerlekli Sandalye Bakış Açısıyla Kampüs Erişilebilirliği", bold=True, size=22, align=WD_ALIGN_PARAGRAPH.CENTER)
para("Gaussian Splatting Tabanlı VR Deneyimi", size=16, align=WD_ALIGN_PARAGRAPH.CENTER, color=(60, 60, 60))
para("", space=30)
image("hol_rampa.png", "Giriş holü ve iç rampa: gerçek çekimden 3D Gaussian Splatting, oturma göz hizasından (115 cm)", 15)
para("", space=20)
p = para("Grup No: ", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER, size=13); fill(p, "[GRUP NUMARASI]")
p = para("Grup üyeleri: ", bold=True, align=WD_ALIGN_PARAGRAPH.CENTER); fill(p, "[Ad Soyad – Öğrenci No] × 4")
para("Aralık 2026", align=WD_ALIGN_PARAGRAPH.CENTER)
d.add_page_break()

# ---------------- 1. Özet ----------------
h("1. Proje Özeti")
para("Ayakta yürüyen birinin fark etmediği birkaç santimlik bir eşik, dar bir geçiş ya da yüksekte kalan bir düğme, "
     "tekerlekli sandalye kullanan bir birey için aşılamaz bir engel olabilir. Bu projede Bursa Uludağ Üniversitesi "
     "Mühendislik Fakültesi'nin giriş güzergâhı telefon çekiminden 3D Gaussian Splatting (3DGS) yöntemiyle gerçeğe yakın "
     "biçimde sayısallaştırılmış ve Unity'de Oculus Quest 2 ile gezilebilir bir sanal gerçeklik sahnesine dönüştürülmüştür.")
para("Projenin iki amacı vardır:")
bullets([("Kişiyi anlamak: ", "Kullanıcı sahneyi tekerlekli sandalyedeki bireyin gözünden (115 cm göz hizası, 40–120 cm erişim aralığı, "
          "yerinde dönememe) deneyimler; eşik, dar geçiş, dik rampa gibi engellere bizzat takılır ve nedenini ekranda görür."),
         ("Yapının bu birey için uygunluğunu raporlamak: ", "Güzergâhtaki ölçüm noktaları, değerlendirilen kişinin kendi ölçülerine "
          "(sandalye eni ve boyu, aşabildiği eşik, çıkabildiği eğim, uzanabildiği yükseklik) ve TS 9111 referanslarına göre "
          "karşılaştırılır. Sistem, kişinin geçemediği/erişemediği her nokta için alanın nasıl düzenlenmesi gerektiğini "
          "(ör. “kapı 13 cm genişletilmeli”, “düğme 18 cm alçaltılmalı”) içeren kişiye özel bir uygunluk raporu üretir.")])
para("Sonuç olarak gezilebilir iki bölge (bina önü ve giriş holü/iç rampa), gerçek ölçülü bir tekerlekli sandalye "
     "denetleyicisi, splat verisinden otomatik çıkarılan görünmez çarpışma katmanı ve kişiye özel erişilebilirlik raporu "
     "geliştirilmiştir. Uygulama Windows (EXE, Quest Link) ve Android (APK, Quest 2) için derlenmektedir.")

# ---------------- 2. Yöntem ----------------
h("2. Yöntem")
h("2.1 Veri toplama ve kamera konumları (SfM)", 2)
para("Güzergâh telefon kamerasıyla çekilmiştir. Videodan saniyede 8 kare alınmış, her pencerede Laplace varyansı en yüksek "
     "(en az bulanık) kare seçilmiştir. Seçilen karelerden COLMAP (pycolmap) ile Structure-from-Motion uygulanmış; "
     "SIFT öznitelikleri, tam eşleme ve artımlı yeniden yapılandırma ile her karenin kamera konumu ve seyrek 3B nokta bulutu "
     "hesaplanmıştır. Giriş holü ve iç rampa bölümünde 219 karenin 122'si 0,76 piksel ortalama yeniden izdüşüm hatasıyla "
     "konumlandırılmıştır.")
image("video_kareleri.jpg", "Şekil 1. Çekimden örnek kareler", 7.5)
h("2.2 Hizalama ve metrik ölçek", 2)
para("SfM sonucu ölçeksiz ve rastgele yönlüdür. Zemin düzlemi RANSAC ile bulunarak yatay yapılmış (kamera ortalamasına göre "
     "13,8° düzeltme), metrik ölçek ise el kamerasının zeminden yüksekliği (1,40 m) varsayılarak hesaplanmıştır. "
     "Kamera yüksekliğinin rota boyunca yayılımı %3,9'dur; ölçümler bu nedenle yaklaşık ±%10 belirsizlik taşır ve "
     "şerit metre ölçümüyle doğrulanır.")
image("kamera_yolu.png", "Şekil 2. Hizalanmış kamera yolu (renkli) ve seyrek nokta bulutu: üstten ve yandan görünüm", 9)
h("2.3 3D Gaussian Splatting eğitimi ve temizleme", 2)
para("Konumlanmış karelerden Brush ile GTX 1650 ekran kartında 3DGS modeli eğitilmiştir (40.000 adım, 1,2 milyon Gaussian). "
     "Her Gaussian'ın konumu, yönü, boyutu, opaklığı ve küresel harmonik renk katsayıları fotoğraflarla karşılaştırılarak "
     "optimize edilir. Ham modelde kameraya yapışık sis, aşırı büyük ve iğne biçimli Gaussian'lar ile parlak zeminin "
     "yansımaları bulunur; geliştirilen temizleme aracı bunları boyut, opaklık, şekil oranı ve konum ölçütleriyle ayıklar. "
     "VR sürümü 502 bin, Quest 2 sürümü 250 bin Gaussian içerir.")
h("2.4 Zemin ortofotosu ve bina önü", 2)
para("Splat zeminindeki yansıma ve titreşim yerine, her video karesi bilinen kamera konumuyla zemin düzlemine izdüşürülerek "
     "rampanın gerçek fayanslarından tek parça bir zemin dokusu (ortofoto, 1 cm/piksel) üretilmiştir. Bina önü için tek bir "
     "fotoğraftan Depth Anything V2 (Metric Outdoor) ile piksel başına metrik derinlik tahmin edilmiş, zemin ışın–düzlem "
     "kesişimiyle düzleştirilmiş ve fotoğraftaki parke taşından gölgesiz, dikişsiz bir zemin dokusu çıkarılmıştır.")
image("zemin_ortofoto.jpg", "Şekil 3. Video karelerinden üretilen rampa zemini ortofotosu", 3.2)
h("2.5 Unity'ye aktarım ve çarpışma katmanı", 2)
para("Model aras-p Unity Gaussian Splatting eklentisiyle (D3D12/Vulkan, VR destekli) Unity 6'ya alınmıştır. Splat verisi "
     "fiziksel çarpışma içermediğinden, zeminden 0,40–1,60 m yükseklikte yoğun Gaussian bulunan hücreler duvar/korkuluk "
     "olarak işaretlenmiş ve görünmez kutu collider'lar ile zemin MeshCollider'ı otomatik üretilmiştir. Sandalye, "
     "görüntünün en net olduğu çekim rotasının 0,9 m çevresinde hareket eder.")
image("plan_haritasi.png", "Şekil 4. Otomatik plan: sürülebilir alan (yeşil), sınır kutuları (kırmızı), çekim rotası (mor), ölçüm noktaları (mavi)", 6)
h("2.6 Tekerlekli sandalye simülasyonu", 2)
table([["Kısıt", "Uygulama", "Değer"],
       ["Oturma yüksekliğinde kamera", "Göz hizası oturan kullanıcıya sabit; VR'da baş hareketi buna göre izlenir", "115 cm (110–120)"],
       ["Sınırlı erişim menzili", "Düğme, kapı kolu yalnız yükseklik ve uzanma mesafesi içindeyse kullanılabilir", "Yerden 40–120 cm"],
       ["Dönüş", "Sandalye yerinde dönemez; dönmek için ilerlemesi ve boş alan gerekir", "≥150 cm daire (standart)"],
       ["Eşik ve eğim", "Aşılamayan basamak ve dik rampada sandalye durur, neden ekranda yazar", "≤2,5 cm eşik, ≤8° eğim"],
       ["Sandalye ölçüleri", "Ayrıntılı manuel sandalye modeli (24\" telli teker, itme çemberi, sarkaç teker)", "68 × 106 cm"]],
      widths=[4, 9, 3.5])
image("sandalye.png", "Şekil 5. Aşağı bakıldığında sandalye ve video ortofotosu zemin", 12)
h("2.7 Kişiye özel uygunluk değerlendirmesi", 2)
para("Kişi profili (ad, sandalye ölçüleri, oturma göz hizası, erişim aralığı, aşabildiği eşik, çıkabildiği eğim) uygulama "
     "içinden (F3) girilir. Kural motoru her ölçüm noktası için iki karar verir: (1) bu kişi geçebilir/erişebilir mi, "
     "(2) TS 9111 referansı karşılanıyor mu. Sonuçlar üç gruba ayrılır — kişi için engel (düzenleme şart), kişi geçebilir "
     "ama standart altı, uygun — ve her biri için gereken düzenleme miktarı hesaplanır. Rapor TXT ve JSON olarak kaydedilir.")

# ---------------- 3. Sonuçlar ----------------
h("3. Sonuçlar")
image("bina_onu.png", "Şekil 6. Bina önü: tek fotoğraftan metrik derinlik yüzeyi ve fotoğraftan çıkarılan parke zemin", 15)
image("olcum_g1.png", "Şekil 7. Rampadaki en dar geçiş noktasında kişiye özel uyarı", 15)
para("Güzergâhta tespit edilen engeller (konum ve türe göre, örnek profil: manuel sandalye, 68 cm en):", bold=True)
table([["Bölge", "Nokta", "Tür", "Ölçülen", "Referans", "Bu kişi için", "Öneri"],
       ["Bina önü", "K1 Giriş kapısı", "Kapı", "140 cm", "≥ 90 cm", "Geçebilir", "Uygun"],
       ["Giriş holü", "G1 En dar geçiş", "Koridor", "95 cm", "≥ 120 cm", "Geçebilir (24 cm pay)", "Standart için 25 cm genişletme"],
       ["Giriş holü", "D1 Dönüş alanı", "Manevra", "≥ 300 cm", "≥ 150 cm", "Dönebilir", "Uygun"]],
      widths=[2.2, 2.8, 1.8, 1.8, 1.8, 2.8, 3.5])
p = para("Not: ", bold=True); p.add_run("Ölçüler video ölçeğinden çıkarılmıştır (±%10). ").bold = False
fill(p, "[Yeniden çekim ve şerit metre ölçümleriyle güncellenecek: eşik yükseklikleri, rampa eğimi, asansör düğmeleri, sınıf.]")
table([["Performans", "Değer"],
       ["Masaüstü (GTX 1650, D3D12, 1832×1080)", "144 FPS (ekran yenileme sınırı)"],
       ["Splat sayısı (PC / Quest 2)", "502.069 / 250.000"],
       ["Quest 2 (Link / APK)", "Başlıkta ölçülecek"]], widths=[9, 6])

h("4. Sınırlar ve Değerlendirme")
bullets(["Kaynak video WhatsApp üzerinden 576×1024 çözünürlüğe sıkıştırılmış ve hızlı yürünerek, hep ileri bakılarak çekilmiştir; "
         "çekimde görülmeyen açılarda (yan duvar dibi, arka taraf) görüntü bulanıklaşır.",
         "Koridor ve asansör bölümleri hızlı hareket nedeniyle tutarlı bir SfM modeli vermemiştir.",
         "Bina önü tek fotoğraftan üretildiği için arkaya dönüldüğünde yalnız zemin ve ufuk görünür.",
         "Ölçek kamera yüksekliği varsayımına dayanır; şerit metre ile kalibrasyon gereklidir. TS 9111 değerleri yaklaşık referanstır."])

# ---------------- 5. Assetler ----------------
h("5. Kullanılan Assetler ve Araçlar")
table([["Asset / Araç", "Kullanım", "Lisans", "Bağlantı"],
       ["Unity Gaussian Splatting (aras-p) v2.0.0", "Splat render, VR", "MIT", "https://github.com/aras-p/UnityGaussianSplatting"],
       ["Brush v0.3.0", "3DGS eğitimi (GPU)", "Apache 2.0", "https://github.com/ArthurBrussee/brush"],
       ["COLMAP / pycolmap", "Structure-from-Motion", "BSD", "https://colmap.github.io"],
       ["Depth Anything V2 Metric Outdoor", "Fotoğraftan derinlik", "Model lisansı (akademik)", "https://huggingface.co/depth-anything"],
       ["Unity 6 (6000.0.62f1), OpenXR, Input System", "Motor, VR, girdi", "Unity lisansı", "https://unity.com"],
       ["OpenCV, NumPy, PyTorch, Transformers", "Görüntü işleme, model çalıştırma", "Apache/BSD", "https://opencv.org"],
       ["Tekerlekli sandalye modeli, kural motoru, çarpışma ve rapor araçları", "Grup tarafından geliştirildi", "—", "Proje klasörü: Tools/, Assets/"]],
      widths=[4.5, 3.5, 2.6, 6])
para("Projede hazır 3B model (Asset Store) kullanılmamıştır; tüm sahne görselleri gerçek çekimden üretilmiştir.", italic=True, size=10)

# ---------------- 6. Görev dağılımı ----------------
h("6. Görev Dağılımı")
table([["Üye", "Sorumluluk"],
       ["[1. üye]", "Veri toplama, kare seçimi, SfM, hizalama ve ölçek"],
       ["[2. üye]", "3DGS eğitimi, temizleme, zemin ortofotosu, fotoğraftan derinlik"],
       ["[3. üye]", "Tekerlekli sandalye simülasyonu, çarpışma katmanı, kural motoru ve kişiye özel rapor"],
       ["[4. üye]", "VR (OpenXR/Quest 2) entegrasyonu, EXE/APK derleme, test ve performans"]], widths=[4, 12])
p = para("Sunum videosu (YouTube): ", bold=True); fill(p, "[YouTube bağlantısı]")

# ---------------- 7. Özgeçmişler ----------------
d.add_page_break()
h("7. Özgeçmişler")
for i in range(1, 5):
    t = d.add_table(rows=1, cols=2); t.style = "Table Grid"
    c0, c1 = t.rows[0].cells; c0.width = Cm(4); c1.width = Cm(12.5)
    r = c0.paragraphs[0].add_run("\n\n[FOTOĞRAF]\n\n"); r.font.highlight_color = WD_COLOR_INDEX.YELLOW
    c0.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER
    lines = [f"[{i}. üye Ad Soyad]", "Öğrenci No: [ ]   •   Bölüm: [ ]", "E-posta: [ ]",
             "Eğitim: [ ]", "Yetkinlikler: [ ]", "Projedeki rolü: [ ]"]
    for k, line in enumerate(lines):
        pp = c1.paragraphs[0] if k == 0 else c1.add_paragraph()
        rr = pp.add_run(line); rr.font.highlight_color = WD_COLOR_INDEX.YELLOW
        if k == 0: rr.bold = True
    d.add_paragraph()

d.save(out / "Proje_Raporu.docx")
print("yazıldı:", out / "Proje_Raporu.docx")
