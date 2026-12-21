#if ABYSS_QA
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class WorldView
    {
        internal float openLocker;
        internal Camera CarLens=>reflection;
        internal bool ViewSubmitted=>grading.Submitted==Time.frameCount;
        internal (Vector3 from,Vector3 to,float fov,float dial,float gate)? lens;
        partial void LodgeLens()
        {
            if(lens is not { } l)return;
            if(openLocker>0)Lid(openLocker,Time.deltaTime);
            eye.transform.position=l.from;
            eye.transform.LookAt(l.to);
            eye.fieldOfView=l.fov;
            eye.cullingMask&=~(1<<28);
        }
        partial void CarStops()
        {
            if(lens is not { } l)return;
            if(l.dial>=0)Dial(l.dial);
            if(l.gate>=0)Grille(l.gate);
        }
    }

    public sealed partial class GameApp
    {
        static readonly (string title,Vector3 at,Vector3 aim,float fov,float dial,float closure)[] perspectives={
            ("Interior",new(.39f,1.875f,-4.58f),new(.167f,1.42f,3.54f),49,-1,0),
            ("Entrance",new(1.25f,1.62f,.69f),new(1.25f,2.074f,6.35f),49,-1,0),
            ("GrateHalf",new(.55f,1.34f,2.49f),new(1.25f,1.494f,6.281f),48,-1,.49f),
            ("Jamb",new(2.16f,1.319f,4.963f),new(3.176f,1.532f,5.864f),57,-1,1),
            ("Face",new(-.38f,2.674f,3.991f),new(.334f,3.323f,5.987f),46,-1,1),
            ("Cabin",new(1.29f,1.546f,6.96f),new(1.25f,1.51f,10.45f),55,-1,0),
            ("Bell",new(1.573f,1.961f,9.573f),new(2.476f,2.098f,10.54f),49,-1,0),
            ("Button",new(2.369f,1.362f,7.521f),new(2.746f,1.259f,6.884f),58,-1,0),
            ("Dome",new(1.264f,1.392f,7.453f),new(1.25f,2.946f,8.52f),58,-1,0),
            ("Fireside",new(-4.434f,1.407f,-1.944f),new(-6.37f,1.374f,5.736f),58,-1,-1),
            ("Fireplace",new(-6.48f,1.35f,1.683f),new(-6.48f,1.28f,5.63f),44,-1,-1),
            ("Candle",new(-7.661f,2.486f,4.608f),new(-8.069f,2.525f,5.56f),43,-1,-1),
            ("Velour",new(-6.157f,1.11f,3.027f),new(-4.113f,.641f,2.875f),44,-1,-1),
            ("Couch",new(-5.781f,1.283f,2.944f),new(-6.241f,.719f,.064f),41,-1,-1),
            ("Parquet",new(-6.214f,2.574f,1.311f),new(-6.204f,.19f,2.359f),58,-1,-1),
            ("Embers",new(-6.969f,1.38f,2.939f),new(-6.479f,1.327f,5.751f),55,-1,-1),
            ("Publican",new(4.227f,1.38f,-.41f),new(7.548f,1.47f,2.644f),43,-1,-1),
            ("Bottles",new(5.324f,1.191f,-4.773f),new(7.194f,1.381f,-1.648f),44,-1,-1),
            ("Balusters",new(-2.082f,1.508f,-1.431f),new(-4.59f,.27f,-4.784f),52,-1,-1),
            ("Steps",new(-7.117f,1.227f,-5.43f),new(-4.281f,-1.138f,-5.227f),55,-1,-1),
            ("Landing",new(-1.466f,-2.998f,.32f),new(-1.925f,-2.256f,-4.263f),58,-1,-1),
            ("Vault",new(.052f,-2.811f,-3.22f),new(0,-2.684f,6.502f),54,-1,-1),
            ("Passage",new(0,-2.818f,2.929f),new(0,-2.751f,6.367f),52,-1,-1),
            ("Score",new(-2.293f,-3.235f,8.631f),new(-1.42f,-3.422f,10.648f),53,-1,-1),
            ("Sconce",new(-1.679f,-2.268f,4.442f),new(-2.721f,-2.48f,5.845f),38,-1,-1),
            ("Worktop",new(-4.937f,-2.712f,3.719f),new(-5.696f,-3.397f,5.433f),32,-1,-1),
            ("Anvil",new(-3.917f,-2.918f,3.029f),new(-5.824f,-3.322f,5.59f),55,-1,-1),
            ("Chest",new(3.837f,-2.751f,2.719f),new(5.678f,-3.702f,5.404f),51,-1,-1),
            ("Catch",new(5.346f,-3.583f,3.719f),new(4.861f,-3.816f,4.724f),33,-1,-1),
            ("OpenLocker",new(6.213f,-2.729f,2.117f),new(5.65f,-3.478f,5.344f),47,-1,-1),
            ("Press",new(-5.593f,-2.664f,-1.554f),new(-8.27f,-3.012f,.28f),55,-1,-1),
        };
        void Lodge()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Warp(new V(-3.03f,0,-1.63f),0);
                Angle();Next();return;
            }
            if(chapter==1)
            {
                if(n>=perspectives.Length){Next();return;}
                var s=perspectives[n];
                Stage.openLocker=s.title=="OpenLocker"?1:s.title=="Catch"?.148f:0;
                Stage.lens=(s.at,s.aim,s.fov,s.dial,s.closure);
                if(age>.433f && frame>9){Shot(s.title);Phase();}
            }
            else
            {
                if(n>4){Done();return;}
                Stage.lens=(new Vector3(1.25f,2.638f,8.33f),new Vector3(1.25f,2.692f,6.88f),34,.25f*n,1);
                if(frame==10){Shot($"Dial-{n*25}");Phase();}
            }
        }

        void Mirrors()
        {
            if(IsMenu){if(frame==15)NewQA();return;}
            if(chapter==0)
            {
                if(frame<16)return;
                Warp(Rules.layout.At("Lift",-.041f,1.401f),0,-9);
                Angle();Next();return;
            }
            if(n>=5)
            {
                if(frame==1)Warp(Rules.layout.At("Lift",0,.811f),180);
                if(frame==6)
                {
                    Require(!Stage.Reflecting && !Stage.CarLens.enabled,"Отражение при взгляде от зеркала");
                    Warp(Rules.layout.At("Lift",0,-3.178f),0);
                }
                if(frame==12)
                {
                    Require(!Stage.Reflecting && !Stage.CarLens.enabled,"Отражение за пределом дистанции");
                    Done();
                }
                return;
            }
            if(frame==1)
            {
                Me.record.skin=n;
                var w=Sim.Run.New(Kind.Staff,3,sequence[n]);
                w.weapon.level=30;
                Me.record.bag=new InventoryState();
                Me.Bag.Add(w,5);
                Me.record.charge=1;
                age=0;
            }
            if(frame==21)
            {
                var c=Stage.CarLens;
                Require(Stage.ViewSubmitted,"Основной кадр кабины "+n);
                Require(Stage.FirstPerson && Stage.Reflecting && !c.enabled && Stage.GlassFrame==Time.frameCount &&
                    c.targetTexture && c.targetTexture.IsCreated(),"Полотно зеркала "+n);
                Require((c.cullingMask&(1<<27))!=0 && (c.cullingMask&((1<<26)|(1<<28)))==0,"Слои отражения");
                var body=Stage.TestActor(LocalId);
                Require(body && body.activeInHierarchy && body.layer==27,"Видимость собственного тела");
                if(c.targetTexture)
                {
                    var sheet=c.targetTexture;
                    var check=RenderTexture.GetTemporary(32,48,0,RenderTextureFormat.ARGB32);
                    var last=RenderTexture.active;
                    Graphics.Blit(sheet,check);
                    RenderTexture.active=check;
                    var sample=new Texture2D(32,48,TextureFormat.RGBA32,false);
                    sample.ReadPixels(new Rect(0,0,32,48),0,0);
                    var pixels=sample.GetPixels32();int bright=0,light=0;
                    foreach(var pixel in pixels){if(pixel.r>82 || pixel.b>87)bright++;light+=pixel.r+pixel.g+pixel.b;}
                    RenderTexture.active=last;
                    RenderTexture.ReleaseTemporary(check);Destroy(sample);
                    Debug.Log($"ABYSS Film skin={n} texture={sheet.width}x{sheet.height} auto={Stage.eye.enabled} coverage={bright} level={light/(3*pixels.Length)}");
                    Require(bright>=69 && light>135000,"Содержимое отражения "+n);
                }
            }
            if(frame==28)Shot("Body"+n);
            if(frame==32)injected.held=Buttons.Crouch;
            if(frame==58)Shot("Sit"+n);
            if(frame==66)injected.held=0;
            if(frame>=87)Phase();
        }
    }
}
#endif
