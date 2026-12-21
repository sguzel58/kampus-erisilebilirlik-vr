using UnityEngine;

namespace Campus
{
    public sealed class WheelchairController : MonoBehaviour
    {
        public Profile profile {get;private set;}
        public float speed {get;private set;}
        public float slope {get;private set;}
        public string obstacle {get;private set;}
        public Drive command;
        public bool paused;
        public float comfort=1;
        Transform[] wheels;
        BoxCollider footprint;
        public void Initialize(Profile p)
        {
            profile=p;
            gameObject.layer=ChairPhysics.Chair;
            footprint=gameObject.GetComponent<BoxCollider>() ?? gameObject.AddComponent<BoxCollider>();
            footprint.center=new Vector3(0,.5f,0);
            footprint.size=new Vector3(p.width,1,p.length);
            var rb=gameObject.AddComponent<Rigidbody>();
            rb.mass=p.weight;
            rb.useGravity=false;
            rb.isKinematic=true;
            wheels=CampusBuilder.Seat(transform,p);
        }
        public void Place(Vector3 at,float yaw=0)
        {
            transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            speed=0; slope=0; obstacle=null;command=default;
            Physics.SyncTransforms();
        }
        void FixedUpdate()
        {
            if(!paused) Advance(command,Time.fixedDeltaTime);
        }
        public void Advance(Drive input,float dt)
        {
            speed=Motion.Speed(profile,speed,input.throttle*comfort,input.brake,dt);
            obstacle=null;
            float travel=speed*dt;
            if(Mathf.Abs(travel)<.000001f) return;
            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(travel)/.015f));
            for(int i=0;i<steps;i++)
            {
                float ds=travel/steps;
                float yaw=Motion.Yaw(ds,input.steer,profile.turnRadius);
                var mid=transform.rotation*Quaternion.Euler(0,yaw*.5f,0);
                var rot=transform.rotation*Quaternion.Euler(0,yaw,0);
                bool pass=ChairPhysics.Test(profile,transform.position,mid*Vector3.forward*ds,rot,
                    out Vector3 next,out float angle,out string block);
                slope=angle;
                if(!pass) {obstacle=block;speed=0;return;}
                transform.SetPositionAndRotation(next,rot);
                for(int w=0;w<wheels.Length;w++)
                {
                    float distance=ds+(w%2==0?1:-1)*yaw*Mathf.Deg2Rad*profile.width*.44f;
                    wheels[w].Rotate(Vector3.up,distance*Mathf.Rad2Deg/(w<2?profile.wheelRadius:profile.casterRadius),Space.Self);
                }
            }
        }
    }
}
