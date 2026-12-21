using System;
using UnityEngine;
using GaussianSplatting.Runtime;

namespace Campus
{
    [Serializable]
    public class SurveyPlan
    {
        public string title;
        public string splat;            // StreamingAssets altındaki PLY/SPZ yolu
        public string splatMobile;      // Quest / Android için seyreltilmiş dosya (boşsa splat)
        public Vector3 spawn,offset,rotation;
        public float spawnYaw;
        public float scale=1;
        public bool mirrorZ=true;       // COLMAP sağ elli -> Unity sol elli
        public Color floorColor=new Color(.80f,.74f,.64f);   // ayak altı zemin yamasının taban rengi (splat zemininden)
        public Heightmap floor;
        public Proxy[] colliders;
        public Marker[] markers;
        public Vector3[] route;         // çekim rotası (zemin seviyesinde), doğrulama sürüşü için
        public string photo;            // Resources altında fotoğraf derinlik yüzeyi klasörü (ör. Photos/giris)
        public string floorPhoto;       // Resources altında video karelerinden zemin ortofotosu (Tools/floor_ortho.py)
        public Portal[] portals;        // bölgeler arası geçiş (kapıdan girince sonraki sahne)
        [Serializable] public class Portal
        {
            public Vector3 position;
            public float radius=1.2f;
            public string target,label;
        }
        [Serializable] public class Proxy
        {
            public string name;
            public bool ground;
            public Vector3 center,size,euler;
        }
        [Serializable] public class Marker
        {
            public string id,zone;
            public Kind kind;
            public Vector3 position,spawn;
            public float value;
        }
        // Splat merkezlerinden çıkarılan zemin. NaN yerine -99: gözlenmeyen hücre (geçilemez).
        [Serializable] public class Heightmap
        {
            public float x0,z0,cell;
            public int cols,rows;
            public float[] h;
        }
    }

    public sealed partial class CampusBuilder
    {
        public GaussianSplatRenderer splats;
        public GameObject photoSurface;
        public SurveyPlan plan;
        public bool scanned=>splats||photoSurface;
        public int SplatCount => splats?splats.splatCount:0;
        void Survey()
        {
            bool real=source!="GaussianSplattingTest";
            string key=source=="MainMenu"||source=="RealCampus"?"RealPlan":source+"Plan";   // BinaOnu→BinaOnuPlan, KoridorA→KoridorAPlan
            var json=Resources.Load<TextAsset>(key);
            if(!json){available=false;status="Ölçüm planı ve 3DGS verisi bekleniyor.";return;}
            try
            {
                var p=plan=JsonUtility.FromJson<SurveyPlan>(json.text);
                bool hasFloor=p.floor!=null && p.floor.h!=null && p.floor.h.Length==p.floor.cols*p.floor.rows && p.floor.cols>1;
                if(string.IsNullOrEmpty(p.splat) && string.IsNullOrEmpty(p.photo))throw new FormatException("Splat veya fotoğraf tanımlı değil.");
                if(p.scale<=0 || (!hasFloor && (p.colliders==null || !Array.Exists(p.colliders,c=>c.ground))))
                    throw new FormatException("Zemin veya ölçek eksik.");
                start=p.spawn;startYaw=p.spawnYaw;
                var visuals=new GameObject("Görsel • 3DGS").transform;
                visuals.SetParent(root,false);
                visuals.SetPositionAndRotation(p.offset,Quaternion.Euler(p.rotation));
                visuals.localScale=new Vector3(1,1,p.mirrorZ?-1:1)*p.scale;
                if(!string.IsNullOrEmpty(p.splat))
                {
                    splats=visuals.gameObject.AddComponent<GaussianSplatRenderer>();
                    bool mobile=Application.isMobilePlatform && !string.IsNullOrEmpty(p.splatMobile);
                    splats.m_SourcePath=mobile?p.splatMobile:p.splat;
                    // Az bakış açısından çekildiği için yüksek dereceli SH (bakışa göre renk) renkli kıvılcım üretir; 1. derece yeterli
                    splats.m_SHOrder=1;
                    splats.Reload();
                }
                if(!string.IsNullOrEmpty(p.photo))photoSurface=PhotoSurface.Build(root,p.photo);
                var physics=new GameObject("Fizik • görünmez çarpışma katmanı").transform;
                physics.SetParent(root,false);
                if(hasFloor)FloorMesh(physics,p.floor);
                if(hasFloor && !string.IsNullOrEmpty(p.floorPhoto))FloorVisual(root,p.floor,p.floorPhoto);
                if(p.colliders!=null) foreach(var box in p.colliders)
                {
                    var go=new GameObject(box.name);
                    go.transform.SetParent(physics,false);
                    go.transform.SetPositionAndRotation(box.center,Quaternion.Euler(box.euler));
                    go.layer=box.ground?Ground:Solid;
                    go.AddComponent<BoxCollider>().size=box.size;
                }
                if(p.markers!=null) foreach(var m in p.markers)
                {
                    Station marker=Mark(m.id,m.kind,m.zone,m.position.x,m.position.y,m.position.z,m.value);
                    marker.spawn=m.spawn;
                    if(m.kind==Kind.Button||m.kind==Kind.Handle)
                    {
                        // Erişim menzili: gerçek düğme/kol konumunda görünmez hedef; bakıp tetik/E ile kullanılır
                        var target=new GameObject("Kontrol • "+m.id).transform;
                        target.SetParent(root,false);target.position=m.position;
                        string label=m.kind==Kind.Button?"Düğme":"Kapı kolu";
                        controls.Add(new Control{target=target,station=marker,title=m.id,
                            invoke=()=>label+" kullanıldı ("+AccessibilityEngine.Cm(m.value)+")."});
                    }
                }
                status=string.IsNullOrEmpty(p.title)?(real?"Kampüs • saha verisi":"3DGS örnek"):p.title;
            }
            catch(Exception e){available=false;status=e.Message;}
        }
        [Serializable] class OrthoInfo { public float x0,z0,width,depth,y; public int[] nodes; public float[] field; }
        // Sürüş alanında gerçek zemin: video karelerinin zemin düzlemine izdüşümünden üretilmiş tek parça doku.
        // Opak çizilir; splat'ın parlak zeminde ürettiği yansıma/bulanıklık bunun altında kalır, karo deseni her yerde aynıdır.
        // Yalnız videonun gerçekten gördüğü ve sürülebilir düğümler kullanılır; kenar marching squares ile yumuşatılır.
        public GameObject floorVisual;
        static readonly int[][][] Cases={
            new int[0][],new[]{new[]{0,4,7}},new[]{new[]{4,1,5}},new[]{new[]{0,1,5,7}},new[]{new[]{5,2,6}},
            new[]{new[]{0,4,7},new[]{5,2,6}},new[]{new[]{4,1,2,6}},new[]{new[]{0,1,2,6,7}},new[]{new[]{7,6,3}},
            new[]{new[]{0,4,6,3}},new[]{new[]{4,1,5},new[]{7,6,3}},new[]{new[]{0,1,5,6,3}},new[]{new[]{7,5,2,3}},
            new[]{new[]{0,4,5,2,3}},new[]{new[]{7,4,1,2,3}},new[]{new[]{0,1,2,3}}};
        void FloorVisual(Transform parent,SurveyPlan.Heightmap f,string folder)
        {
            var tex=Resources.Load<Texture2D>(folder+"/floor");
            var json=Resources.Load<TextAsset>(folder+"/info");
            if(!tex||!json)return;
            var o=JsonUtility.FromJson<OrthoInfo>(json.text);
            tex.wrapMode=TextureWrapMode.Clamp;tex.anisoLevel=8;
            int c=f.cols,r=f.rows;
            bool smooth=o.field!=null && o.field.Length==f.h.Length;
            float F(int n)=>smooth?o.field[n]:(f.h[n]>-50 && (o.nodes==null||o.nodes.Length!=f.h.Length||o.nodes[n]==1)?1:0);
            bool In(int n)=>F(n)>=.5f && f.h[n]>-50;
            var v=new System.Collections.Generic.List<Vector3>();var uv=new System.Collections.Generic.List<Vector2>();
            var tris=new System.Collections.Generic.List<int>();
            Vector3 P(int i,int j)=>new Vector3(f.x0+i*f.cell,0,f.z0+j*f.cell);
            var pts=new Vector3[8];
            for(int j=0;j<r-1;j++)for(int i=0;i<c-1;i++)
            {
                int a=j*c+i,b=a+1,e=a+c+1,d=a+c;
                int[] k={a,b,e,d};
                int mask=(In(a)?1:0)|(In(b)?2:0)|(In(e)?4:0)|(In(d)?8:0);
                if(mask==0)continue;
                Vector3[] cp={P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1)};
                float H(int q)=>In(k[q])?f.h[k[q]]:float.NaN;
                for(int q=0;q<4;q++){pts[q]=cp[q];pts[q].y=H(q);}
                for(int q=0;q<4;q++)
                {
                    int n=(q+1)%4;
                    float fa=F(k[q]),fb=F(k[n]);
                    float tt=Mathf.Abs(fb-fa)>1e-4f?Mathf.Clamp01((.5f-fa)/(fb-fa)):.5f;   // eş-çizgi konumu
                    var m=Vector3.Lerp(cp[q],cp[n],tt);
                    float h0=H(q),h1=H(n);
                    m.y=float.IsNaN(h0)?h1:float.IsNaN(h1)?h0:(h0+h1)*.5f;
                    pts[4+q]=m;
                }
                foreach(var poly in Cases[mask])
                {
                    int s=v.Count;
                    foreach(int idx in poly)
                    {
                        var p=pts[idx];
                        v.Add(new Vector3(p.x,p.y+.01f,p.z));
                        uv.Add(new Vector2((p.x-o.x0)/o.width,(p.z-o.z0)/o.depth));
                    }
                    for(int q=1;q<poly.Length-1;q++){tris.Add(s);tris.Add(s+q+1);tris.Add(s+q);}
                }
            }
            var mesh=new Mesh{name="Zemin ortofotosu",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
            floorVisual=new GameObject("Görsel • Zemin (video ortofotosu)");
            floorVisual.transform.SetParent(parent,false);
            floorVisual.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=floorVisual.AddComponent<MeshRenderer>();
            var shader=Shader.Find("Campus/PhotoUnlit");
            mr.sharedMaterial=new Material(shader?shader:Shader.Find("Unlit/Texture")){mainTexture=tex};
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Yükseklik haritasından MeshCollider: rampa eğimi ve basamaklar ChairPhysics'e gerçek geometri olarak gelir.
        // Gözlenmeyen hücreler zemin üretmez; sandalye "Zemin sınırı" ile durur.
        static void FloorMesh(Transform parent,SurveyPlan.Heightmap f)
        {
            int c=f.cols,r=f.rows;
            var v=new Vector3[c*r];
            for(int j=0;j<r;j++)for(int i=0;i<c;i++)
            {
                float h=f.h[j*c+i];
                v[j*c+i]=new Vector3(f.x0+i*f.cell,h<-50?0:h,f.z0+j*f.cell);
            }
            var tris=new System.Collections.Generic.List<int>();
            for(int j=0;j<r-1;j++)for(int i=0;i<c-1;i++)
            {
                int a=j*c+i,b=a+1,d=a+c,e=d+1;
                if(f.h[a]<-50||f.h[b]<-50||f.h[d]<-50||f.h[e]<-50)continue;
                tris.Add(a);tris.Add(d);tris.Add(b);
                tris.Add(b);tris.Add(d);tris.Add(e);
            }
            var mesh=new Mesh{name="Zemin yükseklik haritası",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=v;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            var go=new GameObject("Zemin (splat'tan)");
            go.transform.SetParent(parent,false);
            go.layer=Ground;
            go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }
}
