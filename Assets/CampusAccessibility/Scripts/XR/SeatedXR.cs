using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace Campus
{
    public sealed class SeatedXR
    {
        bool pressed,calibrated;
        Vector3 origin;
        public bool active {get;private set;}
        public bool Start()
        {
            var settings=XRGeneralSettings.Instance;
            var manager=settings?settings.Manager:null;
            if(!manager || manager.activeLoaders.Count==0)return false;
            if(!manager.activeLoader)manager.InitializeLoaderSync();
            if(!manager.activeLoader)return false;
            manager.StartSubsystems();
            var inputs=new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            foreach(var sub in inputs) if(sub.running)sub.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
            active=true;
            return true;
        }
        public void Stop()
        {
            var s=XRGeneralSettings.Instance;
            if(active && s && s.Manager && s.Manager.activeLoader)
            {
                s.Manager.StopSubsystems();
                s.Manager.DeinitializeLoader();
            }
            active=calibrated=false;
        }
        public bool Tracked()
        {
            var h=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return h.isValid && h.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) && tracked;
        }
        public void Track(Transform eye,float height)
        {
            var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if(!Tracked() || !head.TryGetFeatureValue(CommonUsages.centerEyePosition,out var pos)
                && !head.TryGetFeatureValue(CommonUsages.devicePosition,out pos))return;
            if(!calibrated){origin=pos;calibrated=true;}
            eye.localPosition=Vector3.up*height+pos-origin;
            if(head.TryGetFeatureValue(CommonUsages.centerEyeRotation,out var rot)
                ||head.TryGetFeatureValue(CommonUsages.deviceRotation,out rot))eye.localRotation=rot;
        }
        public Drive Read()
        {
            var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 stick);
            right.TryGetFeatureValue(CommonUsages.triggerButton,out bool trigger);
            right.TryGetFeatureValue(CommonUsages.primaryButton,out bool action);
            left.TryGetFeatureValue(CommonUsages.gripButton,out bool brake);
            Drive command=Translate(stick,trigger||action,pressed,brake);
            pressed=trigger||action;
            return command;
        }
        bool nextHeld;
        // Sağ kontrolcü B: sonraki test noktasına geç (sunumda hızlı gezinme)
        public bool NextPressed()
        {
            var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            right.TryGetFeatureValue(CommonUsages.secondaryButton,out bool b);
            bool edge=b&&!nextHeld;nextHeld=b;
            return edge;
        }
        public static Drive Translate(Vector2 axis,bool action,bool previous,bool brake)
            => new Drive {throttle=Mathf.Abs(axis.y)>.15f?axis.y:0,steer=Mathf.Abs(axis.x)>.15f?axis.x:0,
                use=action&&!previous,brake=brake};
    }
}
