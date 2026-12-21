using System;
using System.Collections.Generic;
using UnityEngine;

namespace Campus
{
    public sealed class Control
    {
        public Transform target;
        public Station station;
        public Func<string> invoke;
        public float distance;
        public string title;
        public static Control Focus(List<Control> all,Transform eye,Vector3 chair)
        {
            Control best=null;
            float score=0;
            foreach(var c in all)
            {
                if(!c.target || !c.target.gameObject.activeInHierarchy) continue;
                Vector3 diff=c.target.position-eye.position;
                float range=diff.magnitude;
                if(range>2.4f || Mathf.Abs(c.target.position.y-chair.y)>2.3f)continue;
                float alignment=Vector3.Dot(diff.normalized,eye.forward);
                if(alignment<.78f || alignment-.035f*range<=score) continue;
                if(Physics.Raycast(eye.position,diff.normalized,out var hit,range-.4f,ChairPhysics.BlockMask)
                    && !c.target.IsChildOf(hit.transform)) continue;
                score=alignment-.035f*range;
                best=c;
                c.distance=Vector3.ProjectOnPlane(c.target.position-chair,Vector3.up).magnitude;
            }
            return best;
        }
        public bool CanUse(AccessibilityEngine engine,Vector3 chair)
        {
            float horizontal=Vector3.ProjectOnPlane(target.position-chair,Vector3.up).magnitude;
            return engine.Reachable(target.position.y-chair.y,horizontal);
        }
    }

    public sealed class SlidingDoor
    {
        public Transform leaf;
        public Vector3 closed;
        public float width;
        public bool open;
        public string Toggle(Vector3 chair)
        {
            if(open && Math.Abs(chair.z-closed.z)<.83f && Math.Abs(chair.x-closed.x)<width+1)
                return "Kapı yolundan uzaklaşın.";
            open=!open;
            leaf.position=closed+(open?Vector3.right*(width+.12f):Vector3.zero);
            Physics.SyncTransforms();
            return open?"Kapı açıldı.":"Kapı kapandı.";
        }
    }

    public sealed class Lift
    {
        public Transform cabin;
        public readonly Transform[] gates=new Transform[2];
        public const float X=6, Z=8, Height=3.4f;
        public float y;
        public bool moving, rider;
        float goal;
        public bool Inside(Vector3 p) => Mathf.Abs(p.x-X)<1.08f && p.z>Z && p.z<Z+2.6f;
        public string Request(int floor,WheelchairController chair,bool interior)
        {
            if(moving) return "Asansör hareket ediyor.";
            var p=chair.transform.position;
            if(interior != Inside(p)) return "Doğru paneli kullanın.";
            if(Math.Abs(p.x-X)<1.5f && Math.Abs(p.z-Z)<chair.profile.length*.65f)
                return "Kapı hattını boşaltın.";
            if(interior && p.z>Z+2.6f-chair.profile.length*.5f) return "Kabinde ortalanın.";
            goal=floor*Height;
            if(Mathf.Abs(goal-y)<.01f){SetGates(true);return "Asansör bu katta. Kapı açık.";}
            rider=interior;
            moving=true;
            SetGates(false);
            return "Asansör hareket ediyor.";
        }
        public void SetGates(bool arrived)
        {
            for(int i=0;i<2;i++)
                gates[i].position=new Vector3(X+(arrived && Mathf.Abs(y-i*Height)<.01f?1.65f:0),i*Height+1.17f,Z);
            Physics.SyncTransforms();
        }
        public void Tick(WheelchairController chair,float dt)
        {
            if(!moving)return;
            float previous=y;
            y=Mathf.MoveTowards(y,goal,dt*1.1f);
            cabin.position=Vector3.up*y;
            if(rider) chair.Place(chair.transform.position+Vector3.up*(y-previous),chair.transform.eulerAngles.y);
            Physics.SyncTransforms();
            if(y==goal){moving=rider=false;SetGates(true);}
        }
    }
}
