using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    // One wrist frame and one set of curls for both cameras. The second joint
    // wraps past the far side of the shaft while the thumb opposes the index.
    sealed class CostumeHand
    {
        readonly Transform[] knuckle=new Transform[5],fold=new Transform[5];
        readonly int side;
        readonly int suit;
        readonly float length;
        public CostumeHand(Transform wrist,string name,string suffix)
        {
            side=suffix=="R"?1:-1;
            suit=name[^1]-'0';
            for(int i=0;i<5;i++)
            {
                string pivot=name+".Hand"+suffix+".Digit"+i;
                knuckle[i]=wrist.gameObject.Part(pivot);
                fold[i]=wrist.gameObject.Part(pivot+".Fold");
            }
            length=fold[0]?Mathf.Abs(fold[0].localPosition.x)*1.066f:.046f;
        }
        public Vector3 Tip=>fold[0]?fold[0].TransformPoint(side*length,0,-.007f):
            knuckle[0].TransformPoint(side*.091f,0,-.006f);

        public void Close(Palm palm,float idle)
        {
            float curl=palm.visible?Clamp01(palm.flex):idle;
            float thumb=palm.visible?Clamp01(palm.thumb):.4f*idle;
            for(int j=0;j<4;j++)
            {
                bool point=j==0 && palm.point;
                float k=point?0:Min(1,curl*(.965f+j*.018f));
                float a=point?0:4+j+34*k;
                float b=point?0:4+71*k+2*j*k;
                if(palm.shaft)
                {
                    float foldBias=suit==2?-6:suit==4?4:0;
                    a=10.4f+.62f*j-(suit==2?1.32f:0)-(j==3?3.11f:0);
                    b=(j==1?38:j==3?20:32)+foldBias;
                }
                float spread=(j-1.42f)*(7*palm.spread+2*(1-k));
                knuckle[j].localRotation=Quaternion.Euler(0,side*(fold[j]?a:a+b*.45f),-side*spread);
                if(fold[j])fold[j].localRotation=Quaternion.Euler(0,side*b,0);
            }
            if(palm.shaft)
            {
                knuckle[4].localRotation=Quaternion.Euler(12,side*(suit==4?34:40),side*9);
                fold[4].localRotation=Quaternion.Euler(-9,side*(suit==4?8:12),side*13);
                return;
            }
            bool up=palm.thumb<0;
            knuckle[4].localRotation=Quaternion.Euler(up?34:18*thumb,side*(up?-6:4+49*thumb),
                side*(up?18:-12+42*thumb));
            if(fold[4])fold[4].localRotation=Quaternion.Euler(0,side*(up?5:12+26*thumb),side*(up?-8:18*thumb));
        }
    }
}
