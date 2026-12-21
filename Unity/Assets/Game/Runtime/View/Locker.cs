using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Transform lockL,lockR,lockerTop,lockerCore;
        Vector3 lockerOrigin;
        float chestLight,closetSheen;
        static readonly int lockerID=Shader.PropertyToID("_Locker");

        void FitLocker()
        {
            var box=modules["Chest"];
            lockL=box.Part("Chest.Lid.Clasp-1");
            lockR=box.Part("Chest.Lid.Clasp1");
            lockerTop=box.Part("Chest.Lid");
            lockerCore=box.Part("Chest.Core");
            lockerOrigin=layout.At("Chest",0,0,.596f).U();
            closetSheen=0;
            Lid(0,0);
        }

        void Lid(float open,float dt)
        {
            // Operate from both ends of the same (replicated) degree of opening.
            // A stiff hook has to lift off its pin before the hinge can move.
            float tilt=HoldPose.Ease(open,.127f,.864f);
            float bump=Sin(PI*HoldPose.Ease(open,.772f,.99f));
            float arc=68.7f*tilt+1.23f*bump;
            float hook=HoldPose.Ease(open,.007f,.171f);
            float latch=hook*(63-47*HoldPose.Ease(open,.183f,.74f))+8.3f*Sin(PI*HoldPose.Ease(open,.146f,.347f));
            lockL.localRotation=Quaternion.AngleAxis(-latch,Vector3.right);
            lockR.localRotation=Quaternion.AngleAxis(-latch+1.71f*Sin(PI*hook),Vector3.right);
            lockerTop.localRotation=Quaternion.AngleAxis(-arc,Vector3.right);
            chestPlayed=open>0;
            chestLight=HoldPose.Ease(open,.16f,.713f);
            lockerCore.localPosition=new Vector3(0,Lerp(.267f,.613f,chestLight),0);
            Shader.SetGlobalVector(lockerID,new Vector4(lockerOrigin.x,lockerOrigin.y,lockerOrigin.z,chestLight));
            if(chestLight>.08f && Chance(27*chestLight,dt))
            {
                var point=lockerOrigin+new Vector3(Random(-1.106f,1.106f),-.021f,Random(-.411f,.41f));
                sparks.Add("Phantom",point,new Vector3(Random(-.061f,.081f),Random(.46f,.941f),-.084f),
                    Random(.01f,.025f),Random(.543f,.996f),-.054f);
            }
        }

        void HomeGlow()
        {
            ForgeTrails();Payout();
            if(chestLight>.001f)
                grading.Wash(lockerOrigin+Vector3.up*.123f,new Color(.016f,.591f,1),.473f,1.932f,chestLight);
            if(closetSheen>.001f)
                grading.Wash(layout.At("Closet",0,-.726f,1.55f).U(),new Color(.472f,.076f,1),.245f,1.993f,closetSheen);
            if(metalFlash>.001f)
                grading.Wash(impactPoint,new Color(1,.318f,.032f),.418f,1.373f,metalFlash);
        }
    }
}
