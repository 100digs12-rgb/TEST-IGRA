using System;

namespace Abyss.Core
{
    [Serializable] public sealed class PerformanceStyle
    {
        public float bounce,sway,forward_deg,hesitate,breaths_hz,spring;
    }
    [Serializable] public sealed class PoseMotion
    {
        [Serializable] public sealed class Transitions
        {
            public float move,crouch,jump,brake,reverse,step;
            public bool Valid=>Check(move)&&Check(crouch)&&Check(jump)&&Check(brake)&&Check(reverse)&&Check(step);
            static bool Check(float s)=>s>=.12f && s<=.31f;
        }
        [Serializable] public sealed class Gaze
        {
            public float eyes,head,shoulders,chest,hips;
            public bool Valid=>eyes>0 && head>eyes && shoulders>head && chest>shoulders && hips>chest;
        }
        public Transitions transition_s;
        public Gaze sight_s;
        public float turn_deg,ankle_m,halfStance_m,stop_m_s,maxTurn_deg_s;
        public float[] stride_m,swingHeight_m;
        public PerformanceStyle[] styles;
        public bool Valid=>transition_s?.Valid==true && sight_s?.Valid==true && turn_deg>20 && turn_deg<70 &&
            ankle_m>0 && halfStance_m>0 && stop_m_s>0 && maxTurn_deg_s>0 && styles?.Length==5 &&
            stride_m?.Length==3 && swingHeight_m?.Length==3 && Array.TrueForAll(stride_m,v=>v>.1f) &&
            Array.TrueForAll(swingHeight_m,v=>v>0) && Array.TrueForAll(styles,s=>s!=null && s.spring>0 && s.hesitate>0);
        public int Pace(bool running,bool crouch)=>crouch?2:running?1:0;
    }
}
