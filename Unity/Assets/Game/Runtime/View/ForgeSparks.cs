using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        float sealFade,impactAge,resultTime;
        int impactIndex,resultActor,resultLevel,resultTier,temper;
        School resultSchool;
        bool resultSuccess;
        int smithLevel;
        Vector3 sealBurst,impactPoint,resultOrigin;
        static readonly Color rubyLight=new Color(1,.018f,.006f);
        static readonly Color orangeSpark=new Color(1,.342f,.018f);
        static readonly Color hotTip=new Color(1,.76f,.289f);
        static readonly Color[] gemLight={
            new(.035f,.289f,1),new(.042f,1,.177f),new(.571f,.071f,1),new(1,.321f,.023f)};
        void ResetMetal()
        {
            sealFade=impactAge=resultTime=10;
            impactPoint=resultOrigin=crystalTop;
            temper=0;
        }
        // Every hot point follows a continuous curve relative to the contact.
        // Generate the short line between samples analytically, even at 30 Hz.
        void ForgeTrails()
        {
            if(smithWeapon!=null)temper=smithWeapon.item.weapon.rarity;
            Color gem=gemLight[Clamp(temper,0,3)];
            if(sealFade<.61f)
            {
                float power=1-InverseLerp(.112f,.566f,sealFade);
                Twinkle(sealBurst,.079f,rubyLight,power*1.41f,sealFade*6);
                grading.Wash(sealBurst,rubyLight,.391f,1.119f,power);
                if(app.Config.particles>0)
                for(int j=0;j<20;j++)
                {
                    float t=(sealFade-.015f*(j%6))/(.283f+.034f*(j%7));
                    if(t<0 || t>=1)continue;
                    float a=2.399963f*j,z=.104f+.031f*Sin(j*21);
                    Vector3 K(float u)=>Vector3.Lerp(sealBurst,crystalTop,u*u)
                        +(Orbit(a+u*u*5.61f)*z+Vector3.up*(.08f*Sin(a)+.11f*u))*(1-u)*(1+1.63f*Sin(u*PI));
                    var p=K(t);
                    float v=.001f+.0037f*Sin(t*PI);
                    Thread(K(Max(0,t-.126f)),p,Bright(rubyLight,.045f),Bright(rubyLight,2.38f),.00027f,v);
                    Twinkle(p,.014f,Color.Lerp(rubyLight,hotTip,.437f*t),1.81f,t*PI);
                }
            }
            if(impactAge<.429f)
            {
                float t=impactAge;
                float light=1-InverseLerp(.036f,.215f,t);
                float force=impactIndex==3?1.09f:.869f;
                Twinkle(impactPoint,.107f*force,gem,1.47f*light);
                if(app.Config.particles>0)
                for(int j=0;j<19+impactIndex*3;j++)
                {
                    float q=t/(.186f+.019f*(j%11));
                    if(q>=1)continue;
                    var direction=Orbit(j*2.39996f+impactIndex*1.92f);
                    var v=(direction*(.956f+1.703f*Abs(Sin(31*j+1)))+
                        Vector3.up*(.391f+1.279f*Abs(Sin(j*2.71f))))*force;
                    Vector3 K(float time)=>impactPoint+v*time-Vector3.up*(4.83f*time*time);
                    Vector3 p=K(t);
                    Color hue=j%3==0?gem:orangeSpark;
                    float power=(1-q)*(1-.57f*q);
                    Thread(K(Max(0,t-.044f)),p,Bright(hue,.181f*power),Bright(hue,3.713f*power),
                        .0007f,.0054f*(1-q));
                    if(j%3!=0)Twinkle(p,.019f,hotTip,2.848f*power,q*9);
                }
            }
            if(resultTime>.923f || !resultSuccess)return;
            gem=gemLight[Clamp(resultTier,0,3)];
            float charge=HoldPose.Arch(resultTime,.017f,.092f,.37f,.728f);
            grading.Wash(resultOrigin,gem,.581f,1.444f,charge);
            Twinkle(resultOrigin,.131f*charge,gem,charge*1.61f,resultTime*4.82f);
            if(app.Config.particles<=0)return;
            for(int j=0;j<33;j++)
            {
                float t=(resultTime-.008f*(j%9))/(.095f+.041f*(j%4));
                if(t<0 || t>=1)continue;
                var e=Orbit(j*2.4f+t*.585f)*(.236f+.216f*Abs(Sin(j*51f)))+
                    Vector3.up*(.072f+.284f*Abs(Sin(j*8f)));
                var p=resultOrigin+e*(1-t*t);
                var start=resultOrigin+e*(1-Max(0,t-.128f)*Max(0,t-.128f));
                Thread(start,p,Bright(gem,.1f),Bright(gem,1.842f),.0004f,.004f);
                Twinkle(p,.014f,gem,2.064f,j*.628f+t);
            }
        }
        public bool SmithResult(int actor,out Vector3 where,out float since,out bool success,out int level,out School school,out int tier)
        {
            where=resultOrigin;since=resultTime;success=resultSuccess;level=resultLevel;school=resultSchool;tier=resultTier;
            return !Factory && resultActor==actor && resultTime<3.12f;
        }
    }
}
