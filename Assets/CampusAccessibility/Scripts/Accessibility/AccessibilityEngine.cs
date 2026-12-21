using System;

namespace Campus
{
    [Serializable]
    // Kişi profili: değerlendirme bu bireyin kendi ölçülerine göre yapılır (sandalye, erişim, aşabildiği eşik/eğim).
    // door/aisle/slope/lip/turnSpace ise karşılaştırma için standart referans değerleridir (TS 9111 yaklaşık).
    public sealed class Profile
    {
        public string person="Kullanıcı";
        public float width=.68f, length=1.06f, weight=95, speed=1.65f;
        public float acceleration=1.15f, deceleration=.8f, brake=4.5f, turnRadius=.76f;
        public float wheelRadius=.31f, casterRadius=.09f, step=.025f, maxSlope=8;
        public float eye=1.15f, eyeMin=1.1f, eyeMax=1.2f, low=.4f, high=1.2f, reach=1.18f;
        public float turnSpace=1.5f, door=.90f, aisle=1.2f, slope=5, lip=.02f, clearance=.015f;
        public float StepLimit => Math.Min(step,casterRadius*.5f);
        public float WheelEnvelope => (float)Math.Sqrt(width*width+length*length)+2*clearance;
    }

    public enum Kind { Door, Corridor, Threshold, Stairs, Ramp, Button, Handle, Space, Furniture }

    public struct Assessment
    {
        public bool pass, referenceMet;
        public string rule, description, fix;
    }

    public sealed class AccessibilityEngine
    {
        readonly Profile p;
        public AccessibilityEngine(Profile profile) { p=profile; }

        public bool Reachable(float height, float horizontal)
            => height>=p.low && height<=p.high && horizontal<=p.reach;

        public Assessment Evaluate(Kind kind, float value)
        {
            bool wide = value >= p.width+2*p.clearance;
            switch(kind)
            {
                case Kind.Door:
                    return Result(wide,value>=p.door,Min(p.door),"Kapı açıklığı yetersiz.","Net açıklığı genişletin.");
                case Kind.Corridor:
                    return Result(wide,value>=p.aisle,Min(p.aisle),"Koridor dar.","Geçiş yolunu genişletin.");
                case Kind.Furniture:
                    return Result(wide,value>=p.aisle,Min(p.aisle),"Sıralar arasındaki geçiş dar.","Sıraları yeniden düzenleyin.");
                case Kind.Threshold:
                    return Result(value<=p.StepLimit,value<=p.lip,"≤ "+Cm(p.lip),"Kapı eşiği yüksek.","Eşiği alçaltın.");
                case Kind.Stairs:
                    return Result(false,false,"Basamaksız rota","Merdiven sandalye ile aşılamaz.","Rampa veya asansör sağlayın.");
                case Kind.Ramp:
                    return Result(value<=p.maxSlope,value<=p.slope,"≤ "+p.slope+"°","Rampa eğimi sınırı aşıyor.","Rampa boyunu artırın.");
                case Kind.Space:
                    // Necessary static fit only. Actual swept path is checked by the motor.
                    return Result(value>=p.WheelEnvelope,value>=p.turnSpace,Min(p.turnSpace),"Manevra alanı yetersiz.","Boş alanı genişletin.");
                default:
                    bool reach=Reachable(value,0);
                    return Result(reach,reach,Cm(p.low)+" – "+Cm(p.high),
                        (kind==Kind.Button?"Düğme":"Kapı kolu")+" erişim yüksekliğinin dışında.","Kontrolü erişim aralığına taşıyın.");
            }
        }
        // Bu kişi için sonuç cümlesi
        public string ForPerson(Kind kind,float value)
        {
            bool ok=Evaluate(kind,value).pass;
            bool reach=kind==Kind.Button||kind==Kind.Handle;
            return p.person+": "+(reach?(ok?"erişebilir":"erişemez"):(ok?"geçebilir":"geçemez"));
        }
        // Alanın bu kişi için düzenlenmesi: ne kadar değişmeli (önce kişinin ihtiyacı, sonra standart)
        public string Advice(Kind kind,float value)
        {
            float need=p.width+2*p.clearance;
            switch(kind)
            {
                case Kind.Door: case Kind.Corridor: case Kind.Furniture:
                {
                    float std=kind==Kind.Door?p.door:p.aisle;
                    string what=kind==Kind.Door?"Kapı net açıklığı":kind==Kind.Corridor?"Geçiş genişliği":"Sıralar arası geçiş";
                    if(value<need) return $"{what} {Cm(value)}; bu kişinin sandalyesi için en az {Cm(need)} gerekir → {Cm(need-value)} genişletilmeli (standart {Cm(std)}).";
                    if(value<std) return $"Kişi geçebilir ({Cm(value-need)} pay). Standart için {Cm(std-value)} genişletme önerilir.";
                    return "Uygun, düzenleme gerekmez.";
                }
                case Kind.Threshold:
                    if(value>p.StepLimit) return $"Eşik {Cm(value)}; bu kişi en fazla {Cm(p.StepLimit)} aşabilir → eşik kaldırılmalı veya eğimli geçiş parçası konmalı.";
                    if(value>p.lip) return $"Kişi aşabilir. Standart için eşik {Cm(p.lip)} altına indirilmeli.";
                    return "Uygun.";
                case Kind.Ramp:
                    if(value>p.maxSlope) return $"Eğim {value:0.#}°; bu kişi en fazla {p.maxSlope:0.#}° çıkabilir → rampa uzatılarak eğim {p.maxSlope:0.#}° altına indirilmeli (standart {p.slope:0.#}°).";
                    if(value>p.slope) return $"Kişi çıkabilir. Standart için eğim {p.slope:0.#}° altına indirilmeli.";
                    return "Uygun.";
                case Kind.Stairs:
                    return "Basamaklı geçiş bu kişi için aşılamaz → rampa veya asansör ile alternatif güzergâh gerekli.";
                case Kind.Space:
                    if(value<p.WheelEnvelope) return $"Boş alan {Cm(value)}; sandalyenin dönmesi için en az {Cm(p.WheelEnvelope)} gerekir.";
                    if(value<p.turnSpace) return $"Kişi manevra yapabilir. Standart dönüş dairesi için {Cm(p.turnSpace)} gerekir.";
                    return "Uygun.";
                default:
                    if(value>p.high) return $"Yükseklik {Cm(value)}; bu kişi en fazla {Cm(p.high)} uzanabilir → {Cm(value-p.high)} alçaltılmalı.";
                    if(value<p.low) return $"Yükseklik {Cm(value)}; bu kişi en az {Cm(p.low)} yüksekliğe uzanabilir → {Cm(p.low-value)} yükseltilmeli.";
                    return "Uygun.";
            }
        }
        static string Min(float n) => "≥ "+Cm(n);
        public static string Cm(float n) => (100*n).ToString("0.#")+" cm";
        static Assessment Result(bool pass,bool met,string rule,string reason,string fix)
            => new Assessment {pass=pass,referenceMet=met,rule=rule,fix=fix,
                description=!pass ? reason+" Fiziksel sınır aşıldı." : !met ? reason+" Erişilebilirlik referansı karşılanmıyor." : "Profil sınırları içinde."};
    }

    public static class Motion
    {
        public static float Speed(Profile p,float current,float throttle,bool brake,float dt)
        {
            float target=brake ? 0 : throttle*p.speed;
            float rate=brake ? p.brake : throttle==0 ? p.deceleration : p.acceleration*95/p.weight;
            return current+Math.Sign(target-current)*Math.Min(Math.Abs(target-current),rate*dt);
        }
        public static float Yaw(float travel,float steering,float radius)
            => travel*steering*57.29578f/Math.Max(.1f,radius);
    }
}
