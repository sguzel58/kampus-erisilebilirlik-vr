using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Campus
{
    // Doğrulama: KampusErisim.exe -autoshot <klasör> [-autoscene RealCampus]
    // Splat yüklenince rota boyunca oturma yüksekliğinden görüntüler kaydeder ve uygulamayı kapatır.
    public sealed class AutoShot : MonoBehaviour
    {
        string dir;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args=System.Environment.GetCommandLineArgs();
            string dir=null,scene="RealCampus";
            for(int i=0;i<args.Length-1;i++)
            {
                if(args[i]=="-autoshot")dir=args[i+1];
                if(args[i]=="-autoscene")scene=args[i+1];
            }
            if(dir==null)return;
            var go=new GameObject("AutoShot");DontDestroyOnLoad(go);
            var s=go.AddComponent<AutoShot>();s.dir=dir;
            if(SceneManager.GetActiveScene().name!=scene)SceneManager.LoadScene(scene);
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(1);
            var app=FindFirstObjectByType<CampusApp>();
            var log=new System.Text.StringBuilder();
            if(app)app.portalsEnabled=false;   // bölge geçişi yalnız geçiş testinde açılır
            float t=0;
            while(app && app.world.splats && app.world.splats.isLoading && t<60){t+=Time.unscaledDeltaTime;yield return null;}
            if(app && app.world.splats)log.AppendLine($"splat {app.world.SplatCount} hata {app.world.splats.loadError}");
            var argv=System.Environment.GetCommandLineArgs();
            if(app && System.Array.IndexOf(argv,"-nofloor")>=0 && app.world.floorVisual)app.world.floorVisual.SetActive(false);
            if(app && System.Array.IndexOf(argv,"-nosplat")>=0 && app.world.splats)app.world.splats.enabled=false;
            if(app && System.Array.IndexOf(argv,"-nochair")>=0)foreach(var r in app.chair.GetComponentsInChildren<Renderer>())r.enabled=false;
            log.AppendLine($"durum {app?.world.status} gpu {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}");
            { int fr=0; float t0=Time.realtimeSinceStartup; while(Time.realtimeSinceStartup-t0<5){fr++;yield return null;} log.AppendLine($"FPS (5 sn, {Screen.width}x{Screen.height}): {fr/(Time.realtimeSinceStartup-t0):0.0}"); }
            if(app)
            {
                var path=app.world.plan?.markers;
                int n=0;
                foreach(var yaw in new[]{0f,-35f,35f,180f})
                {
                    app.chair.Place(app.world.start,app.world.startYaw+yaw);
                    Look(app,6,0);
                    yield return Shot(app,$"{n++:00}_baslangic_{yaw}",log);
                }
                app.chair.Place(app.world.start,app.world.startYaw);
                foreach(var look in new[]{new Vector3(58,0,0),new Vector3(42,-62,0),new Vector3(40,70,0)})
                {
                    Look(app,look.x,look.y);
                    yield return Shot(app,$"{n++:00}_sandalye_{look.x:0}_{look.y:0}",log);
                }
                foreach(var s in app.world.stations)
                {
                    app.JumpTo(s);
                    Look(app,6,0);
                    yield return Shot(app,$"{n++:00}_{s.id.Split(' ')[0]}",log);
                }
                // rota boyunca ileri sürüş: fizik çalışıyor mu?
                app.chair.Place(app.world.start,app.world.startYaw);
                Vector3 p0=app.chair.transform.position;
                for(int i=0;i<500;i++)app.chair.Advance(new Drive{throttle=1},.02f);
                log.AppendLine($"10 sn ileri sürüş: {(app.chair.transform.position-p0).magnitude:0.00} m, engel {app.chair.obstacle}");
                yield return Shot(app,$"{n++:00}_surus_sonu",log);
                // çekim rotasını izleyerek sür (kullanıcının yapacağı gibi): fizik + rapor tetiklenmesi
                var route=app.world.plan?.route;
                if(route!=null && route.Length>1)
                {
                    app.portalsEnabled=false;
                    app.chair.Place(route[0],app.world.startYaw);
                    int reached=0,blocked=0;string lastBlock=null;
                    foreach(var w in route)
                    {
                        for(int i=0;i<400;i++)
                        {
                            Vector3 to=w-app.chair.transform.position;to.y=0;
                            if(to.magnitude<.35f){reached++;break;}
                            float ang=Vector3.SignedAngle(app.chair.transform.forward,to,Vector3.up);
                            app.chair.Advance(new Drive{throttle=Mathf.Abs(ang)>60?.3f:1,steer=Mathf.Clamp(ang/25,-1,1)},.02f);
                            if(app.chair.obstacle!=null){blocked++;lastBlock=app.chair.obstacle;break;}
                            if(i%10==0)yield return null;   // CampusApp.Scan çalışsın (rapor kaydı)
                        }
                    }
                    log.AppendLine($"rota sürüşü: {reached}/{route.Length} ara nokta, {blocked} engel ({lastBlock}), son {app.chair.transform.position:F2}");
                    // rota üzerinde aşağı/yana bakışlar (kullanıcının sık baktığı açılar)
                    for(int k=2;k<route.Length;k+=Mathf.Max(1,route.Length/4))
                    {
                        if(!app)break;
                        Vector3 dir=route[Mathf.Min(k+1,route.Length-1)]-route[k];
                        app.chair.Place(route[k],Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg);
                        foreach(var look in new[]{new Vector2(48,35),new Vector2(48,-35),new Vector2(10,60)})
                        {
                            Look(app,look.x,look.y);
                            yield return Shot(app,$"{n++:00}_rota{k}_{look.x:0}_{look.y:0}",log);
                        }
                    }
                    if(app)yield return Shot(app,$"{n++:00}_rota_sonu",log);
                }
                if(app && app.world.plan?.portals!=null)
                {
                    app.portalsEnabled=true;
                    string before=SceneManager.GetActiveScene().name;
                    yield return new WaitForSecondsRealtime(3);
                    log.AppendLine($"bölge geçişi: {before} -> {SceneManager.GetActiveScene().name}");
                    var next=FindFirstObjectByType<CampusApp>();
                    if(next && next!=app)
                    {
                        yield return new WaitForSecondsRealtime(4);
                        log.AppendLine($"yeni bölge: {next.world.status}, başlangıç {next.chair.transform.position:F2}");
                        Look(next,6,0);
                        yield return Shot(next,$"{n++:00}_gecis_sonrasi",log);
                    }
                }
                var cur=FindFirstObjectByType<CampusApp>(); if(cur)cur.EvaluateAll();
                var rep=SessionReport.Current;
                log.AppendLine($"rapor: {rep.findings.Count} bulgu, {rep.performance.Count} performans satırı");
                foreach(var f in rep.findings)log.AppendLine($"  {f.id} {f.type} ölçülen {f.measured} referans {f.reference} {f.physical}");
                log.AppendLine(rep.Text());
                try{log.AppendLine("JSON: "+rep.Export());}catch(System.Exception e){log.AppendLine("JSON hata: "+e.Message);}
            }
            File.WriteAllText(Path.Combine(dir,"log.txt"),log.ToString());
            Application.Quit();
        }
        static void Look(CampusApp app,float pitch,float yaw){app.desktop.pitch=pitch;app.desktop.yaw=yaw;app.desktop.Look(app.eye.transform,Vector2.zero);}
        IEnumerator Shot(CampusApp app,string name,System.Text.StringBuilder log)
        {
            for(int i=0;i<8;i++)yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));
            log.AppendLine($"{name}: {app.chair.transform.position:F2} yaw {app.chair.transform.eulerAngles.y:0}");
            yield return null;
        }
    }
}
