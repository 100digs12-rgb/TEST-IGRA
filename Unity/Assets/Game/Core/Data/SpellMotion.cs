using System;

namespace Abyss.Core
{
    [Serializable] public sealed class SpellMotion
    {
        [Serializable] public sealed class Shape
        {
            public float burst_s,front_s,hold_s,height_m;
            public int rays;
            public string hue,detail;
            public bool Valid=>front_s>0 && front_s<hold_s && hold_s<burst_s && height_m>0 &&
                rays>=3 && rays<=16 && Color(hue) && Color(detail);
            static bool Color(string key)=>key?.Length==6 && int.TryParse(key,
                System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out _);
        }
        public Shape ice,venom,rift,life,coal;
        public float thread_s,threadBurst_s,shotFade_s,spiritTrail_s,radiusLimit_m;
        public Shape For(School type)=>type switch {
            School.Frost=>ice,School.Poison=>venom,School.Rage=>rift,School.Heal=>life,_=>coal
        };
        public bool Valid=>ice?.Valid==true && venom?.Valid==true && rift?.Valid==true &&
            life?.Valid==true && coal?.Valid==true && thread_s>0 && threadBurst_s>0 && shotFade_s>thread_s &&
            spiritTrail_s>0 && radiusLimit_m>0;
    }
}
