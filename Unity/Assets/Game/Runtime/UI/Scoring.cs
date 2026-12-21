using System;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        bool Project(V worldPosition,out Vector2 pixel)
        {
            Vector3 pt=Stage.eye.WorldToViewportPoint(worldPosition.U());
            pixel=new Vector2(pt.x*ink.W,(1-pt.y)*ink.H);
            return pt.z>0 && pt.x>=-.05f && pt.x<=1.05f && pt.y>=-.15f && pt.y<=1;
        }
        void Numeral(string line,float x,float y,float a,int size)
        {
            Color rim=A(Color.black,a);
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                ink.Text(line,x-120+Mathf.Cos(angle)*2,y-31+Mathf.Sin(angle)*2,240,62,size,rim,C,true,ink.Digits,false,false);
            }
            ink.Text(line,x-120,y-31,240,62,size,new Color(1,.17f,.11f,a),C,true,ink.Digits,false,false);
        }
        partial void MoreHUD()
        {
            if(!World.lift.Locked && !wheel)
            {
                if(!Sim.Away && Sim.Layout.InRange((Stage.PointOfView??Me).p))
                {
                    Rect last=default;
                    foreach(var e in World.enemies)
                    {
                        if(!e.Dummy || e.faded<=World.tick || e.series<=0)continue;
                        float opacity=(e.faded-World.tick)*Rules.Dt/Rules.player.damage_s;
                        if(!Project(e.Crown+V.Up*.183f,out var head))continue;
                        string value=Math.Round(e.series,2).ToString("0.##");
                        int size=Stage.FireFigures>0?31:39;
                        float width=Mathf.Min(240,12+value.Length*size*.61f);
                        float x=Mathf.Clamp(head.x,width/2,ink.W-width/2);
                        float y=Mathf.Max(29,head.y-15);
                        var box=new Rect(x-width/2,y-size*.5f,width,size+6);
                        if(last.Overlaps(box))box.y=last.yMin>box.height+10?last.yMin-box.height:last.yMax;
                        Numeral(value,x,box.y+size*.5f,opacity,size);
                        last=box;
                    }
                }
                if(Stage.Confirmation>0 && Me.Alive)
                {
                    Color tint=A(Stage.StrongHit?gold:cream,Mathf.Min(1,Stage.Confirmation*8));
                    float d=6+14*Stage.Confirmation;
                    for(int i=-1;i<=1;i+=2)
                        for(int j=-1;j<=1;j+=2)
                            ink.Line(ink.X+i*d,ink.Y+j*d,ink.X+i*(d+6),ink.Y+j*(d+6),2.3f,tint);
                }
                var weapon=Me.Held?.weapon;
                if(weapon!=null && Me.Alive && !Me.Busy && !Me.Seated && Me.record.charge>=1 &&
                    !weapon.Cursed && weapon.level>=Rules.staff.levels[2] && Config.tips && Sim.BeamAim(Me)==null)
                {
                    string label=Rules.staff.Ultimate(weapon)+"  ·  "+Key(13);
                    ink.Text(label,ink.W-335,ink.H-169,298,31,17,honey,R);
                }
            }
            FieldHUD();
        }
        partial void FieldHUD();
    }
}
