using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Campus
{
    [Serializable]
    public sealed class Finding
    {
        public string id, source, type, zone, measured, reference, physical, standard, description, improvement, person, advice;
        public bool personPass, standardPass;
        public Vector3 position;
    }

    [Serializable]
    public sealed class Trial
    {
        public string id, expected, actual, setup;
        public bool match;
    }

    // Kişiye özel uygunluk raporu: güzergâhtaki her ölçüm noktası bu bireyin ölçülerine göre değerlendirilir;
    // geçemediği/erişemediği yerler için alanın nasıl düzenlenmesi gerektiği yazılır.
    [Serializable]
    public sealed class SessionReport
    {
        public Profile profile;
        public List<Finding> findings = new List<Finding>();
        public List<Trial> trials = new List<Trial>();
        public string createdUtc = DateTime.UtcNow.ToString("o");
        public string standardStatus = "Referans değerler TS 9111 yaklaşık değerleridir; ölçüler çekimden çıkarıldı (ölçek ±%10).";
        public List<string> performance = new List<string>();
        public static SessionReport Current = new SessionReport();
        public static readonly string[] Names={"Kapı","Koridor","Eşik","Merdiven","Rampa","Düğme","Kapı kolu","Manevra alanı","Sıra düzeni"};

        public int Blocking => findings.FindAll(f=>!f.personPass).Count;
        public int BelowStandard => findings.FindAll(f=>f.personPass && !f.standardPass).Count;
        public int Suitable => findings.FindAll(f=>f.personPass && f.standardPass).Count;
        public string Summary(Profile p)
        {
            if(findings.Count==0)return "Henüz değerlendirilen nokta yok.";
            string verdict=Blocking==0?"bu güzergâhı kullanabilir":"bu güzergâhı düzenleme yapılmadan kullanamaz";
            return $"{p.person} {verdict}: {Blocking} engel, {BelowStandard} standart altı, {Suitable} uygun nokta.";
        }

        public bool Record(string source, Station s, Assessment a, AccessibilityEngine rules, Profile p)
        {
            profile=p;
            string measured = s.kind==Kind.Ramp ? s.value.ToString("0.##")+"°" : AccessibilityEngine.Cm(s.value);
            string person = rules.ForPerson(s.kind,s.value);
            var old=findings.Find(f=>f.id==s.id && f.source==source);
            if (old!=null && old.measured==measured && old.person==person) return false;
            if (old!=null) findings.Remove(old);   // profil değiştiyse güncel değerlendirme
            findings.Add(new Finding {id=s.id,source=source,zone=s.zone,position=s.position,
                type=Names[(int)s.kind],measured=measured,reference=a.rule,
                physical=a.pass?"Geçebilir":"Engelli",person=person,personPass=a.pass,standardPass=a.referenceMet,
                standard="Standart (TS 9111 yaklaşık) "+(a.referenceMet?"uygun":"uygun değil"),
                description=a.description,improvement=a.fix,advice=rules.Advice(s.kind,s.value)});
            return true;
        }

        // JSON (makine) + okunabilir metin raporu (kişi ve yönetim için)
        public string Export()
        {
            string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dir=Application.persistentDataPath;
            File.WriteAllText(Path.Combine(dir,$"Kampus-{stamp}.json"),JsonUtility.ToJson(this,true));
            string txt=Path.Combine(dir,$"Kampus-Uygunluk-{stamp}.txt");
            File.WriteAllText(txt,Text(),new UTF8Encoding(true));
            return txt;
        }
        public string Text()
        {
            var p=profile??new Profile();
            var b=new StringBuilder();
            b.AppendLine("KAMPÜS ERİŞİLEBİLİRLİK • KİŞİYE ÖZEL UYGUNLUK RAPORU");
            b.AppendLine($"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}");
            b.AppendLine();
            b.AppendLine($"Kişi: {p.person}");
            b.AppendLine($"Sandalye: {AccessibilityEngine.Cm(p.width)} en × {AccessibilityEngine.Cm(p.length)} boy • göz hizası {AccessibilityEngine.Cm(p.eye)}");
            b.AppendLine($"Erişim aralığı: {AccessibilityEngine.Cm(p.low)} – {AccessibilityEngine.Cm(p.high)} • aşabildiği eşik {AccessibilityEngine.Cm(p.StepLimit)} • çıkabildiği eğim {p.maxSlope:0.#}°");
            b.AppendLine();
            b.AppendLine("SONUÇ: "+Summary(p));
            b.AppendLine(standardStatus);
            b.AppendLine();
            foreach(var group in new[]{("KİŞİ İÇİN ENGEL (düzenleme şart)",0),("KİŞİ GEÇEBİLİR, STANDART ALTI",1),("UYGUN",2)})
            {
                var list=findings.FindAll(f=>group.Item2==0?!f.personPass:group.Item2==1?f.personPass&&!f.standardPass:f.personPass&&f.standardPass);
                if(list.Count==0)continue;
                b.AppendLine($"— {group.Item1} ({list.Count}) —");
                foreach(var f in list)
                {
                    b.AppendLine($"[{f.zone}] {f.id} • {f.type} • konum ({f.position.x:0.0}, {f.position.z:0.0}) m");
                    b.AppendLine($"   Ölçülen {f.measured} • referans {f.reference} • {f.person}");
                    b.AppendLine($"   Öneri: {f.advice}");
                }
                b.AppendLine();
            }
            return b.ToString();
        }
    }
}
