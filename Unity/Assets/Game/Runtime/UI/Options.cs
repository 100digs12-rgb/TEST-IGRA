using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Settings=Abyss.Core.PlayerSettings;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        const int ShaderTab=4;
        static readonly string[] pages={"Графика","Управление","Звук","Игра","Шейдеры"};
        static readonly string[] strengths={"Выкл.","Слабая","Средняя","Сильная"};
        bool previewHeld;
        static readonly string[] tiers={"Низкий","Средний","Высокий","Ультра","Свой"};
        static readonly string[] modes={"Окно","Во весь экран","Без рамки"};
        static readonly string[] shadows={"Нет","Средние","Высокие","Ультра"};
        static readonly string[] textures={"Полные","Половина","Четверть"};
        static readonly string[] levels={"Низкое","Среднее","Высокое","Ультра"};
        static readonly string[] particles={"Мало","Средне","Много","Ультра"};
        static readonly string[] smoothing={"Нет","FXAA","SMAA"};
        static readonly int[] caps={30,45,60,75,90,120,144,165};
        readonly List<Vector2Int> sizes=new List<Vector2Int>();
        int tab,pickResolution,pickMode,bindKey=-1,otherKey,dragSlider=-1,sliderId;
        string requestedKey;
        double keepDisplayUntil;
        float poorRate;
        bool suggested,offer;
        void SetDisplay(int width,int height,int mode)
        {
            if(IsQA || Application.isBatchMode || Application.isEditor)return;
            // Do not request an unsupported exclusive mode when a saved monitor has gone away.
            if(mode==1 && !Screen.resolutions.Any(r=>r.width==width && r.height==height))
            {
                width=1280;height=720;mode=0;
                Notify("Разрешение недоступно. Игра открылась в окне.");
            }
            FullScreenMode to=mode==1?FullScreenMode.ExclusiveFullScreen:
                mode==2?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            if(Screen.width!=width || Screen.height!=height || Screen.fullScreenMode!=to)
                Screen.SetResolution(width,height,to);
        }
        void StartOptions()
        {
            previewHeld=false;
            tab=0;
            sizes.Clear();
            void AddSize(int w,int h)
            {
                var dim=new Vector2Int(w,h);
                if(w>=960 && h>=540 && w<=7680 && h<=4320 && w/(float)h>=1.2f && !sizes.Contains(dim))sizes.Add(dim);
            }
            AddSize(960,540);AddSize(1280,720);
            int maxX=Math.Max(1280,Display.main.systemWidth),maxY=Math.Max(720,Display.main.systemHeight);
            if(maxX>=1600 && maxY>=900)AddSize(1600,900);
            if(maxX>=1920 && maxY>=1080)AddSize(1920,1080);
            foreach(var r in Screen.resolutions)if(r.width<=maxX && r.height<=maxY)AddSize(r.width,r.height);
            AddSize(maxX,maxY);AddSize(Config.width,Config.height);
            sizes.Sort((a,b)=>a.x==b.x?a.y-b.y:a.x-b.x);
            RevertSize();
        }
        void RevertSize()
        {
            pickResolution=Math.Max(0,sizes.IndexOf(new Vector2Int(Config.width,Config.height)));
            pickMode=Config.mode;
        }
        bool PendingDisplay=>pickMode!=Config.mode || sizes[pickResolution].x!=Config.width || sizes[pickResolution].y!=Config.height;
        void PreviewDisplay()
        {
            var size=sizes[pickResolution];
            if(pickMode==1 && !IsQA && !Screen.resolutions.Any(r=>r.width==size.x && r.height==size.y))
            {
                Notify("Выберите разрешение, доступное для полноэкранного режима");
                return;
            }
            SetDisplay(size.x,size.y,pickMode);
            Ask(Question.Display);keepDisplayUntil=Now+15;
        }
        void ConfirmDisplay(bool keep)
        {
            if(keep)
            {
                var size=sizes[pickResolution];
                Config.width=size.x;Config.height=size.y;Config.mode=pickMode;
                SavePreferences();
            }
            else
            {
                RevertSize();
                SetDisplay(Config.width,Config.height,Config.mode);
            }
        }
        void LeaveOptions()
        {
            if(question==Question.Display && !quitting)ConfirmDisplay(false);
            EndMicrophoneCheck();
            SavePreferences();
        }
        void RestoreDefaults()
        {
            EndMicrophoneCheck();
            Config=new Settings{width=Config.width,height=Config.height,mode=Config.mode};
            if(IsQA)Config.master=0;
            bool view=Input.view.back;
            Input.Dispose();
            Input=new Controls(Config,!IsQA);
            if(Me!=null){Input.Sync(Me);Input.view.Reset(view);}
            RevertSize();Stage.Configure();SavePreferences();
        }
        void RequestBinding(string key)
        {
            if(bindKey<0 || !Controls.CanBind(key))return;
            int conflict=Array.IndexOf(Config.keys,key);
            if(conflict>=0 && conflict!=bindKey)
            {
                otherKey=conflict;requestedKey=key;Ask(Question.Swap);
            }
            else SetBinding(key);
        }
        void SetBinding(string key)
        {
            Config.Bind(bindKey,key);bindKey=-1;Input.Rebind();
        }

        // Two separate windows of play below the target are needed before prompting.
        void ReviewRate()
        {
            if(IsQA || suggested || !Ready || IsMenu || Paused || Config.quality==0 ||
                !CanPlay || World.lift.Locked || Stage.TimeInScene<5)return;
            float dt=Math.Min(.2f,Time.unscaledDeltaTime);
            poorRate=Mathf.Max(0,poorRate+(dt>1/26f?dt:-dt*1.6f));
            if(poorRate<12)return;
            suggested=offer=true;
            Notify("Низкая частота кадров. В паузе можно снизить качество графики.",9);
        }
        void SettingsPage()
        {
            float x=ink.X,y=ink.Y;
            if(!Paused)ink.Rect(0,0,ink.W,ink.H,A(night,.6f));
            Folio(x-573,y-335,1146,670,"Настройки");
            if(!ink.down)dragSlider=-1;
            sliderId=0;
            for(int i=0;i<pages.Length;i++)
                if(ink.Button(pages[i],x-532+215*i,y-253,204,42,tab==i))
                {
                    if(tab==2 && i!=2)EndMicrophoneCheck();
                    tab=i;dragSlider=-1;
                }
            float left=x-530,right=x+25,top=y-186;
            if(tab!=ShaderTab)ink.Rect(x-1,top+1,2,389,A(brass,.54f));
            switch(tab)
            {
                case 0:GraphicsPanel(left,right,top);break;
                case 1:ControlsPanel(left,right,top);break;
                case 2:SoundPanel(left,right,top);break;
                case 3:GamePanel(left,right,top);break;
                case ShaderTab:ShaderPanel(left,top);break;
            }
            ink.Separator(x-532,y+237,1064);
            if(tab==ShaderTab)
            {
                if(ink.Button("Рекомендуемые",x-530,y+260,220,48,false,true,19))
                {
                    Config.RecommendedShaders();
                    Stage.ApplyFinish();
                }
            }
            else if(ink.Button("По умолчанию",x-530,y+260,220,48,false,true,19))Ask(Question.Reset);
            if(tab==0 && PendingDisplay)
            {
                if(ink.Button("Применить режим экрана",x-184,y+260,368,48,true))PreviewDisplay();
            }
            else if(tab==ShaderTab)
            {
                if(ink.Button("Удерживайте для просмотра",x-206,y+260,412,48,false,true,19))previewHeld=true;
            }
            else ink.Text("Параметры сохраняются при выходе из настроек",x-291,y+262,582,44,16,faint,C,true,null,false,true,0,true);
            if(ink.Button("Готово",x+310,y+260,220,48,true))Back();
        }
        bool Spinner(float x,float y,string name,string value,ref int v,int length,float width=505)
        {
            ink.Text(name,x,y,width-256,42,19,cream,L,true,null,false,true,0,true);
            x+=width-505;
            ink.Frame(x+259,y+1,246,40,A(brass,.54f),night,6,1);
            ink.Text(value,x+299,y+1,166,40,19,honey,C,true,null,false,true,0,true);
            int d=ink.Button("‹",x+259,y+1,38,38,false,true,25)?-1:
                ink.Button("›",x+467,y+1,38,38,false,true,25)?1:
                ink.Click(x+297,y+1,169,40)?1:0;
            if(d==0)return false;
            v=(v+d+length)%length;
            return true;
        }
        bool SelectOption(float x,float y,string label,ref int v,string[] options,float width=505)=>
            Spinner(x,y,label,options[v],ref v,options.Length,width);
        bool Toggle(float x,float y,string label,ref bool flag,string yes="Вкл.",string no="Выкл.")
        {
            ink.Text(label,x,y,300,42,19,cream,L,true,null,false,true,0,true);
            if(!ink.Button(flag?yes:no,x+306,y+1,199,38,flag,true,18))return false;
            flag=!flag;return true;
        }
        bool Range(float x,float y,string label,ref float value,float min=0,float max=1,float step=.01f,string unit="%")
        {
            int id=sliderId++;
            ink.Text(label,x,y,239,41,19,cream,L,true,null,false,true,0,true);
            float a=x+261,b=a+162,cy=y+21;
            float old=value;
            if(ink.Click(a-10,cy-19,182,38,false))dragSlider=id;
            if(dragSlider==id && ink.down && ink.available)
            {
                float v=Mathf.InverseLerp(a,b,ink.MX);
                value=Mathf.Clamp(Mathf.Round(Mathf.Lerp(min,max,v)/step)*step,min,max);
            }
            float at=Mathf.Lerp(a,b,Mathf.InverseLerp(min,max,value));
            ink.Rect(a,cy-2,162,5,brown);
            ink.Rect(a,cy-2,at-a,5,brass);
            ink.Rect(a,cy-2,at-a,1.5f,honey);
            ink.Rect(at-7,cy-7,14,14,gold,45);
            ink.Rect(at-4,cy-4,8,8,dragSlider==id?aqua:carved,45);
            string s=unit=="%"?Mathf.RoundToInt(value*100)+" %":unit=="°"?Mathf.RoundToInt(value)+"°":value.ToString("0.00");
            ink.Text(s,x+432,y,73,42,18,honey,R);
            return old!=value;
        }
        void GraphicsPanel(float l,float r,float y)
        {
            var s=Config;
            bool general=false;
            if(Spinner(l,y,"Профиль качества",tiers[s.quality],ref s.quality,4))
            {
                s.Preset(s.quality);general=true;offer=false;
            }
            const float row=55;
            var size=sizes[pickResolution];
            Spinner(l,y+row,"Разрешение",size.x+" × "+size.y,ref pickResolution,sizes.Count);
            SelectOption(l,y+2*row,"Режим экрана",ref pickMode,modes);
            bool custom=Range(l,y+3*row,"Масштаб отрисовки",ref s.scale,.5f,1.3f,.05f);
            custom|=SelectOption(l,y+4*row,"Текстуры",ref s.textures,textures);
            custom|=SelectOption(l,y+5*row,"Тени",ref s.shadows,shadows);
            custom|=SelectOption(l,y+6*row,"Освещение",ref s.lighting,levels);
            custom|=SelectOption(r,y,"Сглаживание",ref s.antialias,smoothing);
            custom|=SelectOption(r,y+row,"Частицы",ref s.particles,particles);
            general|=Toggle(r,y+row*2,"Вертикальная синхронизация",ref s.vsync);
            int f=Array.IndexOf(caps,s.fpsLimit);
            if(Spinner(r,y+row*3,"Ограничение FPS",s.fpsLimit.ToString(),ref f,caps.Length))
            {
                s.fpsLimit=caps[f];general=true;
            }
            Toggle(r,y+row*4,"Показывать FPS",ref s.fps);
            if(ink.Button("Материалы и эффекты   ›   Шейдеры",r,y+row*6,505,42,false,true,18))tab=ShaderTab;
            ink.Text(PendingDisplay?"Подтвердите новый режим экрана в течение 15 с":
                s.vsync?"При синхронизации частоту задаёт монитор":"Режим экрана можно изменить отдельно",
                l,y+row*7,1060,32,17,PendingDisplay?aqua:faint,C,true,null,false,true,0,true);
            if(custom)s.quality=4;
            if(custom || general)Stage.Configure();
        }
        void ShaderPanel(float l,float y)
        {
            var s=Config;
            const float stride=360,row=49;
            float mid=l+stride,r=mid+stride;
            void Heading(float x,string label)
            {
                ink.Text(label,x,y,340,31,18,honey,L,true,null,false,true,0,true);
                ink.Rect(x,y+32,340,1,A(brass,.54f));
            }
            Heading(l,"Материалы и тени");
            Heading(mid,"Свет и атмосфера");
            Heading(r,"Камера");
            y+=40;
            bool Switch(float x,int i,string label,ref bool value)
            {
                float at=y+i*row;
                ink.Text(label,x,at,234,41,18,cream,L,true,null,false,true,0,true);
                if(!ink.Button(value?"Вкл.":"Выкл.",x+240,at+1,100,38,value,true,17))return false;
                value=!value;return true;
            }
            bool Strength(int i,string label,ref int value)
            {
                float at=y+i*row;
                ink.Text(label,r,at,148,41,18,cream,L,true,null,false,true,0,true);
                ink.Frame(r+150,at+1,190,39,A(brass,.54f),night,6,1);
                ink.Text(strengths[value],r+189,at+1,112,39,17,honey,C,true,null,false,true,0,true);
                int delta=ink.Button("‹",r+150,at+1,38,38,false,true,24)?-1:
                    ink.Button("›",r+302,at+1,38,38,false,true,24) || ink.Click(r+189,at+1,112,39)?1:0;
                if(delta==0)return false;
                value=(value+strengths.Length+delta)%strengths.Length;
                return true;
            }
            bool change=Switch(l,0,"Матовые материалы",ref s.matteMaterials);
            change|=Switch(l,1,"Шероховатость",ref s.roughness);
            change|=Switch(l,2,"Рельеф текстур",ref s.relief);
            change|=Switch(l,3,"Детали текстур",ref s.detailMaps);
            change|=Switch(l,4,"Ступенчатые тени",ref s.steppedLight);
            change|=Switch(l,5,"Затенение SSAO",ref s.ssao);
            change|=Switch(l,6,"Контактные тени",ref s.contactShadows);
            change|=Switch(mid,0,"Цветокоррекция",ref s.colorGrade);
            change|=Switch(mid,1,"Объёмный свет",ref s.shafts);
            change|=Switch(mid,2,"Маски света",ref s.lightCookies);
            change|=Switch(mid,3,"Туман у пола фабрики",ref s.heightFog);
            change|=Switch(mid,4,"Свечение  ·  Bloom",ref s.bloom);
            change|=Switch(mid,5,"Затемнение по краям",ref s.vignette);
            change|=Switch(mid,6,"Хроматическая аберрация",ref s.aberration);
            change|=Strength(0,"Пикселизация",ref s.pixelation);
            change|=Strength(1,"Зернистость",ref s.grain);
            change|=Switch(r,2,"Дизеринг PS1",ref s.dither);
            change|=Switch(r,3,"Постеризация",ref s.posterize);
            change|=Switch(r,4,"Искажение объектива",ref s.lens);
            change|=Switch(r,5,"Помехи видеокамеры",ref s.interference);
            change|=Switch(r,6,"Размытие в движении",ref s.motionBlur);
            if(change)Stage.ApplyFinish();
            ink.Text("Удерживайте пробел, чтобы скрыть меню. Размытие видно при движении камеры.",
                l,y+349,1060,30,16,faint,C,true,null,false,true,0,true);
        }
        void ControlsPanel(float left,float right,float y)
        {
            Range(left,y-5,"Чувствительность",ref Config.sensitivity,.02f,1,.01f,"");
            Range(right,y-5,"Поле зрения  ·  FOV",ref Config.fov,55,105,1,"°");
            if(ink.Button("Инверсия Y     "+(Config.invert?"Вкл.":"Выкл."),left,y+42,258,33,Config.invert,true,16))
                Config.invert=!Config.invert;
            if(ink.Button("Спринт     "+(Config.toggleRun?"Переключать":"Удерживать"),left+272,y+42,233,33,Config.toggleRun,true,16))
                Config.toggleRun=!Config.toggleRun;
            Toggle(right,y+38,"Приседание",ref Config.toggleCrouch,"Переключать","Удерживать");
            for(int i=0;i<Settings.Actions.Length;i++)
            {
                float x=i<10?left:right,at=y+86+31*(i%10);
                ink.Text(Settings.Actions[i],x+4,at,290,27,17,cream,L);
                if(ink.Button(Key(i),x+305,at,200,25,false,true,16))bindKey=i;
            }
            ink.Text("Нажмите на кнопку, чтобы заменить её",right,y+365,505,30,16,faint,C);
        }
        void SoundPanel(float left,float right,float y)
        {
            const float row=51;
            Range(left,y,"Общая громкость",ref Config.master);
            Range(left,y+row,"Музыка",ref Config.music);
            Range(left,y+2*row,"Окружение",ref Config.ambience);
            Range(left,y+3*row,"Эффекты",ref Config.sfx);
            Range(left,y+4*row,"Интерфейс",ref Config.ui);
            Range(right,y,"Голосовой чат",ref Config.chat);
            Range(right,y+row,"Союзники",ref Config.friends);
            Range(right,y+2*row,"Рация",ref Config.radio);
            if(Toggle(right,y+3*row,"Микрофон",ref Config.micEnabled))EndMicrophoneCheck();
            if(Config.micEnabled)MicrophoneUi(right,y+4*row);
            else ink.Text("Микрофон отключён",right,y+4*row,505,46,19,faint);
            ink.Text("Голос рядом     "+Key(18)+"      •      Рация     "+Key(17),left,y+295,505,39,19,honey);
            ink.Text("Для передачи удерживайте кнопку",left,y+333,505,36,17,faint);
        }
        partial void MicrophoneUi(float x,float y);
        partial void EndMicrophoneCheck();
        void GamePanel(float left,float right,float y)
        {
            Range(left,y,"Масштаб интерфейса",ref Config.hud,.75f,1.4f,.05f);
            Range(left,y+56,"Тряска камеры",ref Config.shake);
            Toggle(left,y+112,"Подсказки",ref Config.tips);
            Toggle(left,y+168,"Субтитры объявлений",ref Config.subtitles);
            if(Toggle(left,y+224,"Уменьшить мигание",ref Config.reduceFlash))Stage.ApplyFinish();
            float x=right+251,mid=y+174;
            ink.Text("Размер ячеек",right,y+19,505,36,22,honey,C,true,ink.Title);
            ink.Frame(right,y+74,505,207,brass,night,11);
            float scale=Config.hud;
            for(int i=0;i<3;i++)
            {
                float cx=x+(i-1)*86*scale;
                ink.Frame(cx-37*scale,mid-37*scale,74*scale,74*scale,i==0?gold:brass,brown,9*scale,2);
                if(i==0)ink.Icon(0,cx,mid,62*scale);
                ink.Text(Key(9+i),cx-38*scale,mid+37*scale,76*scale,28*scale,
                    Mathf.RoundToInt(17*scale),cream,C,true,null,false,true,0,true);
            }
            ink.Text("Меню сохраняет исходный масштаб",right,y+302,505,37,17,faint);
        }
    }
}
