using System;
using UnityEngine;

namespace Campus
{
    // Tek fotoğraftan metrik derinlik yüzeyi (Tools/photo_depth.py çıktısı).
    // Resources/<klasör>/photo (doku), depth (float32 ızgara, .bytes), info (json)
    public static class PhotoSurface
    {
        [Serializable] class Info
        {
            public int width,height,grid,cols,rows;
            public float fx,fy,cx,cy,groundTile;
            public Vector3 camera;
            public Quaternion rotation;
        }
        public static GameObject Build(Transform parent,string folder)
        {
            var tex=Resources.Load<Texture2D>(folder+"/photo");
            var depth=Resources.Load<TextAsset>(folder+"/depth");
            var json=Resources.Load<TextAsset>(folder+"/info");
            if(!tex||!depth||!json)throw new FormatException("Fotoğraf yüzeyi eksik: "+folder);
            var info=JsonUtility.FromJson<Info>(json.text);
            var d=new float[info.cols*info.rows];
            Buffer.BlockCopy(depth.bytes,0,d,0,d.Length*4);
            int c=info.cols,r=info.rows;
            var v=new Vector3[c*r];var uv=new Vector2[c*r];
            for(int j=0;j<r;j++)for(int i=0;i<c;i++)
            {
                float px=i*info.grid,py=j*info.grid,z=d[j*c+i];
                var cam=new Vector3((px-info.cx)/info.fx*z,-(py-info.cy)/info.fy*z,z);
                v[j*c+i]=info.camera+info.rotation*cam;
                uv[j*c+i]=new Vector2(px/info.width,1-py/info.height);
            }
            var tris=new System.Collections.Generic.List<int>(c*r*6);
            for(int j=0;j<r-1;j++)for(int i=0;i<c-1;i++)
            {
                int a=j*c+i,b=a+1,e=a+c,f=e+1;
                float lo=Mathf.Min(Mathf.Min(d[a],d[b]),Mathf.Min(d[e],d[f]));
                if(lo<=0)continue;                          // fotoğraf dışı zemin ışını: parke zemini görünür
                float hi=Mathf.Max(Mathf.Max(d[a],d[b]),Mathf.Max(d[e],d[f]));
                if(hi/lo>1.06f+.004f*lo)continue;          // derinlik süreksizliği: kenarı germe, boş bırak
                tris.Add(a);tris.Add(b);tris.Add(e);tris.Add(b);tris.Add(f);tris.Add(e);
            }
            var mesh=new Mesh{name="Fotoğraf yüzeyi",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=v;mesh.uv=uv;mesh.SetTriangles(tris,0);mesh.RecalculateBounds();
            var go=new GameObject("Görsel • Fotoğraf derinlik yüzeyi");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            var shader=Shader.Find("Campus/PhotoUnlit");
            mr.sharedMaterial=new Material(shader?shader:Shader.Find("Unlit/Texture")){mainTexture=tex};
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var ground=Resources.Load<Texture2D>(folder+"/ground");
            if(ground)Ground(go.transform,ground,info.groundTile>0?info.groundTile:1,new Vector3(info.camera.x,0,info.camera.z));
            return go;
        }
        // Her yöne uzanan gerçek parke zemini (fotoğrafın altında, -2 cm)
        static void Ground(Transform parent,Texture2D tex,float tile,Vector3 center)
        {
            const int seg=96;const float radius=45;
            var v=new Vector3[seg+1];var t=new int[seg*3];
            v[0]=center+Vector3.down*.02f;
            for(int i=0;i<seg;i++)
            {
                float a=i*Mathf.PI*2/seg;
                v[i+1]=center+new Vector3(Mathf.Cos(a)*radius,-.02f,Mathf.Sin(a)*radius);
                t[i*3]=0;t[i*3+1]=1+(i+1)%seg;t[i*3+2]=1+i;
            }
            var mesh=new Mesh{name="Parke zemin"};mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject("Görsel • Parke zemin (fotoğraftan)");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            tex.wrapMode=TextureWrapMode.Repeat;tex.anisoLevel=8;
            var shader=Shader.Find("Campus/GroundUnlit");
            var m=new Material(shader?shader:Shader.Find("Unlit/Texture")){mainTexture=tex};
            m.SetFloat("_Tile",tile);
            mr.sharedMaterial=m;
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
