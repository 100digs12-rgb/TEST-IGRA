using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Abyss.Core;
using static Abyss.Ink;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Ink ink;
        StartupSequence startup;
        Texture2D developerLogo;
        internal static bool StartupSkipPressed=>Keyboard.current?.spaceKey.wasPressedThisFrame==true;
        public Font Labels=>ink?.Face??Art.font;
        bool wheel;
        int direction=-1;
        Panel former;
        int selected,loadout,section,scroll,colour,skin;
        float spin,swelling,quiver;
        double previousFrame;
        float fps;
        readonly string[] gestures={"Помахать","Смеяться","Зевнуть","Ликовать"};
        readonly string[] seatedGestures={"Позвать","Хохотать","Зевнуть","Поболеть"};
        Color[] rarities;
        string Key(int k)=>Input.KeyName(k);
        Color Gem(int n)=>n<0?faint:rarities[Math.Min(3,n)];
        partial void InitMenus()
        {
            ink=new Ink(this);
            rarities=Array.ConvertAll(Rules.player.gems,ConvertSpace.Hex);
            ShowTitle();
            if(!IsQA)BeginStartup();
        }
        void BeginStartup()
        {
            developerLogo=Resources.Load<Texture2D>("DeveloperLogo");
            startup=new StartupSequence(developerLogo!=null);
        }
        void Choose(Choice c,int arg=0,int value=0,int item=0)
        {
            Orders.choice=c;Orders.arg=arg;Orders.arg2=value;Orders.item=item;
        }
        partial void FocusPause()
        {
            wheel=false;SetPause(true);PauseStart();
        }
        partial void PauseStart();
        partial void MenuKeys(bool cancel,ref bool used);
        partial void UserInterface();
        partial void MoreHUD();
        partial void LiftInfo();
        partial void OnAlerts();
        partial void OverlayQA();
        partial void OverlayEnd();
        partial void ReadMenus()
        {
            if(IsQA || startup!=null)return;
            if(Focused && DeveloperProfile && Keyboard.current?.f1Key.wasPressedThisFrame==true &&
                (!Paused || page==Page.Pause || page==Page.Developer) && question==Question.None)
            {
                ToggleDeveloper();return;
            }
            bool cancel=Keyboard.current?.escapeKey.wasPressedThisFrame==true;
            if(Inspecting)
            {
                if(cancel){inspecting=false;Input.Sync(Me);}
                return;
            }
            bool used=false;
            MenuKeys(cancel,ref used);
            if(used||Me==null){wheel=false;return;}
            if(cancel)
            {
                if(wheel){wheel=false;return;}
                if(Paused)SetPause(false);
                else if(Me.panel!=Panel.None)Choose(Choice.Close);
                else FocusPause();
                return;
            }
            if(Paused || Me.panel!=Panel.None || !Me.Alive || World.lift.LockMovement || Me.Busy || Me.lockId>=0 ||
               Me.grabbedBy>=0 || Me.Bag.carry!=null || !Me.grounded || Me.motion>.04f)
            {
                wheel=false;
                return;
            }
            if(Input.Tap(16) && !wheel)
            {
                wheel=true;direction=-1;
                return;
            }
            if(wheel && !Input.Held(16))
            {
                wheel=false;
                if(direction>=0)Choose(Choice.Gesture,direction);
            }
        }
        void EnterPanel()
        {
            selected=loadout=section=scroll=0;spin=swelling=quiver=0;
            if(Me==null)return;
            colour=Me.record.team;skin=Me.record.skin;
            if(former==Panel.Closet)section=Math.Max(0,skin-1);
            if(former==Panel.Forge)
            {
                if(Simulation.IsForged(Me.Held))selected=Me.Held.id;
                else foreach(var slot in Me.Bag.slots)if(Simulation.IsForged(slot.Top)){selected=slot.Top.id;break;}
            }
        }
        partial void Paint()
        {
            if(startup!=null)
            {
                startup.Tick(Now,Focused,!IsQA && StartupSkipPressed);
                if(startup.Current!=StartupSequence.Screen.Finished)
                {
                    ink.Start(false);
                    DrawStartup();
                    ink.Finish();
                    return;
                }
                startup=null;
                developerLogo=null;
                consumePointer=true;
            }
            var p=Me;
            bool ui=IsMenu || Paused || p==null || p.panel!=Panel.None || wheel;
            ink.Start(ui && Focused,ui?1:Config.hud);
            ReviewRate();
            MonitorBalance();
            OverlayQA();
            if(IsMenu || Paused)
            {
                UserInterface();
            }
            else if(Inspecting)
            {
                ink.Text("Пауза    •    WASD   полёт      Q / E   высота      Shift   быстрее      Esc   вернуться      F1   меню",
                    ink.X-490,ink.H-55,980,40,17,cream,C);
            }
            else if(p!=null)
            {
                if(former!=p.panel){former=p.panel;EnterPanel();}
                if(Ready || World.lift.Riding)
                {
                    if(p.panel!=Panel.None && p.panelDelay<=0)StationMenu();
                    else
                    {
                        ActiveHUD();
                        MoreHUD();
                        if(wheel)GesturePicker();
                    }
                }
                LiftInfo();
                if(!Ready && World.lift.stage==Passage.Ground)Loading();
                Alert();
            }
            OnAlerts();
            VoiceIndicators();
            if(Config.fps)
            {
                double d=Now-previousFrame;
                fps=Mathf.Lerp(fps,(float)(1/Math.Max(d,.001)),.065f);
                ink.Text(Mathf.RoundToInt(fps)+" FPS",12,ink.H-29,120,23,15,cream,L,true,ink.Digits);
            }
            previousFrame=Now;
            ink.Finish();
            OverlayEnd();
        }
        void Loading()
        {
            ink.Rect(0,0,ink.W,ink.H,night);
            ink.Img(Art.insignia,ink.X-65,ink.Y-124,130,130);
            ink.Text("Загрузка",ink.X-200,ink.Y+12,400,38,25,gold,C,true,ink.Title);
            ink.Rect(ink.X-115,ink.Y+67,230,4,brown);
            ink.Rect(ink.X-115,ink.Y+67,230*Stage.Progress,4,honey);
        }
        string Talent(School school,int tier,int level)
        {
            var s=Rules.staff;
            bool high=level==s.levels[3];
            if(level==s.levels[2])
                return school==School.Fire?s.stream.ultimates[tier]:s.Ultimate(school);
            if(!high && level!=s.levels[1])return null;
            return school switch {
                School.Fire=>high?"Усиленный поджог":"Поджог",
                School.Frost=>high?"Заморозка за три удара":"Замедление",
                School.Poison=>high?"Усиленный яд":"Отравление",
                School.Rage=>"Прямой урон ×"+(high?s.schools.rage.master:s.schools.rage.trained).ToString("0.##").Replace('.',','),
                _=>"Дальность "+(Rules.player.attack_range_m+s.schools.heal.bonus_m[high?1:0]).ToString("0")+" м"
            };
        }

        bool ForgeText()
        {
            if(!Stage.SmithResult(Me.Id,out var pos,out float t,out bool success,out int level,out var school,out int tier))return false;
            if(t>2.168f)return true;
            if(!Project(pos.Sim(),out var pt))pt=new Vector2(ink.X,ink.Y);
            string unlocked=success?Talent(school,tier,level):null;
            float top=ink.Alpha;
            ink.Alpha*=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.081f))*Mathf.Clamp01((2.168f-t)*2.12f);
            float x=Mathf.Clamp(pt.x,177,ink.W-177);
            float y=Mathf.Clamp(pt.y-97-55*Mathf.Sqrt(t*.47f),43,ink.H-165);
            ink.Text(success?"Уровень "+level:"Без изменений",x-174,y-23,348,43,29,success?honey:cream,C,true,ink.Title);
            if(unlocked!=null)
                ink.Text(unlocked,x-170,y+16,340,32,21,Color.Lerp(Gem(tier),milk,.591f),C,true,null,false,true,0,true);
            ink.Alpha=top;
            return true;
        }

        void Alert()
        {
            var p=Me;
            if(p.noticeTime<=0 || string.IsNullOrEmpty(p.notice))return;
            if((p.notice=="Без изменений" || p.notice.StartsWith("Посох усилен",StringComparison.Ordinal)) && ForgeText())return;
            float w=Mathf.Clamp(36+p.notice.Length*11,200,ink.W-32);
            bool menu=p.panel!=Panel.None;
            float y=menu?ink.H-48:ink.H-141;
            float a=ink.Alpha;
            ink.Alpha*=Mathf.Clamp01(p.noticeTime*4);
            ink.Frame(ink.X-w*.5f,y,w,35,A(brass,.7f),A(night,.87f),9,1);
            ink.Text(p.notice,ink.X-w*.5f+6,y,w-12,35,18,cream,C,true,null,false,true,0,true);
            ink.Alpha=a;
        }
        void GesturePicker()
        {
            float x=ink.X,y=ink.Y;
            var diff=new Vector2(ink.MX-x,ink.MY-y);
            direction=diff.sqrMagnitude<35*35?-1:Mathf.RoundToInt(Mathf.Atan2(diff.x,-diff.y)*2/Mathf.PI+4)%4;
            ink.Disc(x,y,162,A(night,.71f));
            var names=Me.Seated?seatedGestures:gestures;
            for(int i=0;i<4;i++)
            {
                bool on=i==direction;
                ink.Ring(x,y,159,94,A(on?gold:brass,on?.71f:.47f),.239f,i*90-43);
                ink.Ring(x,y,162,2,on?milk:brass,.239f,i*90-43);
                var p=new Vector2(Mathf.Sin(i*Mathf.PI/2),-Mathf.Cos(i*Mathf.PI/2))*111;
                ink.Text(names[i],x+p.x-61,y+p.y-18,122,36,19,on?milk:cream);
            }
            ink.Disc(x,y,54,plum);ink.Ring(x,y,54,2,gold);
            ink.Text(Key(16),x-50,y-35,100,36,24,gold);
            ink.Text("отпустите",x-55,y,110,30,15,cream);
        }
    }
}
