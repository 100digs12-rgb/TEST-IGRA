using System;
using Newtonsoft.Json;
using static System.MathF;

namespace Abyss.Core
{
    [Serializable] public struct V : IEquatable<V>
    {
        public const float Rad = PI / 180;
        public float x, y, z;
        public V(float x, float y, float z) { this.x=x; this.y=y; this.z=z; }
        public static V FromBlender(float[] a) => new V(a[0],a[2],a[1]);
        public static V Up => new V(0,1,0);
        public static V Forward => new V(0,0,1);
        public static V Right => new V(1,0,0);
        public static V Look(float heading, float pitch=0)
        {
            float t=heading*Rad, p=pitch*Rad, c=Cos(p);
            return new V(Sin(t)*c,Sin(p),Cos(t)*c);
        }
        public V Turn(float heading)
        {
            float t=heading*Rad, s=Sin(t), c=Cos(t);
            return new V(x*c+z*s,y,z*c-x*s);
        }
        [JsonIgnore] public float Sqr => x*x + y*y + z*z;
        [JsonIgnore] public float Length => Sqrt(Sqr);
        [JsonIgnore] public float Heading => Atan2(x,z)/Rad;
        [JsonIgnore] public float Pitch => Atan2(y,Sqrt(x*x+z*z))/Rad;
        [JsonIgnore] public V Flat => new V(x,0,z);
        [JsonIgnore] public bool Finite => float.IsFinite(x)&&float.IsFinite(y)&&float.IsFinite(z);
        [JsonIgnore] public V Unit { get { float d=Length; return d<1e-6f?default:this/d; } }
        public V WithY(float h) => new V(x,h,z);
        public static float Dot(V a,V b) => a.x*b.x+a.y*b.y+a.z*b.z;
        public static V Cross(V a,V b) => new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public V Limited(float max)=>Sqr<=max*max?this:Unit*max;
        public static float Distance(V a,V b) => (a-b).Length;
        public static float Planar(V a,V b) => (a-b).Flat.Length;
        public static V Lerp(V a,V b,float t) => a+(b-a)*Math.Clamp(t,0,1);
        public static V operator +(V a,V b) => new V(a.x+b.x,a.y+b.y,a.z+b.z);
        public static V operator -(V a,V b) => new V(a.x-b.x,a.y-b.y,a.z-b.z);
        public static V operator -(V a) => new V(-a.x,-a.y,-a.z);
        public static V operator *(V a,float t) => new V(a.x*t,a.y*t,a.z*t);
        public static V operator *(float t,V a) => a*t;
        public static V operator /(V a,float t) => a*(1/t);
        public override string ToString() => FormattableString.Invariant($"({x:F3},{y:F3},{z:F3})");
        public bool Equals(V v) => x==v.x && y==v.y && z==v.z;
        public override bool Equals(object obj) => obj is V v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x,y,z);
        public static float Wrap(float deg) => deg - 360*Floor((deg+180)/360);
        public static float Smooth(float t) { t=Math.Clamp(t,0,1); return t*t*(3-2*t); }
    }

    // One reproducible stream per map and one for the host. A seed is a full checkpoint.
    [Serializable] public struct Dice
    {
        public uint state;
        public Dice(int seed) { state=(uint)seed; }
        public uint Next()
        {
            uint z = (state += 0x9E3779B9);
            z=(z^(z>>16))*0x21f0aaad;
            z=(z^(z>>15))*0x735a2d97;
            return z^(z>>15);
        }
        public int Roll(int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            uint limit = uint.MaxValue - uint.MaxValue%(uint)count;
            uint n;
            do n=Next(); while(n>=limit);
            return (int)(n%count);
        }
        public float Unit() => (Next()>>8)/16777216f;
        public float Range(float a,float b) => a+(b-a)*Unit();
        public bool Percent(int chance) => Roll(100)<chance;
        public void Shuffle<T>(System.Collections.Generic.IList<T> list)
        {
            for(int i=list.Count-1;i>0;i--) {
                int j=Roll(i+1);
                (list[i],list[j])=(list[j],list[i]);
            }
        }
    }
}
