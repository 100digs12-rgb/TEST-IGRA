using System;

namespace Abyss.Core
{
    [Serializable] public sealed class ToyMotion
    {
        public float mouseStride_m,mouseStep_m,mouseAnkle_m,mouseJump_deg;
        public float marchStride_m,marchStep_m,wheelRadius_m,echo_s;
        public float lineTravel_m,lineRoller_m,lineJam_s,lineReach_m,needleDepth_m,needleRate_hz,needleWait_s;
        public float pressureReach_m,pressureWait_s,ventStart_s,ventEnd_s,pressHit_s,pressStroke_m;
        public float[] flip,beastSwing_m,earLag_s;
        public bool Valid=>mouseStride_m>0 && mouseStep_m>0 && mouseAnkle_m>0 &&
            marchStride_m>0 && marchStep_m>0 && wheelRadius_m>0 && echo_s>0 &&
            lineTravel_m>0 && lineRoller_m>0 && lineJam_s>0 && lineReach_m>0 &&
            pressureReach_m>0 && pressureWait_s>2.3f && ventStart_s>0 && ventEnd_s>ventStart_s &&
            pressHit_s>.5f && pressStroke_m>0 && needleWait_s>0 && needleRate_hz>0 && needleDepth_m>0 &&
            flip?.Length==3 && flip[0]>0 && flip[1]>flip[0] && flip[2]>flip[1] && flip[2]<=1 &&
            beastSwing_m?.Length==3 && earLag_s?.Length==3 && Array.TrueForAll(earLag_s,t=>t>0);
    }
}
