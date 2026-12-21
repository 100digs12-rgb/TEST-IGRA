#if ABYSS_QA
using UnityEngine;
using Abyss.Core;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal float PalmGap(Enemy e)
        {
            var a=machines[e.id];
            if(e.mind==Mind.Drag)return Vector3.Distance(e.hand.U(),a["Palm0"].Offset(Ribs));
            float gap=0;
            for(int j=0;j<2;j++)
            {
                float side=j==0?1:-1;
                float reach=1;
                var wrist=a[j==0?"Palm0":"Palm1"].bone;
                foreach(var section in a.soles.sections)
                {
                    if(!section.anchor.IsChildOf(wrist))continue;
                    var m=a.root.worldToLocalMatrix*section.anchor.localToWorldMatrix;
                    foreach(var p in section.points)reach=Min(reach,side*m.MultiplyPoint3x4(p).x);
                }
                gap+=reach;
            }
            return gap;
        }
        internal float MalletGap(Enemy e)
        {
            var a=machines[e.id];
            int i=Sin(e.age*PI*Enemy.AlarmBeats)<0?0:1;
            var center=a[mallets[i]].Offset(StickTip(i==0?1:-1));
            var drum=a["Kettle"];
            var normal=drum.Rotation*DrumNormal;
            return Vector3.Dot(center-drum.Offset(Vector3.up*.203f),normal)-stickRadius;
        }
        internal (float bottom,float error,float nose) Witness(Enemy e,Mesh mesh,List<Vector3> samples)
        {
            if(!machines.TryGetValue(e.id,out var a) || !a.go.activeInHierarchy)return (float.NaN,0,0);
            a.skin.BakeMesh(mesh);
            mesh.GetVertices(samples);
            float bottom=float.PositiveInfinity;
            var m=a.skin.transform.localToWorldMatrix;
            foreach(var p in samples)bottom=Min(bottom,m.MultiplyPoint3x4(p).y);
            var nose=e.breed==Breed.Mouse?a["Back.Chin"].bone.position-a["Back"].bone.position:Vector3.zero;
            return (bottom-e.p.y,a.soles.Lowest()-bottom,Vector3.Dot(nose,e.facing.U()));
        }
    }

    public sealed partial class GameApp
    {
        readonly List<Vector3> sampleBuffer=new List<Vector3>(19600);
        Mesh auditRig;
        float minY,maxY,groundError,worst,forwardMin;
        int rigSamples,counts;
        float closest,deepest;
        string worstPhase;
        void ObserveRig(Enemy enemy)
        {
            if(frame<4)return;
            if(!auditRig)
            {
                auditRig=new Mesh{name="QA подошва"};
                minY=forwardMin=1000;maxY=-1000;groundError=0;worst=0;rigSamples=0;counts=0;closest=1;deepest=0;
            }
            if(enemy.breed==Breed.Drummer && enemy.mind==Mind.Alarm)
            {
                float gap=Stage.MalletGap(enemy);
                deepest=Min(gap,deepest);
                if(Abs(Sin(enemy.age*PI*Enemy.AlarmBeats))>.91f)
                {
                    closest=Min(closest,Abs(gap));counts++;
                }
            }
            if(enemy.breed==Breed.Clown && (enemy.mind==Mind.Drag && enemy.age>.06f ||
                enemy.attack==2 && (enemy.mind==Mind.Prime && enemy.Phase>=.987f || enemy.mind==Mind.Recover && enemy.Phase<.32f)))
            {
                float gap=Stage.PalmGap(enemy);
                deepest=Min(gap,deepest);closest=Min(closest,Abs(gap));counts++;
            }
            // Very short flight. Capture every visible pose so a late frame
            // cannot place both samples on opposite sides of the apex.
            if(frame%3!=0 && enemy.mind!=Mind.Strike)return;
            var check=Stage.Witness(enemy,auditRig,sampleBuffer);
            if(float.IsNaN(check.bottom))return;
            rigSamples++;
            if(check.bottom<minY)
            {
                minY=check.bottom;worst=age;worstPhase=enemy.mind.ToString();
            }
            maxY=Max(maxY,check.bottom);
            groundError=Max(groundError,Abs(check.error));
            forwardMin=Min(forwardMin,check.nose);
        }
        void ReportRig(Enemy e)
        {
            if(auditRig)UnityEngine.Object.Destroy(auditRig);
            auditRig=null;
            Debug.Log($"ABYSS contact {e.breed} #{n} samples={rigSamples} floor=[{minY:F4},{maxY:F4}] at {worstPhase} {worst:F3}s cloud={groundError:F4} forward={forwardMin:F4}");
            if(n==3 && e.breed==Breed.Drummer)
            {
                Debug.Log($"ABYSS contact drum {counts} beats sampled nearest={closest:F6}, penetration={deepest:F6}");
                Require(counts>0 && closest<.005f && deepest>-.007f,"Контакт с барабаном");
            }
            if(e.breed==Breed.Clown && (n==4 || n==5 || n==6))
            {
                Debug.Log($"ABYSS contact palm {n} samples={counts} nearest={closest:F6} penetration={deepest:F6}");
                Require(counts>0 && closest<.035f && deepest>-.027f,"Контакт кисти "+n);
            }
            Require(minY>-.01f,"Опора лап, сапог и колёс "+e.breed);
            Require(rigSamples>0 && groundError<.03f,"Крайние точки "+e.breed);
            if(e.breed==Breed.Mouse)
                {
                Require(forwardMin>.15f,"Голова по направлению прыжка");
                Require(maxY>.36f,"Высота прыжка Щёлки");
            }
        }
    }
}
#endif
