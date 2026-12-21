using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Campus.Tests
{
    // Gerçek çekim sahneleri üzerinde Play Mode testleri (Unity Test Runner → PlayMode)
    public class ExperienceTests
    {
        CampusApp app;
        IEnumerator Open(string name)
        {
            yield return SceneManager.LoadSceneAsync(name);
            yield return null;
            app=Object.FindFirstObjectByType<CampusApp>();
            Assert.NotNull(app);
            Assert.AreEqual(name,app.mode);
            Assert.True(app.world.available,app.world.status);
        }
        [UnityTest]
        public IEnumerator SeatedViewAndNoPivotTurn()
        {
            yield return Open("RealCampus");
            Assert.AreEqual(1.15f,app.eye.transform.localPosition.y,.001f);
            Assert.AreSame(app.chair.transform,app.eye.transform.parent);
            float yaw=app.chair.transform.eulerAngles.y;
            app.chair.Advance(Drive.Desktop(false,false,true,false,false,false),.02f);   // dururken A
            Assert.AreEqual(yaw,app.chair.transform.eulerAngles.y,.001f);
            var vr=SeatedXR.Translate(Vector2.up,true,false,false);
            Assert.AreEqual(1,vr.throttle);Assert.True(vr.use);
        }
        [UnityTest]
        public IEnumerator SplatLoadsAndChairStandsOnScannedFloor()
        {
            yield return Open("RealCampus");
            for(int i=0;i<600 && app.world.splats.isLoading;i++)yield return null;
            Assert.IsNull(app.world.splats.loadError);
            Assert.Greater(app.world.SplatCount,100000);
            Assert.True(ChairPhysics.Ground(app.chair.transform.position,out _));
        }
        [UnityTest]
        public IEnumerator RouteDriveRecordsFinding()
        {
            yield return Open("RealCampus");
            var route=app.world.plan.route;
            Assert.Greater(route.Length,5);
            SessionReport.Current=new SessionReport();
            app.chair.Place(route[0],app.world.startYaw);
            foreach(var w in route)
                for(int i=0;i<400;i++)
                {
                    Vector3 to=w-app.chair.transform.position;to.y=0;
                    if(to.magnitude<.35f)break;
                    float ang=Vector3.SignedAngle(app.chair.transform.forward,to,Vector3.up);
                    app.chair.Advance(new Drive{throttle=Mathf.Abs(ang)>60?.3f:1,steer=Mathf.Clamp(ang/25,-1,1)},.02f);
                    if(app.chair.obstacle!=null)break;
                    if(i%10==0)yield return null;
                }
            Assert.Less(Vector3.Distance(app.chair.transform.position,route[route.Length-1]),3f);
            Assert.GreaterOrEqual(SessionReport.Current.findings.Count,1);
        }
        [UnityTest]
        public IEnumerator BoundaryStopsChair()
        {
            yield return Open("RealCampus");
            app.chair.Place(app.world.start,app.world.startYaw+90);   // yana, duvara doğru
            for(int i=0;i<600 && app.chair.obstacle==null;i++)app.chair.Advance(new Drive{throttle=1},.02f);
            Assert.NotNull(app.chair.obstacle);
            Assert.Less(Vector3.Distance(app.chair.transform.position,app.world.start),3.2f);
        }
        [UnityTest]
        public IEnumerator PhotoZoneHasDoorAndPortal()
        {
            yield return Open("BinaOnu");
            Assert.NotNull(app.world.photoSurface);
            Assert.True(app.world.stations.Exists(s=>s.kind==Kind.Door));
            Assert.AreEqual("RealCampus",app.world.plan.portals[0].target);
        }
    }
}
