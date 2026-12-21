using System.Collections.Generic;
using UnityEngine;

namespace Campus
{
    // Gerçek ölçülü manuel tekerlekli sandalye (yaklaşık 24" arka teker, 6" sarkaç teker).
    // Tüm parçalar çalışma anında yüksek çözünürlüklü mesh olarak üretilir; dış model dosyası/lisans gerektirmez.
    // Arka tekerler: lastik, jant, 24 tel, göbek, itme çemberi. Şasi: boru kaynak hatları, çapraz katlanma kolu,
    // kumaş oturak ve sırtlık, kolçak, ayaklık, itme kolları ve el freni.
    public static class WheelchairModel
    {
        sealed class MB
        {
            public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            public readonly List<Vector2> uv=new List<Vector2>();
            public readonly List<int> t=new List<int>();
            public Mesh Mesh(string name)
            {
                var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateBounds();
                return m;
            }
        }

        static void Torus(MB m,Vector3 c,Quaternion r,float R,float rr,int seg=72,int side=14)
        {
            int b=m.v.Count;
            for(int i=0;i<=seg;i++)
            {
                float a=i*Mathf.PI*2/seg;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int j=0;j<=side;j++)
                {
                    float q=j*Mathf.PI*2/side;
                    var nn=dir*Mathf.Cos(q)+Vector3.up*Mathf.Sin(q);
                    m.v.Add(c+r*(dir*R+nn*rr));m.n.Add(r*nn);m.uv.Add(new Vector2((float)i/seg,(float)j/side));
                }
            }
            for(int i=0;i<seg;i++)for(int j=0;j<side;j++)
            {
                int a=b+i*(side+1)+j,d=a+side+1;
                m.t.Add(a);m.t.Add(a+1);m.t.Add(d);m.t.Add(d);m.t.Add(a+1);m.t.Add(d+1);
            }
        }
        static void Tube(MB m,Vector3 a,Vector3 b,float r,int side=14,bool caps=true)
        {
            var axis=b-a;if(axis.sqrMagnitude<1e-8f)return;
            var f=axis.normalized;
            var u=Vector3.Cross(f,Mathf.Abs(f.y)<.9f?Vector3.up:Vector3.right).normalized;
            var w=Vector3.Cross(f,u);
            int s=m.v.Count;
            for(int i=0;i<=side;i++)
            {
                float q=i*Mathf.PI*2/side;
                var nn=u*Mathf.Cos(q)+w*Mathf.Sin(q);
                m.v.Add(a+nn*r);m.n.Add(nn);m.uv.Add(new Vector2((float)i/side,0));
                m.v.Add(b+nn*r);m.n.Add(nn);m.uv.Add(new Vector2((float)i/side,1));
            }
            for(int i=0;i<side;i++)
            {
                int p=s+i*2;
                m.t.Add(p);m.t.Add(p+1);m.t.Add(p+2);m.t.Add(p+2);m.t.Add(p+1);m.t.Add(p+3);
            }
            if(!caps)return;
            foreach(var (pt,dir) in new[]{(a,-f),(b,f)})
            {
                int c=m.v.Count;m.v.Add(pt);m.n.Add(dir);m.uv.Add(Vector2.one*.5f);
                for(int i=0;i<=side;i++)
                {
                    float q=i*Mathf.PI*2/side;
                    m.v.Add(pt+(u*Mathf.Cos(q)+w*Mathf.Sin(q))*r);m.n.Add(dir);m.uv.Add(Vector2.zero);
                }
                for(int i=0;i<side;i++)
                {
                    if(dir==f){m.t.Add(c);m.t.Add(c+1+i);m.t.Add(c+2+i);}
                    else{m.t.Add(c);m.t.Add(c+2+i);m.t.Add(c+1+i);}
                }
            }
        }
        static void Sphere(MB m,Vector3 c,float r,int seg=12)
        {
            int b=m.v.Count;
            for(int i=0;i<=seg;i++)for(int j=0;j<=seg*2;j++)
            {
                float th=i*Mathf.PI/seg,ph=j*Mathf.PI/seg;
                var nn=new Vector3(Mathf.Sin(th)*Mathf.Cos(ph),Mathf.Cos(th),Mathf.Sin(th)*Mathf.Sin(ph));
                m.v.Add(c+nn*r);m.n.Add(nn);m.uv.Add(new Vector2((float)j/(seg*2),(float)i/seg));
            }
            for(int i=0;i<seg;i++)for(int j=0;j<seg*2;j++)
            {
                int a=b+i*(seg*2+1)+j,d=a+seg*2+1;
                m.t.Add(a);m.t.Add(d);m.t.Add(a+1);m.t.Add(a+1);m.t.Add(d);m.t.Add(d+1);
            }
        }
        // Boru hattı: köşelerde küre kaynak düğümü
        static void Pipe(MB m,float r,params Vector3[] p)
        {
            for(int i=0;i<p.Length-1;i++)Tube(m,p[i],p[i+1],r,14,false);
            foreach(var q in p)Sphere(m,q,r,10);
        }
        // Yuvarlatılmış kutu (kolçak minderi, ayak plakası): kenarları borularla yumuşatılmış kutu
        static void Pad(MB m,Vector3 c,Vector3 s,float round)
        {
            Vector3 h=s*.5f-Vector3.one*round;
            Box(m,c,new Vector3(s.x,s.y-2*round,s.z-2*round));
            Box(m,c,new Vector3(s.x-2*round,s.y,s.z-2*round));
            Box(m,c,new Vector3(s.x-2*round,s.y-2*round,s.z));
            foreach(float y in new[]{-h.y,h.y})foreach(float z in new[]{-h.z,h.z})Tube(m,c+new Vector3(-h.x,y,z),c+new Vector3(h.x,y,z),round,10,false);
            foreach(float y in new[]{-h.y,h.y})foreach(float x in new[]{-h.x,h.x})Tube(m,c+new Vector3(x,y,-h.z),c+new Vector3(x,y,h.z),round,10,false);
            foreach(float x in new[]{-h.x,h.x})foreach(float z in new[]{-h.z,h.z})Tube(m,c+new Vector3(x,-h.y,z),c+new Vector3(x,h.y,z),round,10,false);
            foreach(float x in new[]{-h.x,h.x})foreach(float y in new[]{-h.y,h.y})foreach(float z in new[]{-h.z,h.z})Sphere(m,c+new Vector3(x,y,z),round,6);
        }
        static void Box(MB m,Vector3 c,Vector3 s)
        {
            Vector3 h=s*.5f;
            var faces=new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            foreach(var f in faces)
            {
                var u=Vector3.Cross(f,Mathf.Abs(f.y)>.5f?Vector3.forward:Vector3.up);var w=Vector3.Cross(f,u);
                int b=m.v.Count;
                foreach(var (x,y) in new[]{(-1,-1),(1,-1),(1,1),(-1,1)})
                {
                    var p=Vector3.Scale(f,h)+Vector3.Scale(u*x+w*y,h);
                    m.v.Add(c+p);m.n.Add(f);m.uv.Add(new Vector2(x*.5f+.5f,y*.5f+.5f));
                }
                m.t.Add(b);m.t.Add(b+2);m.t.Add(b+1);m.t.Add(b);m.t.Add(b+3);m.t.Add(b+2);
            }
        }
        // Gergin kumaş (oturak/sırtlık): kenar boruları arasında hafif sarkan yüzey, iki yüzlü
        static void Sling(MB m,Vector3 o,Vector3 across,Vector3 along,Vector3 sag,int nx=16,int ny=12)
        {
            int b=m.v.Count;
            var normal=Vector3.Cross(along,across).normalized;
            for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++)
            {
                float x=(float)i/nx,y=(float)j/ny;
                float d=Mathf.Sin(x*Mathf.PI)*(0.6f+0.4f*Mathf.Sin(y*Mathf.PI));
                m.v.Add(o+across*x+along*y+sag*d);m.n.Add(normal);m.uv.Add(new Vector2(x*4,y*4));
            }
            for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)
            {
                int a=b+j*(nx+1)+i,d=a+nx+1;
                m.t.Add(a);m.t.Add(d);m.t.Add(a+1);m.t.Add(a+1);m.t.Add(d);m.t.Add(d+1);
                m.t.Add(a);m.t.Add(a+1);m.t.Add(d);m.t.Add(a+1);m.t.Add(d+1);m.t.Add(d);
            }
        }

        static Material Mat(Color c,float metal,float gloss)
        {
            var template=Resources.Load<Material>("CampusSurface");
            var m=template?new Material(template):new Material(Shader.Find("Standard"));
            m.color=c;m.SetFloat("_Metallic",metal);m.SetFloat("_Glossiness",gloss);
            return m;
        }
        static GameObject Part(Transform parent,string name,MB mb,Material mat,Vector3 pos,Quaternion rot)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localRotation=rot;
            go.AddComponent<MeshFilter>().sharedMesh=mb.Mesh(name);
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }

        // Döndürülen dönme ekseni yerel Y olan teker kökleri döner (WheelchairController uyumu)
        public static Transform[] Build(Transform parent,Profile p)
        {
            var alu=Mat(new Color(.62f,.64f,.67f),.85f,.72f);
            var frameMat=Mat(new Color(.30f,.33f,.37f),.75f,.62f);   // saten antrasit alüminyum şasi
            var rubber=Mat(new Color(.035f,.035f,.04f),0,.32f);
            var fabric=Mat(new Color(.10f,.15f,.28f),0,.12f);        // lacivert naylon kumaş
            var plastic=Mat(new Color(.17f,.17f,.18f),0,.45f);
            var accent=Mat(new Color(.02f,.36f,.38f),.4f,.55f);

            var root=new GameObject("Tekerlekli sandalye modeli").transform;
            root.SetParent(parent,false);
            float R=p.wheelRadius,cr=p.casterRadius;
            float half=p.width*.5f, rail=half-.115f;              // şasi boru ekseni
            float seatY=.49f, rearZ=-p.length*.5f+R, casterZ=p.length*.5f-cr-.02f;
            var wheels=new Transform[4];

            // --- Arka tekerler ---
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var hub=new GameObject(i==0?"Sol arka teker":"Sağ arka teker").transform;
                hub.SetParent(root,false);
                hub.localPosition=new Vector3(side*(half-.03f),R,rearZ);
                hub.localRotation=Quaternion.Euler(0,0,-90);       // yerel Y = aks (x)
                var tire=new MB();Torus(tire,Vector3.zero,Quaternion.identity,R-.014f,.014f,96,16);
                Part(hub,"Lastik",tire,rubber,Vector3.zero,Quaternion.identity);
                var metal=new MB();
                Torus(metal,Vector3.zero,Quaternion.identity,R-.032f,.007f,96,10);       // jant
                Torus(metal,Vector3.zero,Quaternion.identity,R-.026f,.004f,96,8);
                Tube(metal,new Vector3(0,-.035f,0),new Vector3(0,.035f,0),.028f,20);     // göbek
                Tube(metal,new Vector3(0,-.06f,0),new Vector3(0,.06f,0),.009f,10);       // aks
                for(int k=0;k<24;k++)                                                   // 24 tel, çapraz örgü
                {
                    float a=k*Mathf.PI*2/24, lean=(k%2==0?1:-1)*.38f;
                    float y=k%2==0?.03f:-.03f;
                    var from=new Vector3(Mathf.Cos(a+lean)*.026f,y,Mathf.Sin(a+lean)*.026f);
                    var to=new Vector3(Mathf.Cos(a)*(R-.036f),0,Mathf.Sin(a)*(R-.036f));
                    Tube(metal,from,to,.0016f,6,false);
                }
                // itme çemberi: dışa 2,6 cm, 6 bağlantı ayağı
                float hr=R-.045f;                                   // yerel +Y dünyada +x: dış taraf = side
                Torus(metal,new Vector3(0,.034f*side,0),Quaternion.identity,hr,.0095f,96,14);
                for(int k=0;k<6;k++)
                {
                    float a=k*Mathf.PI/3;
                    var q=new Vector3(Mathf.Cos(a)*hr,0,Mathf.Sin(a)*hr);
                    Tube(metal,q+Vector3.up*.006f*side,q+Vector3.up*.034f*side,.004f,8);
                }
                Part(hub,"Jant ve teller",metal,alu,Vector3.zero,Quaternion.identity);
                wheels[i]=hub;
            }
            // --- Ön sarkaç tekerler ---
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                float x=side*(rail+.01f);
                var hub=new GameObject(i==0?"Sol sarkaç teker":"Sağ sarkaç teker").transform;
                hub.SetParent(root,false);
                hub.localPosition=new Vector3(x,cr,casterZ);
                hub.localRotation=Quaternion.Euler(0,0,-90);
                var tire=new MB();Torus(tire,Vector3.zero,Quaternion.identity,cr-.016f,.016f,48,14);
                Part(hub,"Sarkaç lastiği",tire,rubber,Vector3.zero,Quaternion.identity);
                var rim=new MB();Tube(rim,new Vector3(0,-.012f,0),new Vector3(0,.012f,0),cr-.028f,32);
                Tube(rim,new Vector3(0,-.022f,0),new Vector3(0,.022f,0),.007f,10);
                Part(hub,"Sarkaç jantı",rim,plastic,Vector3.zero,Quaternion.identity);
                wheels[2+i]=hub;
                // çatal ve dikey yuva
                var fork=new MB();
                foreach(float s in new[]{-1f,1f})Pipe(fork,.006f,new Vector3(x+s*.024f,cr,casterZ-.01f),new Vector3(x+s*.024f,cr+.085f,casterZ-.03f));
                Pipe(fork,.008f,new Vector3(x-.026f,cr+.09f,casterZ-.03f),new Vector3(x+.026f,cr+.09f,casterZ-.03f));
                Tube(fork,new Vector3(x,cr+.09f,casterZ-.03f),new Vector3(x,.30f,casterZ-.03f),.012f,14);
                Part(root,"Sarkaç çatalı",fork,alu,Vector3.zero,Quaternion.identity);
            }
            // --- Şasi ---
            var frame=new MB();
            float tr=.0125f;
            foreach(float s in new[]{-1f,1f})
            {
                float x=s*rail;
                float back=-.25f;
                // arka dikme + itme kolu
                Pipe(frame,tr,new Vector3(x,.24f,back),new Vector3(x,seatY,back),new Vector3(x,.93f,back-.04f),new Vector3(x,.96f,back-.15f));
                // oturak rayı ve ön dikme (ayaklık askısına iner)
                Pipe(frame,tr,new Vector3(x,seatY,back),new Vector3(x,seatY,.17f),new Vector3(x,.30f,casterZ-.03f));
                // alt ray
                Pipe(frame,tr,new Vector3(x,.24f,back),new Vector3(x,.29f,casterZ-.05f));
                // aks plakası
                Box(frame,new Vector3(s*(half-.07f),R,rearZ),new Vector3(.012f,.09f,.12f));
                Tube(frame,new Vector3(x,R,rearZ),new Vector3(s*(half-.07f),R,rearZ),.01f,10);
                Pipe(frame,.01f,new Vector3(x,R,rearZ),new Vector3(x,.24f,back+.02f));
                // ayaklık askısı (öne açılı) ve ayak plakası mafsalı
                Pipe(frame,.011f,new Vector3(x,.40f,.17f),new Vector3(x*.92f,.11f,.42f));
                // kolçak taşıyıcıları
                Pipe(frame,.01f,new Vector3(x,seatY,-.18f),new Vector3(x,.70f,-.18f));
                Pipe(frame,.01f,new Vector3(x,seatY,.06f),new Vector3(x,.70f,.06f));
                // el freni (lastiğe basan pabuç ve kol)
                Pipe(frame,.006f,new Vector3(s*(half-.08f),.36f,rearZ+.26f),new Vector3(s*(half-.06f),.44f,rearZ+.33f));
            }
            // çapraz katlanma kolu (X)
            Pipe(frame,.011f,new Vector3(-rail,.25f,-.05f),new Vector3(rail,seatY-.01f,-.05f));
            Pipe(frame,.011f,new Vector3(rail,.25f,-.05f),new Vector3(-rail,seatY-.01f,-.05f));
            Sphere(frame,new Vector3(0,(.25f+seatY)/2,-.05f),.016f);
            // sırtlık üst germe borusu
            Pipe(frame,.009f,new Vector3(-rail,.90f,-.28f),new Vector3(rail,.90f,-.28f));
            Part(root,"Şasi",frame,frameMat,Vector3.zero,Quaternion.identity);

            // --- Kumaş oturak ve sırtlık ---
            var cloth=new MB();
            Sling(cloth,new Vector3(-rail+tr,seatY+.005f,-.25f),new Vector3(2*(rail-tr),0,0),new Vector3(0,0,.42f),new Vector3(0,-.022f,0));
            Sling(cloth,new Vector3(-rail+tr,seatY+.03f,-.255f),new Vector3(2*(rail-tr),0,0),new Vector3(0,.39f,-.04f),new Vector3(0,0,-.03f));
            Part(root,"Kumaş",cloth,fabric,Vector3.zero,Quaternion.identity);
            // --- Kolçak minderleri, tutamaklar, ayak plakaları ---
            var soft=new MB();
            foreach(float s in new[]{-1f,1f})
            {
                Pad(soft,new Vector3(s*rail,.72f,-.06f),new Vector3(.055f,.035f,.30f),.012f);
                Tube(soft,new Vector3(s*rail,.96f,-.30f),new Vector3(s*rail,.96f,-.42f),.017f,16);  // itme kolu sapı
                Pad(soft,new Vector3(s*rail*.55f,.10f,.47f),new Vector3(.17f,.014f,.13f),.006f);    // ayak plakası
            }
            Part(root,"Kolçak ve plakalar",soft,plastic,Vector3.zero,Quaternion.identity);
            var trim=new MB();
            foreach(float s in new[]{-1f,1f})Pad(trim,new Vector3(s*(half-.08f),.445f,rearZ+.335f),new Vector3(.02f,.02f,.05f),.006f);
            Part(root,"Fren başlığı",trim,accent,Vector3.zero,Quaternion.identity);
            return wheels;
        }
    }
}
