using System.Collections.Generic;
using UnityEngine;

namespace Campus
{
    // Sahne kurucu. Tüm görsel içerik gerçek çekimden gelir (3DGS splat veya fotoğraf derinlik yüzeyi, SurveyLayer.cs);
    // burada yalnız ışık, ölçüm noktaları ve sandalye modeli kurulur. Elle modellenmiş mimari geometri yoktur.
    public sealed partial class CampusBuilder
    {
        public readonly List<Station> stations=new List<Station>();
        public readonly List<Control> controls=new List<Control>();
        public Lift lift;
        public Transform root;
        public WheelchairController chair;
        public Vector3 start;
        public float startYaw;
        public string source;
        public bool available=true;
        public string status;
        const int Solid=ChairPhysics.Solid, Ground=ChairPhysics.Floor;

        public CampusBuilder(Transform parent,string mode)
        {
            source=mode;
            root=new GameObject("Sahne • "+mode).transform;
            root.SetParent(parent,false);
        }
        Station Mark(string id,Kind kind,string zone,float x,float y,float z,float value,float back=1.65f)
        {
            var s=new Station{id=id,kind=kind,zone=zone,value=value,
                position=new Vector3(x,y,z),spawn=new Vector3(x,y,z-back)};
            stations.Add(s);
            return s;
        }
        // Splat/fotoğraf kendi ışığını taşır; buradaki ışık yalnız sandalye modelini sahnenin sıcak iç mekân tonuna uydurur.
        void LightRig()
        {
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.78f,.72f,.62f);
            RenderSettings.ambientEquatorColor=new Color(.55f,.48f,.40f);
            RenderSettings.ambientGroundColor=new Color(.30f,.26f,.22f);
            var sun=new GameObject("Gün ışığı").AddComponent<Light>();
            sun.transform.SetParent(root,false);
            sun.type=LightType.Directional;sun.intensity=.85f;sun.color=new Color(1,.94f,.83f);
            sun.shadows=LightShadows.None;   // zemin ışıksız fotoğraf dokusu; öz gölge VR'da kare kare görünüyordu
            sun.transform.rotation=Quaternion.Euler(44,38,0);
        }
        public void Build()
        {
            LightRig();
            if(source=="MainMenu")
            {
                // Menü arka planı gerçek tarama
                if(Resources.Load<TextAsset>("RealPlan"))Survey();
            }
            else Survey();
            Physics.SyncTransforms();
        }
        public static Transform[] Seat(Transform parent,Profile p)=>WheelchairModel.Build(parent,p);
    }
}
