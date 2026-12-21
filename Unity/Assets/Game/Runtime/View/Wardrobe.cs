using UnityEngine;
using Abyss.Core;
using static UnityEngine.Mathf;
using static Abyss.HoldPose;

namespace Abyss
{
    // Keep both hinges, the backlash of the brass rings and chewing on the
    // recorded soundtrack. The interested visitor varies with the session.
    sealed class Wardrobe
    {
        readonly Transform tongue;
        readonly SkinnedMeshRenderer surface;
        readonly Transform[] iris=new Transform[2],brow=new Transform[2];
        readonly Vector3[] baseIris=new Vector3[2],baseBrow=new Vector3[2],pupil=new Vector3[2];
        readonly int roll,flex,curl;
        float keen;
        public float Reach{get;private set;}
        public bool Shapes=>roll>=0 && flex>=0 && curl>=0;
        public Wardrobe(GameObject cabinet)
        {
            const string prefix="Closet.Carcass.";
            for(int i=0;i<2;i++)
            {
                string side=i==0?"L":"R";
                iris[i]=cabinet.Part(prefix+"Eye"+side+".Iris");
                brow[i]=cabinet.Part(prefix+"Brow"+side);
                baseIris[i]=iris[i].localPosition;baseBrow[i]=brow[i].localPosition;
            }
            tongue=cabinet.Part(prefix+"Tongue");
            surface=tongue.GetComponentInChildren<SkinnedMeshRenderer>();
            roll=FindShape("Roll");flex=FindShape("Flex");curl=FindShape("Curl");
        }
        int FindShape(string key)
        {
            if(!surface)return -1;
            var mesh=surface.sharedMesh;
            for(int i=0;i<mesh.blendShapeCount;i++)
                if(mesh.GetBlendShapeName(i).EndsWith(key))return i;
            return -1;
        }
        public void Frame(PlayerState guest,Vector3 where,bool alert,float t,float clock,float dt)
        {
            keen=Lerp(keen,alert?1:0,1-Exp(-dt*7.75f));
            float anticipation=Arch(t,.012f,.28f,.662f,.871f)+Arch(t,2.035f,2.25f,2.494f,2.873f);
            float bite=Arch(t,.963f,1.289f,1.923f,2.237f)*Sin((t-1.11f)*19.38f);
            for(int i=0;i<2;i++)
            {
                var socket=iris[i].parent;
                var dir=socket.InverseTransformDirection((where-socket.position).normalized);
                // Eye surface is an ellipsoid. Keep the pupils seated as the lids close.
                var wanted=baseIris[i]+new Vector3(.123f*dir.x,.022f*dir.x*dir.x+.009f*dir.z*dir.z,.061f*dir.z);
                pupil[i]=Vector3.Lerp(pupil[i],wanted,1-Exp(-dt*12.23f));
                iris[i].localPosition=Vector3.Lerp(iris[i].localPosition,pupil[i],keen);
                float rise=.013f*Sin(clock*1.98f+i)+.046f*anticipation+.024f*bite+(i==0?.021f:-.014f)*keen;
                brow[i].localPosition=baseBrow[i]+Vector3.forward*rise;
                brow[i].localRotation=Quaternion.Euler(0,(i==0?-1:1)*rise*141,0);
            }
            float catchTime=Arch(t,.216f,.512f,.59f,1.019f);
            float returnTime=Arch(t,2.147f,2.377f,2.438f,2.718f);
            Reach=catchTime+returnTime;
            if(Shapes)
            {
                surface.SetBlendShapeWeight(roll,100*(Arch(t,.224f,.373f,.465f,.62f)+Arch(t,2.18f,2.297f,2.351f,2.482f)));
                surface.SetBlendShapeWeight(flex,100*(Arch(t,.459f,.526f,.611f,.869f)+Arch(t,2.299f,2.417f,2.519f,2.656f)));
                surface.SetBlendShapeWeight(curl,100*(Arch(t,.479f,.591f,.76f,.953f)+Arch(t,2.14f,2.295f,2.387f,2.504f)));
            }
            if(guest==null || Reach<.001f)return;
            var line=Vector3.ProjectOnPlane(guest.from.U()-tongue.position,Vector3.up);
            var extent=tongue.localScale;
            float length=Clamp((line.magnitude+.047f)/1.70f,.42f,1.57f);
            extent.y=.068f+(length-.068f)*(catchTime+.924f*returnTime);
            tongue.localScale=extent;
            // Adjust only the extension and the horizontal angle; the clip still
            // supplies the original lift. Constrain lateral travel at the fangs.
            var axis=Vector3.ProjectOnPlane(tongue.TransformDirection(Vector3.down),Vector3.up);
            float yaw=Vector3.SignedAngle(axis,line,Vector3.up);
            tongue.rotation=Quaternion.AngleAxis(Clamp(yaw,-31,31)*Reach,Vector3.up)*tongue.rotation;
        }
    }

    public sealed partial class WorldView
    {
        Wardrobe wardrobe;
        void GazeAtVisitors(PlayerState customer,bool changing,float dt)
        {
            var origin=layout.At("Closet",0,-.655f,2.59f).U();
            var front=Angle("Closet")*Vector3.back;
            float closest=5.8f*5.8f;
            Vector3 where=origin+front*2;
            bool alert=customer!=null;
            if(alert)where=customer.Eye(rules).U();
            else foreach(var q in world.players)
            {
                if(!q.Alive || !q.connected)continue;
                var target=q.Eye(rules).U();
                var delta=target-origin;
                if(Vector3.Dot(delta,front)<.048f || delta.sqrMagnitude>closest)continue;
                closest=delta.sqrMagnitude;alert=true;where=target;
            }
            wardrobe.Frame(changing?customer:null,where,alert,changing?customer.poseTime:0,elapsed,dt);
        }
#if ABYSS_QA
        internal (bool shapes,float reach) CabinetDetail()=>(wardrobe.Shapes,wardrobe.Reach);
#endif
    }
}
