using UnityEngine;
using UnityEngine.InputSystem;

namespace Campus
{
    public struct Drive
    {
        public float throttle,steer;
        public bool brake,use;
        public static Drive Desktop(bool w,bool s,bool a,bool d,bool brake,bool use)
            => new Drive {throttle=(w?1:0)-(s?1:0),steer=(d?1:0)-(a?1:0),brake=brake,use=use};
    }

    public class DesktopInput
    {
        public float sensitivity=.12f;
        public float pitch,yaw;
        public Drive Read(Transform camera)
        {
            var k=Keyboard.current;
            if(Mouse.current!=null) Look(camera,Mouse.current.delta.ReadValue());
            return k==null ? default : Drive.Desktop(k.wKey.isPressed,k.sKey.isPressed,k.aKey.isPressed,k.dKey.isPressed,
                k.spaceKey.isPressed,k.eKey.wasPressedThisFrame);
        }
        public void Look(Transform camera,Vector2 delta)
        {
            yaw=Mathf.Clamp(yaw+delta.x*sensitivity,-115,115);
            pitch=Mathf.Clamp(pitch-delta.y*sensitivity,-75,68);
            camera.localRotation=Quaternion.Euler(pitch,yaw,0);
        }
        public void Center(Transform camera){pitch=yaw=0;camera.localRotation=Quaternion.identity;}
    }
}
