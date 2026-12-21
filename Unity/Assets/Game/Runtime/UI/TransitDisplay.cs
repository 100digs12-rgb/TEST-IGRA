using Abyss.Core;
using UnityEngine;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        partial void LiftInfo()
        {
            var lift=World.lift;
            bool waiting=lift.stage==Passage.Announcing;
            bool departure=lift.stage==Passage.Countdown;
            float x=ink.X;
            if(waiting && Config.subtitles)
            {
                ink.Frame(x-202,22,404,45,A(brass,.73f),A(night,.88f),11,1);
                ink.Text(lift.returning?"Лифт отправляется!":"Лифт в бездну отправляется!",x-200,23,400,43,22,milk);
            }
            if(departure && (!lift.returning || Me.Alive && !Rules.layout.InCabin(Me.p)))
            {
                int count=Sim.Counter;
                var hue=count<=3?red:gold;
                ink.Disc(x,62,47,A(night,.85f));
                ink.Ring(x,62,45,2,brass);
                ink.Ring(x,62,40,4,hue,lift.Left/Rules.factory.countdown);
                ink.Text(count.ToString(),x-43,27,86,66,43,hue,C,true,ink.Digits);
            }
            if(lift.stage==Passage.Failed)
            {
                var shade=V.Smooth(lift.time/.38f);
                ink.Rect(0,0,ink.W,ink.H,A(night,.72f*shade));
                ink.Text("Вылазка провалена",x-300,ink.Y-60,600,62,41,red,C,true,ink.Title);
                ink.Text("Вся команда погибла   ·   −10% дублонов",x-325,ink.Y+6,650,40,22,milk);
            }
            if(lift.stage==Passage.Travel && lift.failure)
            {
                ink.Rect(0,0,ink.W,ink.H,A(night,.93f));
                ink.Text("Возвращение на базу",x-300,ink.Y-30,600,55,33,cream,C,true,ink.Title);
                ink.Rect(x-132,ink.Y+52,264,4,brown);ink.Rect(x-132,ink.Y+52,264*lift.progress,4,gold);
            }
            else if(lift.Riding && World.tick-lift.started>Sim.Ticks(lift.duration+30) && lift.progress<1)
            {
                ink.Text("Загрузка затянулась. Проверьте соединение с командой.",x-355,ink.H-84,710,43,20,milk);
            }
        }
    }
}
