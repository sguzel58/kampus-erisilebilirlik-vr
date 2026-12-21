using System;
using UnityEngine;
using UnityEngine.Profiling;

namespace Campus
{
    public sealed partial class CampusApp
    {
        static readonly Color Navy=new Color(.041f,.112f,.159f,.96f),Mint=new Color(.26f,.88f,.76f),
            Soft=new Color(.75f,.83f,.87f),Tile=new Color(.103f,.21f,.26f,.98f),Gold=new Color(1,.73f,.34f);
        Vector2 scroll;
        string exportInfo="";
        Profile changes;
        float width,height;
        bool realReady;
        GUIStyle textStyle,buttonStyle;
        void Fill(Rect rect,Color color)
        {
            GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(float x,float y,float w,string text,int size=16,Color? color=null,bool bold=false,float h=30)
        {
            textStyle.normal.textColor=color??Color.white;textStyle.fontSize=size;
            textStyle.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            GUI.Label(new Rect(x,y,w,h),text,textStyle);
        }
        bool Button(float x,float y,float w,string label,bool primary=false,float h=42)
        {
            var rect=new Rect(x,y,w,h);
            bool hot=rect.Contains(Event.current.mousePosition);
            Fill(rect,primary?(hot?Color.white:Mint):(hot?new Color(.15f,.34f,.39f):Tile));
            buttonStyle.normal.textColor=primary?Navy:Color.white;
            buttonStyle.hover.textColor=buttonStyle.active.textColor=buttonStyle.normal.textColor;
            return GUI.Button(rect,label,buttonStyle);
        }
        void OnGUI()
        {
            if(eye==null)return;
            if(textStyle==null)
            {
                textStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true};
                buttonStyle=new GUIStyle(GUIStyle.none){alignment=TextAnchor.MiddleCenter,fontSize=16,fontStyle=FontStyle.Bold};
            }
            float scale=Mathf.Min(Screen.width/1180f,Screen.height/720f);
            width=Screen.width/scale;height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            if(menu)Menu();
            else Hud();
            if(panel!="")Overlay();
        }
        void Menu()
        {
            float y=(height-680)/2;
            Fill(new Rect(0,0,478,height),Navy);
            Fill(new Rect(44,y+26,36,5),Mint);
            Text(44,y+42,390,"KAMPÜS     /     ERİŞİLEBİLİRLİK DENEYİMİ",14,Mint,true);
            Text(44,y+78,390,"Kampüsü başka bir\naçıdan keşfet.",36,null,true,98);
            Text(44,y+181,385,"Tekerlekli sandalye ile girişten dersliğe uzanan rotayı deneyimleyin.",17,Soft,false,58);
            bool real=realReady;
            if(real)
            {
                string first=Resources.Load<TextAsset>("BinaOnuPlan")?"BinaOnu":"RealCampus";
                if(Button(44,y+255,390,"VR ile başlat  /  Quest Link     →",true,51))Load(first,true);
                if(Button(44,y+316,390,"Masaüstü modunda gez"))Load(first);
            }
            else Text(44,y+262,394,"Gerçek tarama verisi bulunamadı.",15,Gold);
            if(Button(44,y+368,390,"Erişilebilirlik raporu"))Switch("Rapor");
            if(Button(44,y+420,188,"Ayarlar"))Switch("Ayarlar");
            if(Button(244,y+420,190,"Proje hakkında"))Switch("Proje");
            Text(44,y+626,390,"V2.0     •     GERÇEK ÇEKİM  /  3D GAUSSIAN SPLATTING",13,Mint,true);
            Fill(new Rect(width-420,height-85,382,48),Navy);
            Text(width-400,height-77,361,"BUÜ MÜHENDİSLİK FAKÜLTESİ  /  GİRİŞ HOLÜ",16,Mint,true);
        }
        void Hud()
        {
            Fill(new Rect(24,24,357,84),Navy);
            Fill(new Rect(24,24,5,84),Mint);
            string tag=mode=="RealCampus"?"3DGS  /  VİDEO":mode=="BinaOnu"?"FOTOĞRAF  /  DERİNLİK":world.scanned?"3DGS ÖRNEK":"DEMO";
            Text(45,31,310,tag+"     /     "+(xr.active?"OPENXR":"PC"),14,Mint,true);
            Text(45,61,325,zone??world.status??"",19,null,true);
            Fill(new Rect(width-404,24,380,84),Navy);
            Text(width-385,31,360,"HIZ                       SÜRE                   ENGEL",13,Soft,true);
            Text(width-385,61,125,Mathf.Abs(chair.speed).ToString("0.00")+" m/s",19,null,true);
            Text(width-253,61,125,TimeSpan.FromSeconds(elapsed).ToString(@"mm\:ss"),19,null,true);
            Text(width-122,61,90,report.findings.Count.ToString("00"),19,Gold,true);
            Fill(new Rect(width/2-3,height/2-3,6,6),Mint);
            string message=Prompt();
            if(!string.IsNullOrEmpty(message))
            {
                Fill(new Rect(width/2-332,height-139,664,56),Navy);
                Text(width/2-310,height-132,620,message,17,Gold,true,42);
            }
            Fill(new Rect(24,height-64,width-48,43),Navy);
            Text(42,height-57,width-82,"W S   Sürüş      A D   Hareketle dön      Fare   Bakış      E   Etkileşim      Space   Fren      F1   Veriler      F2   Rapor      F3   Test noktaları      Esc   Menü",15,Soft);
            if(debug)
            {
                string kind=nearby==null?"—":SessionReport.Names[(int)nearby.kind];
                string opening=nearby!=null && (nearby.kind==Kind.Door || nearby.kind==Kind.Corridor || nearby.kind==Kind.Furniture)?AccessibilityEngine.Cm(nearby.value):"—";
                Fill(new Rect(24,126,366,315),Navy);
                Text(43,137,338,"ÖLÇÜMLER     /     "+(xr.active?"OpenXR":"Masaüstü"),15,Mint,true);
                Text(43,170,338,$"{fps:0} FPS     {Profiler.GetTotalAllocatedMemoryLong()/1048576} MB     {world.SplatCount} splat\n"+
                    $"Göz hizası   {eye.transform.localPosition.y:0.00} m\nKonum   {chair.transform.position:F2}\nZemin   {chair.slope:0.0}°\n"+
                    $"Temas   {chair.obstacle??"—"}\nAçıklık   {opening}\nMenzil   {focus?.distance??0:0.00} / {profile.reach:0.00} m\nEngel   {kind}\n"+
                    $"Referans   {AccessibilityEngine.Cm(profile.turnSpace)}",16,Soft,false,248);
            }
        }
        void Overlay()
        {
            Fill(new Rect(0,0,width,height),new Color(0,0,0,.55f));
            GUI.BeginGroup(new Rect((width-904)/2,(height-628)/2,904,628));
            Fill(new Rect(0,0,904,628),Navy);
            Text(36,20,740,panel=="Noktalar"?"Test noktaları":panel,28,null,true,48);
            if(Button(750,24,120,"Kapat")){
                panel="";SetCursor();GUI.EndGroup();return;
            }
            switch(panel)
            {
                case "Rapor":Report();break;
                case "Noktalar":Points();break;
                case "Ayarlar":
                    sensitivity=desktop.sensitivity=Slider(40,123,"Fare hassasiyeti",sensitivity,.035f,.36f);
                    comfort=Slider(40,190,"VR hız çarpanı",comfort,.3f,1);
                    if(xr.active)chair.comfort=comfort;
                    Text(40,265,810,"Sandalye eni, uzunluğu, hızı ve göz hizası F3 panelinden değiştirilebilir. Erişim sınırları Profile.json dosyasındadır.",18,Soft,false,90);
                    break;
                case "Proje":
                    Text(40,100,815,"Tekerlekli sandalye bakış açısıyla kampüs erişilebilirliği",24,Mint,true,64);
                    Text(40,185,808,"Bursa Uludağ Üniversitesi Mühendislik Fakültesi giriş holü ve iç rampası telefon videosundan çekildi. Kareler COLMAP (SfM) ile konumlandırıldı, Brush ile 3D Gaussian Splatting modeli eğitildi ve aras-p Unity Gaussian Splatting eklentisiyle VR'da gösterilir.\n\nZemin çarpışması splat noktalarından çıkarılan yükseklik haritasıdır. Ölçek el kamerası yüksekliği varsayımına dayanır (yaklaşık ±%10). TS 9111 uygunluğu kesin olarak doğrulanmadı.",19,Soft,false,300);
                    break;
                default:
                    Text(36,95,820,world.available?"Deneyim duraklatıldı.":world.status,20,Soft);
                    if(world.available && Button(36,161,400,"Devam et",true))Switch(panel);
                    if(world.available && Button(36,219,400,"Test noktaları"))Switch("Noktalar");
                    if(Button(36,277,400,"Rapor"))Switch("Rapor");
                    if(Button(36,335,400,"Ayarlar"))Switch("Ayarlar");
                    if(Button(36,393,400,"Ana menü"))Load("MainMenu");
                    if(world.scanned && Button(36,451,400,xr.active?"PC moduna dön":"VR ile yeniden yükle"))Load(mode,!xr.active);
                    break;
            }
            GUI.EndGroup();
        }
        float Slider(float x,float y,string label,float val,float min,float max)
        {
            Text(x,y,330,label+"     "+val.ToString("0.00"),15,Soft);
            return GUI.HorizontalSlider(new Rect(x,y+32,320,18),val,min,max);
        }
        void Points()
        {
            if(Button(36,78,385,"Başlangıca dön"))JumpTo(new Station{spawn=world.start,yaw=world.startYaw});
            if(!string.IsNullOrEmpty(notice) && Time.unscaledTime<noticeUntil) Text(36,568,420,notice,14,Gold);
            scroll=GUI.BeginScrollView(new Rect(36,135,411,420),scroll,new Rect(0,0,380,world.stations.Count*49));
            int index=0;
            foreach(var station in world.stations)
                if(Button(0,49*index++,378,station.id+"   /   "+SessionReport.Names[(int)station.kind]))JumpTo(station);
            GUI.EndScrollView();
            // Kişi profili: değerlendirme bu bireyin ölçülerine göre yapılır
            changes??=JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile));
            const int x=489;
            Text(x,70,356,"KİŞİ PROFİLİ",18,Mint,true);
            Text(x,100,120,"Ad / kod",15,Soft);
            changes.person=GUI.TextField(new Rect(x+110,104,230,24),changes.person??"",40);
            changes.width=Slider(x,135,"Sandalye eni (m)",changes.width,.52f,.95f);
            changes.length=Slider(x,185,"Sandalye boyu (m)",changes.length,.9f,1.38f);
            changes.eye=Slider(x,235,"Oturma göz hizası (m)",changes.eye,1.0f,1.3f);
            changes.low=Slider(x,285,"Erişim alt sınırı (m)",changes.low,.2f,.7f);
            changes.high=Slider(x,335,"Erişim üst sınırı (m)",changes.high,.9f,1.5f);
            changes.step=Slider(x,385,"Aşabildiği eşik (m)",changes.step,.005f,.06f);
            changes.maxSlope=Slider(x,435,"Çıkabildiği eğim (°)",changes.maxSlope,3,12);
            if(Button(x,500,340,"Profili uygula ve yeniden yükle",true)){shared=changes;changes=null;Load(mode,xr.active);}
        }
        void Report()
        {
            Text(36,70,825,report.Summary(profile),17,report.Blocking>0?Gold:Mint,true);
            Text(36,96,825,report.standardStatus,13,Soft);
            float total=report.findings.Count*150+report.performance.Count*38+50;
            scroll=GUI.BeginScrollView(new Rect(36,122,833,365),scroll,new Rect(0,0,806,total));
            int y=0;
            foreach(var f in report.findings)
            {
                Color c=!f.personPass?Gold:!f.standardPass?new Color(.95f,.85f,.45f):Mint;
                Fill(new Rect(0,y,805,141),Tile);
                Fill(new Rect(0,y,5,141),c);
                Text(15,y+4,780,f.zone+"  /  "+f.id+"  •  "+f.type,16,Mint,true);
                Text(15,y+32,779,$"Ölçülen {f.measured}   •   referans {f.reference}   •   {f.person}",15,c,true);
                Text(15,y+60,779,"Öneri: "+f.advice,15,Soft,false,52);
                Text(15,y+112,779,$"Konum ({f.position.x:0.0}, {f.position.z:0.0}) m   •   {f.standard}",13,Soft);
                y+=150;
            }
            foreach(var result in report.performance){Text(0,y,796,result,15,Soft);y+=38;}
            if(y==0)Text(0,0,790,"Henüz değerlendirilen nokta yok. Güzergâhta ilerleyin veya aşağıdan tüm noktaları değerlendirin.",18,Soft,false,60);
            GUI.EndScrollView();
            if(!menu && Button(36,500,270,"Bu bölgenin tüm noktaları",true))EvaluateAll();
            if(Button(320,500,270,"Raporu kaydet (TXT + JSON)"))
            {
                try{exportInfo="Kaydedildi: "+report.Export();}catch(Exception e){exportInfo=e.Message;}
            }
            Text(36,550,819,exportInfo,14,Soft,false,60);
        }
    }
}