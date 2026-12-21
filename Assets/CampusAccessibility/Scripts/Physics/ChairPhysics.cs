using UnityEngine;
namespace Campus
{
    public static class ChairPhysics
    {
        public const int Floor=8, Solid=9, Chair=10;
        public const int FloorMask=1<<Floor, BlockMask=(1<<Solid)|1;
        public static bool Ground(Vector3 p,out RaycastHit hit)
            => Physics.Raycast(p+Vector3.up*.32f,Vector3.down,out hit,.69f,FloorMask,QueryTriggerInteraction.Ignore);

        public static bool Test(Profile p, Vector3 from, Vector3 delta, Quaternion rotation,
            out Vector3 dest,out float slope,out string obstacle)
        {
            dest=from;
            slope=0;
            obstacle=null;
            Vector3 target=from+delta;
            if(!Ground(target,out var floor)) {obstacle="Zemin yok";return false;}
            slope=Vector3.Angle(floor.normal,Vector3.up);
            Vector3 leading=target+rotation*Vector3.forward*(Mathf.Sign(Vector3.Dot(delta,rotation*Vector3.forward))*p.length*.48f);
            if(!Ground(leading,out var front)) {obstacle="Zemin sınırı";return false;}
            float frontSlope=Vector3.Angle(front.normal,Vector3.up);
            if(Mathf.Max(slope,frontSlope)>p.maxSlope){slope=Mathf.Max(slope,frontSlope);obstacle="Dik rampa";return false;}
            if(Mathf.Abs(floor.point.y-from.y)>p.StepLimit+.003f &&
               Mathf.Abs(floor.point.y-from.y)>delta.magnitude*Mathf.Tan(p.maxSlope*Mathf.Deg2Rad)+.003f)
            {obstacle="Basamak";return false;}
            target.y=floor.point.y;
            Vector3 half=new Vector3(p.width*.5f+p.clearance,.49f,p.length*.5f+p.clearance);
            Vector3 rise=Vector3.up*(half.y+p.StepLimit+.001f);
            Vector3 move=target-from;
            if(Physics.BoxCast(from+rise,half,move.normalized,out var hit,rotation,move.magnitude,BlockMask,QueryTriggerInteraction.Ignore))
            {obstacle=hit.collider.name;return false;}
            int count=Physics.OverlapBoxNonAlloc(target+rise,half,contacts,rotation,BlockMask,QueryTriggerInteraction.Ignore);
            if(count>0){obstacle=contacts[0].name;return false;}
            dest=target;
            return true;
        }
        static readonly Collider[] contacts=new Collider[8];
    }
}
