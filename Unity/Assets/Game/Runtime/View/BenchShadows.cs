using Abyss.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        static readonly int imprintsID=Shader.PropertyToID("_Imprints"),
            bearingID=Shader.PropertyToID("_PressBed"),steelID=Shader.PropertyToID("_ForgeBed"),
            toolLineID=Shader.PropertyToID("_Mallet"),metalID=Shader.PropertyToID("_BenchShade"),
            angleID=Shader.PropertyToID("_ForgeAxis"),paymentID=Shader.PropertyToID("_Payout");
        Texture2D imprints;
        static Vector4 Surface(Vector3 p,float w)=>new Vector4(p.x,p.y,p.z,w);
        void BenchShadows()
        {
            if(!imprints)imprints=Resources.Load<Texture2D>("Look/Imprints");
            Shader.SetGlobalTexture(imprintsID,imprints);
            // The maps only apply to the receiving planes, which prevents a
            // silhouette appearing on a piston rod, blade or the side of a chest.
            var stock=Inventory.press;
            var shade=app.Config.shadows switch {0=>0,1=>.78f,_=>1};
            if(stock==null || !arranged.ContainsKey(stock.id))stock=null;
            Shader.SetGlobalVector(bearingID,Surface(pressBed.position,stock==null?-1:Rules.WeaponIndex(stock.weapon)));
            Vector3 face=anvilFace.position;
            float contact=0;
            if(smithWeapon!=null)
            {
                var fit=Gauges(smithWeapon.item);
                var axis=smithWeapon.T.up;
                axis=Vector3.ProjectOnPlane(axis,Vector3.up).normalized;
                var normal=Vector3.Cross(axis,Vector3.up);
                var center=smithWeapon.T.position-axis*fit.Mid-normal*fit.Side;
                center.y=face.y;
                Shader.SetGlobalVector(steelID,Surface(center,Rules.WeaponIndex(smithWeapon.item.weapon)));
                Shader.SetGlobalVector(angleID,new Vector4(axis.x,axis.z,normal.x,normal.z));
                contact=1-HoldPose.Ease(crystalBack.y-face.y,0,.135f);
            }
            else Shader.SetGlobalVector(steelID,Surface(face,-1));
            Vector3 head=hammer.position,grip=malletHandle.position;
            Shader.SetGlobalVector(toolLineID,new Vector4(head.x,head.z,grip.x,grip.z));
            float bench=layout.At("Forge",0,0,layout.sizes["Forge"][2]).y;
            float mallet=1-HoldPose.Ease(head.y-toolRest.y,-.02f,.275f);
            Shader.SetGlobalVector(paymentID,Surface(chute.position,issued>0?HoldPose.Arch(ringDown,.135f,.46f,1.08f,1.531f):0));
            Shader.SetGlobalVector(metalID,new Vector4(shade,contact,bench,mallet));
        }
    }
}
