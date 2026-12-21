using System;
using UnityEngine;

namespace Abyss
{
    // Baked extreme points of each rigid skin section in its own bone space.
    // No CPU reskinning or collider changes in the player.
    public sealed class GroundPoints : MonoBehaviour
    {
        [Serializable] public sealed class Section
        {
            public Transform anchor;
            public Vector3[] points;
            public float Lowest()
            {
                var m=anchor.localToWorldMatrix;
                float min=float.PositiveInfinity;
                foreach(var p in points)min=Mathf.Min(min,p.x*m.m10+p.y*m.m11+p.z*m.m12);
                return min+m.m13;
            }
        }
        public Section[] sections;
        public float Lowest(Transform branch)
        {
            float y=float.PositiveInfinity;
            foreach(var s in sections)if(s.anchor.IsChildOf(branch))y=Mathf.Min(y,s.Lowest());
            return y;
        }
        public float Lowest()
        {
            float y=float.PositiveInfinity;
            foreach(var s in sections)y=Mathf.Min(y,s.Lowest());
            return y;
        }
    }
}
