#if ABYSS_QA
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        void TitleReview()
        {
            if(chapter==0)
            {
                if(frame==22)Shot("A-Idle");
                if(frame==28)Next();
                return;
            }
            if(n>=7)
            {
                Stage.Example=null;
                if(frame==14)Done();
                return;
            }
            var scene=(Episode)n;
            Stage.Example=scene;
            if(chapter==1)
            {
                Stage.ExampleTime=frame/24f;
                if(frame==11 || frame==18 || frame==26 || frame==35 || frame==43 || frame==53 || frame==65 || frame==74)
                    Shot("B-"+n+"-"+frame);
                if(frame>=Episodes.Duration(scene)*24)Phase();
            }
        }
    }
}
#endif
