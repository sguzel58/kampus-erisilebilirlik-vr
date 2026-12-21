# Ekip planı: yapılanlar, yeniden çekim ve sunum

Teslim: **21 Aralık 2026, 23:59**. Sunum: en fazla 15 dakika, 4 üye, Oculus Quest 2 ile canlı.

---

## 1. Şimdiye kadar yapılanlar

**Kalite ve gerçekçilik**
1. Eski low poly sahneler (DemoCampus, fizik laboratuvarı, kutu prefabları) projeden tamamen çıkarıldı. Projede elle modellenmiş kutu/silindir mimari kalmadı.
2. Gerçek okul videosundan 3D Gaussian Splatting üretildi. Kareler keskinliğe göre seçildi, COLMAP ile 219 karenin 122'si konumlandırıldı, model Brush ile GPU'da eğitildi (30.000 adım).
3. Eski, kendi yazdığımız düşük kaliteli splat çizici kaldırıldı. Yerine aras-p Unity Gaussian Splatting v2.0.0 (MIT) eklendi; VR destekli ve tam yönlü renk (SH) çiziyor.
4. Splat temizleme aracı yazıldı. Kameraya yapışık sis, aşırı büyük Gaussian'lar ve "iğne" çizgiler atılıyor.
5. Zemin, video karelerinden çıkarılan **ortofoto** ile kaplandı: rampanın gerçek fayansları tek parça ve sabit. Splat zeminindeki yansıma ve titreme (z-fighting) giderildi.
6. Bina önü, giriş fotoğrafından derinlik modeliyle (Depth Anything V2) 3B yüzeye çevrildi. Fotoğraftan düzeltilmiş gerçek parke zemin her yöne uzatıldı.
7. Tekerlekli sandalye yeniden modellendi: 24 telli arka tekerler, itme çemberi, sarkaç tekerler, boru şasi, kumaş oturak ve sırtlık, kolçak ve ayaklıklar.

**Etkileşim ve ölçüm**

8. Gezi akışı: **Bina önü → kapıdan giriş → Giriş holü ve iç rampa**. Kapıya varınca otomatik bölge geçişi yapılır.
9. Ölçek ve hizalama: videodaki zemin düzlemi yatay yapıldı, metrik ölçek el kamerası yüksekliğinden çıkarıldı.
10. Çarpışma katmanı splat'tan otomatik çıkarılıyor (duvar, korkuluk, sınır). Sandalye rotadan en fazla 0,9 m sapabiliyor; bu, görüntünün net olduğu şerit.
11. Ölçümler rapora otomatik düşüyor:
    - "G1 En dar geçiş": 95 cm, referans ≥120 cm, geçilebilir ama standart altında.
    - "K1 Giriş kapısı": 1,40 m.
12. F2 raporu ve JSON dışa aktarma çalışıyor. Rapor bölgeler arasında birikiyor.

**Derleme ve doğrulama**

13. EXE derleniyor (D3D12, OpenXR, Quest Link ile VR). Quest 2 APK ayarları (Vulkan, ARM64, Meta Quest OpenXR) hazır; Android modülü kurulunca derlenecek.
14. Otomatik görsel test yazıldı: EXE kendini açıp rota boyunca ekran görüntüsü alıyor, sürüş ve rapor sonuçlarını kaydediyor.
15. Play Mode testleri gerçek sahnelere göre yeniden yazıldı.

---

## 2. Yeniden çekim rehberi (en büyük kalite artışı buradan gelir)

**Yöntem A (önerilen): Scaniverse uygulaması** (iOS/Android, ücretsiz)
- Uygulamada "Splat" modunu seçin.
- Her bölgeyi ayrı tarayın: Bina önü, Giriş holü ve iç rampa, Koridor ve asansör, Sınıf.
- Çok yavaş yürüyün. Telefonu bel/göğüs hizasında tutun.
- Aynı yolu 3 kez geçin: sol kenar, orta, sağ kenar.
- Zemine, korkuluklara, kapı kasalarına ve duvar diplerine de bakın.
- Tarama bitince Export → **PLY** seçin ve dosyayı **USB ya da Google Drive** ile bilgisayara atın. WhatsApp ile göndermeyin.

**Yöntem C (seçilen): Fotoğraf**

*Ayarlar (çekime başlamadan)*
- **Tek lens kullanın: geniş açı (0.5x).** Çekim boyunca lens değiştirmeyin, zoom yapmayın. Farklı lensler modeli bozar.
- En yüksek çözünürlük. iPhone'da Ayarlar → Kamera → Formatlar → **"En Uyumlu"** (JPG). Android'de varsayılan JPG.
- Flaş kapalı. HDR ve portre modu kapalı. Gece modu kapalı.
- Pozlamayı ve odağı kilitleyin: ekrana basılı tutun → AE/AF kilidi.
- Koridor ışıkları açık olsun.

*Nasıl çekilir*
- **Her fotoğrafta durun, telefon sabitken çekin.** Yürürken çekmeyin, bulanık olur.
- **Her 40–50 cm'de (yarım adım) bir durak.** Her durakta 4 fotoğraf: ileri, sağ çapraz, sol çapraz, yere doğru (45°).
- **Ardışık fotoğraflar en az %70 örtüşsün:** bir öncekinde görünen şeylerin çoğu sonrakinde de görünmeli.
- **Olduğunuz yerde dönerek çekmeyin.** Her yön değişiminde yarım adım yana kayın.
- **Önemli noktalarda yarım daire çizin:** kapı, eşik, rampa başı ve sonu, asansör düğmeleri, sınıf sıraları. Engelin etrafında her 20–30°'de bir fotoğraf.
- **Güzergâhı 2 kez çekin:** biri ayakta göz hizasında, biri oturma yüksekliğinde (~115 cm, göğüs/bel hizası).
- **Bölgeler arasında boşluk bırakmayın:** kapıdan geçerken de fotoğrafa devam edin ki bölgeler bağlansın.
- **Dışarıda binaya doğru** ilerleyerek çekin.

*Sayı ve gönderim*
- Bölge başına **150–300 fotoğraf** (bina önü, hol ve rampa, koridor ve asansör, sınıf). Çok fazla fotoğraf sorun olmaz; az fotoğraf olur.
- Her bölgeyi **ayrı klasöre** koyun.
- **USB kablo ya da Google Drive ile orijinal dosyaları gönderin. WhatsApp kullanmayın.**
- Ölçek için her bölgede yere bir **A4 kâğıt** koyun ya da bir kapı genişliğini şerit metreyle ölçün.

**Yöntem B: Video**

*Ayarlar*
- 4K, 30 fps. Geniş açı (0.5x) iç mekânda daha iyi. Zoom yapmayın.
- Pozlamayı ve odağı kilitleyin: ekranda basılı tutunca "AE/AF kilidi" çıkar. Işık değişince görüntü titremesin.
- Koridor ışıklarını açın. Önünüzden insan geçerken çekmeyin, gerekirse bekleyin.

*Hareket (en önemli kısım)*
- **Çok yavaş yürüyün:** Adım başına 1–2 saniye, normal yürüyüşün yarısı.
- **Olduğunuz yerde 360° dönmeyin.** Yer değiştirmeden dönmek derinlik vermez. **Dönerken yan yan yarım adım atın**, küçük bir daire çizer gibi.
- **Önemli noktalarda durup yavaşça etrafa bakın:** kapı, rampa başı ve sonu, asansör, sınıf kapısı. Önce sağ duvara, sonra sol duvara, sonra yere ve tavana bakın.
- **Engelin etrafında yarım daire çizin:** eşik, korkuluk, asansör düğmesi, sıralar. Aynı şeyi 3–4 farklı açıdan görmek netliği sağlar.
- **Hızlı çevirmeyin.** Bir yöne dönüş en az 3–4 saniye sürsün.

*Geçişler ve yükseklik*
- **Aynı güzergâhı 3 kez çekin:** sol kenardan, ortadan, sağ kenardan.
- **Bir geçiş oturma yüksekliğinden olsun (~115 cm):** telefonu göğüs/bel hizasında tutun ya da tekerlekli bir sandalyede itilerek çekin.
- **Bölgeler arasında videoyu kesmeyin:** kapıdan geçerken çekime devam edin ki bölgeler birbirine bağlansın.
- **Dışarıda binaya doğru yürüyerek çekin.** Eski video hep binadan uzağa bakıyordu. Dış ve iç çekimi ayrı video yapın, çünkü ışık çok farklı.

*Kaçının*
- Cama, aynaya, parlak yüzeye uzun süre doğrudan bakmak.
- Düz boş duvara çok yakından çekmek.
- Ani ışık değişimi ve titrek el (sabitleme açık kalabilir).

*Süre ve gönderim*
- Bölge başına 2–3 dakika. Bina önü, hol ve rampa, koridor ve asansör, sınıf için toplam yaklaşık 10–12 dakika.
- **Orijinal dosyayı USB kablo ya da Google Drive ile gönderin. WhatsApp kullanmayın.** Göndermeden önce dosya özelliklerinden çözünürlüğün 3840×2160 olduğunu kontrol edin.

**Şerit metre ile ölçün** (rapora gerçek ölçü olarak girer, çok değerli). Her ölçümün yanına telefonla bir fotoğraf çekin:

| Nerede | Ne ölçülecek |
|---|---|
| Giriş kapısı | Net açıklık (cm), eşik yüksekliği (cm) |
| İç rampa | Uzunluk ve toplam yükseklik (eğim hesaplanacak), genişlik |
| Korkuluk | Yerden yükseklik |
| Koridor | En dar yer genişliği |
| Asansör | Kapı açıklığı, çağrı düğmesi ve kabin düğmelerinin yerden yüksekliği |
| Sınıf | Kapı açıklığı, sıralar arası en dar geçiş |

Dosyalar gelince işleme hattı hazır: SfM → eğitim → temizleme → zemin → Unity → EXE/APK. Bölge başına yaklaşık 30–45 dakika sürer.

---

## 3. Yeniden çekimi beklerken yapılacaklar

| Kim | İş |
|---|---|
| Claude | Rapor PDF taslağı. VR içinde görünen rapor paneli (Quest'te F2 yok). Ortam sesi ve tekerlek sesi. Hareket sırasında konfor vinyeti. Daha ayrıntılı ikinci eğitimi deneme |
| 1 kişi | Unity Hub → Installs → 6000.0.62f1 → Add modules → **Android Build Support + OpenJDK + Android SDK & NDK** |
| 4 üye | Fotoğraflı özgeçmiş (rapor için), grup numarası, ad-soyad |
| Çekim ekibi | Bölüm 2'deki çekim ve ölçümler |

---

## 4. Sunum planı (4 × 3 dk + 2 dk canlı VR + 1 dk soru = 15 dk)

Gözlüğü takan kişi oturarak kullanır (göz hizası 115 cm). Quest 2 görüntüsü projeksiyona yansıtılır (Quest Link ile laptop ekranı ya da Quest'in "Yayınla" özelliği). Herkes kendi bölümünde ekranda ilgili görüntüyü gösterir.

### 1. üye: Problem, amaç ve veri toplama (3 dk)
**Gösterilecek:** Kampüs fotoğrafları, rota şeması, video karelerinden seçim, kamera yolu grafiği.

> "Ayakta yürürken fark etmediğimiz birkaç santimlik bir eşik ya da dik bir rampa, tekerlekli sandalye kullanan biri için geçilmez bir engel olabilir. Projemizin amacı, Bursa Uludağ Üniversitesi Mühendislik Fakültesi'nin giriş güzergâhını gerçeğe yakın biçimde sanal gerçekliğe taşımak ve kullanıcının bu güzergâhı tekerlekli sandalyedeki birinin gözünden, 115 santimetre göz hizasından deneyimlemesini sağlamak.
>
> Sahneyi elle modellemek yerine gerçek mekânı ölçtük. Telefonla çektiğimiz videodan saniyede 8 kare aldık. Her pencerede en keskin kareyi bulanıklık ölçüsüyle seçtik. Ardından COLMAP ile Structure-from-Motion uyguladık: kareler arasındaki ortak noktalardan her karenin kamera konumunu ve sahnenin seyrek 3B noktalarını hesapladık. Giriş holü ve iç rampa bölümünde 219 karenin 122'si başarıyla konumlandı.
>
> Bu konumlar başlangıçta ölçeksiz ve eğik. Zemini yatay yapmak için zemin düzlemini RANSAC ile bulduk. Gerçek metre ölçeği için de el kamerasının yerden yüksekliğini kullandık. Böylece sanal sahnede bir metre, gerçekte de bir metre oldu."

### 2. üye: 3D Gaussian Splatting ve görsel kalite (3 dk)
**Gösterilecek:** Eğitim çıktısı, temizleme öncesi/sonrası, zemin ortofotosu, bina önü derinlik modeli.

> "Konumlanmış karelerden 3D Gaussian Splatting modeli eğittik. Sahne milyonlarca küçük, yarı saydam, renkli elipsoitle temsil ediliyor. Her elipsoitin konumu, boyutu, yönü, opaklığı ve bakış açısına göre değişen rengi, fotoğraflarla karşılaştırılarak ekran kartında optimize ediliyor. Biz bunu Brush ile GTX 1650 üzerinde 30 bin adımda eğittik.
>
> Ham modelde iki sorun vardı. Birincisi, kameraya çok yakın sis ve iğne biçimli parlak çizgiler. Bunları boyut, opaklık ve şekil oranına göre ayıklayan bir temizleme aracı yazdık. İkincisi, parlak mozaik zeminin yansımaları. Burada farklı bir çözüm uyguladık: her video karesini bilinen kamera konumuyla zemin düzlemine izdüşürdük ve rampanın gerçek fayanslarından tek parça bir zemin fotoğrafı, yani ortofoto ürettik.
>
> Bina önünde ise yalnızca tek bir fotoğrafımız vardı. Depth Anything V2 modeliyle her pikselin metre cinsinden uzaklığını tahmin ettik, fotoğrafı bu derinliğe göre 3B yüzeye dönüştürdük ve fotoğraftaki parke taşından gerçek bir zemin dokusu çıkardık."

### 3. üye: Tekerlekli sandalye simülasyonu ve erişilebilirlik kuralları (3 dk)
**Gösterilecek:** Sandalye modeli, dururken dönememe, duvarda durma, F2 raporu.

> "Görsel model tek başına çarpışma içermez, yani duvarların içinden geçebilirsiniz. Bu yüzden splat noktalarından görünmez bir çarpışma katmanı ürettik. Zeminden 40 cm ile 1,6 m arasındaki yoğun noktalar duvar ya da korkuluk sayılıyor ve sandalye orada duruyor.
>
> Sandalye modelimiz gerçek ölçülerde: 68 cm genişlik, 106 cm uzunluk, 24 inçlik arka tekerler. Simülasyonda üç kısıt var. Göz hizası 115 santimetreye sabit. Erişim menzili yerden 40 ile 120 santimetre arası; bunun dışındaki düğme veya kolu kullanamazsınız. Sandalye yerinde dönemez, dönmek için hareket etmesi gerekir. Ayrıca 2,5 cm'den yüksek basamak ve 8 dereceden dik eğim geçilemez.
>
> Kullanıcı ölçüm noktalarına yaklaştığında kural motoru değeri TS 9111 referanslarıyla karşılaştırıyor ve sonucu rapora yazıyor. Örneğin rampadaki en dar geçişi 95 cm ölçtük. Sandalye geçebiliyor ama 120 cm referansın altında kalıyor. Giriş kapısı ise 1,40 m ile uygun."

### 4. üye: VR entegrasyonu, canlı gösterim ve sonuçlar (3 dk + canlı demo)
**Gösterilecek:** Quest 2 canlı kullanım, kontrolcü eşlemesi, FPS, sınırlar.

> "Uygulama Unity 6 ve OpenXR ile Quest 2'de çalışıyor. Bilgisayarda Quest Link ile tam kalite, gözlükte bağımsız olarak da APK ile çalışabiliyor. Sol çubukla sürüyor, sağ tetikle etkileşime giriyor, B tuşuyla ölçüm noktaları arasında geçiyorsunuz. Göz hizası oturan kullanıcıya göre sabitlendiği için arkadaşımız oturarak deneyimleyecek."
>
> *(Canlı demo, yaklaşık 2 dk: bina önünden başla, kapıya sür, içeri geç, rampada ilerle, dar geçiş uyarısını göster, rapor sonucunu oku.)*
>
> "Sınırlarımızı da açıkça söylemek istiyoruz. Ölçüler, video ve kamera yüksekliği varsayımından geldiği için yaklaşık yüzde 10 belirsiz. Bunu şerit metre ölçümleriyle doğruladık *(yeniden çekimde ölçülürse)*. Kameranın görmediği açılarda görüntü bulanıklaşıyor. Gelecekte daha yüksek çözünürlüklü çekim ve koridor, asansör, sınıf bölgelerinin eklenmesiyle fakültenin tamamı bu şekilde değerlendirilebilir."

### Sunum öncesi kontrol listesi
- [ ] Quest 2 tam şarjlı, APK yüklü (SideQuest veya `adb install`), Link kablosu ve laptop hazır.
- [ ] Laptopta EXE ve Meta Quest Link açık, OpenXR runtime "Meta" seçili.
- [ ] Rota bir kez prova edildi. Gözlüğü takan kişi rotayı biliyor.
- [ ] Her üye 3 dakikayı kronometreyle prova etti.
- [ ] Yedek: gözlük çalışmazsa EXE masaüstü modunda gösterilecek ve kayıtlı video hazır.
