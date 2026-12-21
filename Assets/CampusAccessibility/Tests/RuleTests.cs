using NUnit.Framework;

namespace Campus.Tests
{
    public sealed class RuleTests
    {
        readonly Profile p=new Profile();

        [TestCase(Kind.Door,.55f,false,false)]
        [TestCase(Kind.Door,.80f,true,false)]
        [TestCase(Kind.Door,1.18f,true,true)]
        [TestCase(Kind.Corridor,.62f,false,false)]
        [TestCase(Kind.Corridor,1.30f,true,true)]
        [TestCase(Kind.Threshold,.105f,false,false)]
        [TestCase(Kind.Threshold,.022f,true,false)]
        [TestCase(Kind.Ramp,4.29f,true,true)]
        [TestCase(Kind.Ramp,12.68f,false,false)]
        [TestCase(Kind.Stairs,.15f,false,false)]
        [TestCase(Kind.Space,1.1f,false,false)]
        [TestCase(Kind.Space,1.35f,true,false)]
        [TestCase(Kind.Space,1.5f,true,true)]
        [TestCase(Kind.Furniture,.58f,false,false)]
        [TestCase(Kind.Handle,1.5f,false,false)]
        [TestCase(Kind.Button,1.58f,false,false)]
        [TestCase(Kind.Button,1f,true,true)]
        public void Evaluation(Kind kind,float value,bool physical,bool reference)
        {
            var result=new AccessibilityEngine(p).Evaluate(kind,value);
            Assert.AreEqual(physical,result.pass);
            Assert.AreEqual(reference,result.referenceMet);
        }
        [Test]
        public void ReachChecksBothDimensions()
        {
            var rules=new AccessibilityEngine(p);
            Assert.True(rules.Reachable(.4f,1));
            Assert.True(rules.Reachable(1.2f,p.reach));
            Assert.False(rules.Reachable(1.201f,0));
            Assert.False(rules.Reachable(1,p.reach+.01f));
            Assert.False(rules.Reachable(.39f,.2f));
        }
        [Test]
        public void EyeLevel(){Assert.That(p.eye,Is.InRange(1.1f,1.2f));Assert.AreEqual(1.15f,p.eye);}
        [Test]
        public void NoPivotTurn()
        {
            Assert.AreEqual(0,Motion.Yaw(0,1,p.turnRadius));
            Assert.Less(Motion.Yaw(.2f,-1,p.turnRadius),0);
            Assert.Greater(Motion.Yaw(-.2f,-1,p.turnRadius),0);
        }
        [Test]
        public void AccelerationAndBrake()
        {
            float speed=0;
            for(int i=0;i<100;i++)speed=Motion.Speed(p,speed,1,false,.02f);
            Assert.AreEqual(p.speed,speed,.0001f);
            Assert.Greater(Motion.Speed(p,speed,0,false,.1f),Motion.Speed(p,speed,1,true,.1f));
            Assert.Greater(Motion.Speed(p,speed,0,false,.1f),0);
            Assert.AreEqual(0,Motion.Speed(p,speed,1,true,.5f));
            Assert.Less(Motion.Speed(p,0,-1,false,.1f),0);
        }
        [Test]
        public void TimeStep()
        {
            float quick=0,slow=0;
            for(int i=0;i<50;i++)quick=Motion.Speed(p,quick,1,false,.02f);
            for(int i=0;i<25;i++)slow=Motion.Speed(p,slow,1,false,.04f);
            Assert.AreEqual(quick,slow,.0001f);
        }
    }
}
