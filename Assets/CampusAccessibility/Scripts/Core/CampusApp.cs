using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System;

namespace Campus
{
    public sealed partial class CampusApp : MonoBehaviour
    {
        public string mode;
        public CampusBuilder world;
        public WheelchairController chair;
        public Profile profile;
        public Camera eye;
        public AccessibilityEngine rules;
        public readonly DesktopInput desktop=new DesktopInput();
        readonly SeatedXR xr=new SeatedXR();
        static Profile shared;
        static bool requestXR;
        static float sensitivity=.12f,comfort=.65f;
        SessionReport report=>SessionReport.Current;
        Station nearby;
        int stationIndex=-1;
        readonly System.Collections.Generic.HashSet<Station> assessed=new System.Collections.Generic.HashSet<Station>();
        Control focus;
        string zone,notice,lastBlock;
        float noticeUntil,elapsed,fps,frames,interval,lost,sampleDuration,sampleFrames;
        bool debug;
        string panel="";
        TextMesh xrHud;
        bool menu=>mode=="MainMenu";
        bool paused=>menu||panel!=""||!world.available;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            shared=null;requestXR=false;
            SessionReport.Current=new SessionReport();
        }
        void Awake()
        {
            if(string.IsNullOrEmpty(mode)) mode=gameObject.scene.name;
            if(shared==null)
            {
                var json=Resources.Load<TextAsset>("Profile");
                shared=json?JsonUtility.FromJson<Profile>(json.text):new Profile();
            }
            profile=shared;
            rules=new AccessibilityEngine(profile);
            desktop.sensitivity=sensitivity;
            world=new CampusBuilder(transform,mode);
            world.Build();
            var prefab=Resources.Load<GameObject>("Prefabs/Wheelchair/Chair");
            GameObject seat=prefab?Instantiate(prefab):new GameObject();
            seat.name="Tekerlekli sandalye";
            seat.transform.SetParent(transform,false);
            world.chair=chair=seat.AddComponent<WheelchairController>();
            chair.Initialize(profile);
            chair.Place(world.start,world.startYaw);
            eye=new GameObject("Oturma kamerası").AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.clearFlags=CameraClearFlags.SolidColor;
            // Çekilmemiş yönler (kameranın hiç bakmadığı arka taraf) siyah boşluk yerine iç mekân tonunda görünür
            eye.backgroundColor=mode=="BinaOnu"?new Color(.66f,.74f,.82f):world.scanned?new Color(.17f,.145f,.12f):new Color(.64f,.81f,.91f);
            eye.nearClipPlane=.045f;eye.farClipPlane=120;eye.fieldOfView=72;
            eye.transform.SetParent(chair.transform,false);
            eye.transform.localPosition=Vector3.up*profile.eye;
            eye.gameObject.AddComponent<AudioListener>();
            if(world.scanned && !menu)
            {
                // Göz hizasında yumuşak dolgu ışığı: aşağı bakınca sandalye ve kucak görünür olsun
                var fill=new GameObject("Dolgu ışığı").AddComponent<Light>();
                fill.transform.SetParent(eye.transform,false);
                fill.transform.localPosition=new Vector3(0,.15f,.25f);
                fill.type=LightType.Point;fill.range=2.2f;fill.intensity=.9f;fill.color=new Color(1,.93f,.82f);
                fill.shadows=LightShadows.None;
            }
            if(menu)
            {
                // Menü arka planı: gerçek taramanın başlangıç noktasından oturma yüksekliğinde görünüm
                eye.transform.SetParent(transform,false);
                eye.transform.position=world.start+Vector3.up*profile.eye;
                eye.transform.rotation=Quaternion.Euler(4,world.startYaw-14,0);
                seat.transform.position=Vector3.down*5;
            }
            // Quest (Android) derlemesinde menü atlanır: VR doğrudan gerçek sahnede başlar.
            if(Application.isMobilePlatform && !menu)requestXR=true;
            if(!world.available)panel="Duraklat";
            if(menu)realReady=world.available && Resources.Load<TextAsset>("RealPlan");
            SetCursor();
        }
        void Start()
        {
            if(!menu && requestXR)
            {
                requestXR=false;
                if(xr.Start())
                {
                    chair.comfort=comfort;
                    xrHud=new GameObject("XR bilgi").AddComponent<TextMesh>();
                    xrHud.transform.SetParent(eye.transform,false);
                    xrHud.transform.localPosition=new Vector3(0,-.25f,1.2f);
                    xrHud.anchor=TextAnchor.MiddleCenter;xrHud.fontSize=48;xrHud.characterSize=.0037f;
                }
                else Notify("OpenXR yükleyicisi yok. PC kontrolü etkin.");
            }
        }
        void OnEnable(){Application.onBeforeRender+=BeforeRender;}
        void OnDisable(){Application.onBeforeRender-=BeforeRender;}
        void BeforeRender()
        {
            if(xr.active && eye)xr.Track(eye.transform,profile.eye);
        }
        void OnDestroy()
        {
            xr.Stop();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void SetCursor()
        {
            Cursor.visible=paused;
            Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;
            chair.paused=paused;
        }
        void Switch(string next)
        {
            panel=panel==next?"":next;
            scroll=Vector2.zero;
            SetCursor();
        }
        void Load(string next,bool vr=false)
        {
            requestXR=vr;
            SceneManager.LoadScene(next);
        }
        void Notify(string text)
        {
            notice=text;noticeUntil=Time.unscaledTime+3.5f;
        }
        string Prompt()
        {
            if(!world.available)return world.status;
            if(Time.unscaledTime<noticeUntil)return notice;
            if(chair.obstacle!=null && focus==null)return chair.obstacle+" • İlerleme engellendi.";
            if(focus==null)return "";
            return (xr.active?"Tetik":"E")+"  /  "+focus.title+"   "+(focus.CanUse(rules,chair.transform.position)?"":"• Menzil dışında");
        }
        void Update()
        {
            interval+=Time.unscaledDeltaTime;frames++;
            if(interval>.4f){fps=frames/interval;frames=interval=0;}
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.escapeKey.wasPressedThisFrame)Switch(panel!=""?panel:menu?"":"Duraklat");
                if(k.f2Key.wasPressedThisFrame)Switch("Rapor");
                if(!menu && k.f1Key.wasPressedThisFrame)debug=!debug;
                if(!menu && world.available && k.f3Key.wasPressedThisFrame)Switch("Noktalar");
            }
            if(menu)return;
            if(xr.active)
            {
                lost=xr.Tracked()?0:lost+Time.unscaledDeltaTime;
                if(lost>4)
                {
                    xr.Stop();chair.comfort=1;
                    if(sampleDuration<10)sampleDuration=sampleFrames=0;
                    eye.transform.localPosition=Vector3.up*profile.eye;
                    desktop.Center(eye.transform);
                    xrHud.gameObject.SetActive(false);
                    Notify("Başlık algılanmadı. PC kontrolü etkin.");
                }
            }
            if(!world.available && panel=="")Switch("Duraklat");
            if(paused)return;
            elapsed+=Time.deltaTime;
            if(world.scanned && sampleDuration<10)
            {
                sampleDuration+=Time.unscaledDeltaTime;sampleFrames++;
                if(sampleDuration>=10)report.performance.Add($"{mode} • {(xr.active?"XR":"PC")} • 10 sn ortalama {sampleFrames/sampleDuration:0.0} FPS • {world.SplatCount} Gaussian");
            }
            chair.command=xr.active?xr.Read():desktop.Read(eye.transform);
            if(xr.active && xr.NextPressed() && world.stations.Count>0)
            {
                stationIndex=(stationIndex+1)%(world.stations.Count+1);
                JumpTo(stationIndex==world.stations.Count?new Station{spawn=world.start,yaw=world.startYaw}:world.stations[stationIndex]);
                Notify(stationIndex==world.stations.Count?"Başlangıç noktası":world.stations[stationIndex].id);
            }
            if(xr.active)xr.Track(eye.transform,profile.eye);
            var lift=world.lift;
            if(lift!=null)
            {
                lift.Tick(chair,Time.deltaTime);
                chair.paused=lift.moving && lift.rider;
            }
            Scan();
            Portals();
            focus=Control.Focus(world.controls,eye.transform,chair.transform.position);
            if(chair.command.use && !chair.paused)Use();
            if(xr.active)xrHud.text=Prompt()+"\n"+zone+"   /   "+Mathf.Abs(chair.speed).ToString("0.0")+" m/s";
        }
        public void Use()
        {
            if(focus==null){Notify("Kontrole yaklaşın ve ona bakın.");return;}
            var s=focus.station;
            if(!focus.CanUse(rules,chair.transform.position))
            {
                var result=rules.Evaluate(s.kind,s.value);
                report.Record(mode,s,result,rules,profile);
                Notify(result.pass?"Biraz daha yaklaşın.":result.description);
                return;
            }
            Notify(focus.invoke());
        }
        void Scan()
        {
            Vector3 p=chair.transform.position;
            zone=world.status;
            nearby=null;
            float min=2.2f;
            foreach(var s in world.stations)
            {
                float d=s.Distance(p);
                if(d<min){min=d;nearby=s;}
                if(d>1.22f || Mathf.Abs(s.spawn.y-p.y)>1.6f)continue;
                if(s.zone=="Asansör kabini" && world.lift!=null && !world.lift.Inside(p))continue;
                if(!assessed.Add(s))continue;
                var a=rules.Evaluate(s.kind,s.value);
                if(report.Record(mode,s,a,rules,profile))Notify(a.pass&&a.referenceMet?s.id+" • uygun":rules.ForPerson(s.kind,s.value)+" • "+a.description);
            }
            if(chair.obstacle!=null && lastBlock!=chair.obstacle)
            {
                string message=chair.obstacle+" • İlerleme engellendi.";
                if(nearby!=null && min<1.4f)
                {
                    var a=rules.Evaluate(nearby.kind,nearby.value);
                    if(!a.pass)message=a.description;
                }
                if(Time.unscaledTime>=noticeUntil || message!=notice)Notify(message);
            }
            lastBlock=chair.obstacle;
        }
        bool leaving;
        public bool portalsEnabled=true;
        // Bölge geçişi: sandalye kapı noktasına gelince bilgi verilir ve sonraki bölge yüklenir (rapor korunur)
        void Portals()
        {
            var list=world.plan?.portals;
            if(leaving||list==null||!portalsEnabled)return;
            foreach(var p in list)
            {
                Vector3 d=p.position-chair.transform.position;d.y=0;
                if(d.magnitude>p.radius)continue;
                leaving=true;Notify(p.label);
                StartCoroutine(Leave(p.target));
                return;
            }
        }
        System.Collections.IEnumerator Leave(string target)
        {
            chair.paused=true;
            yield return new WaitForSecondsRealtime(1.4f);
            Load(target,xr.active);
        }
        // Bölgedeki tüm ölçüm noktalarını bu kişinin profiline göre değerlendirir (gezmeden tam rapor)
        public void EvaluateAll()
        {
            foreach(var s in world.stations){assessed.Add(s);report.Record(mode,s,rules.Evaluate(s.kind,s.value),rules,profile);}
        }
        public void JumpTo(Station s)
        {
            if(!world.available)return;
            if(world.lift!=null && world.lift.moving){Notify("Asansörün durmasını bekleyin.");return;}
            Vector3 spawn=s.spawn;
            if(s.zone=="Asansör kabini" && world.lift!=null){spawn.y=world.lift.y;world.lift.SetGates(true);}
            chair.Place(spawn,s.yaw);
            desktop.Center(eye.transform);
            panel="";SetCursor();noticeUntil=0;
        }

    }
}
