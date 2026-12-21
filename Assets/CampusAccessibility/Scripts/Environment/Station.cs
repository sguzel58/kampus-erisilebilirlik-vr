using UnityEngine;
namespace Campus
{
    // Ölçüm noktası: gerçek çekimden ölçülen engel (kapı açıklığı, geçiş genişliği, eğim...)
    public sealed class Station
    {
        public string id,zone;
        public Kind kind;
        public Vector3 position,spawn;
        public float value,yaw;
        public float Distance(Vector3 chair)
        {
            Vector3 d=chair-position;
            return Mathf.Abs(d.y)>1.8f ? 999 : new Vector2(d.x,d.z).magnitude;
        }
    }
}
