using System;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        static readonly string[] mainChoices={"Продолжить","Новая игра","Загрузить игру","Присоединиться","Настройки","Об игре","Выход"};
        static readonly Color lacquer=ConvertSpace.Hex("281827"),carved=ConvertSpace.Hex("623735"),deep=ConvertSpace.Hex("130d19");
        void Folio(float x,float y,float w,float h,string title)
        {
            ink.Frame(x-6,y-3,w+12,h+14,A(deep,.9f),A(deep,.89f),24,4);
            ink.Frame(x,y,w,h,brass,lacquer,21,4);
            ink.Frame(x+7,y+7,w-14,h-14,A(gold,.57f),A(night,.3f),17,1.5f);
            ink.Frame(x+15,y+15,w-30,47,A(brass,.18f),A(carved,.53f),11,1);
            ink.Text(title,x+45,y+11,w-90,53,30,honey,C,true,ink.Title,false,true,0,true);
            ink.Separator(x+29,y+64,w-58,brass);
            for(int i=0;i<4;i++)
            {
                float px=x+(i%2==0?21:w-21),py=y+(i<2?21:h-21);
                ink.Rect(px-6,py-6,12,12,brass,45);
                ink.Rect(px-3,py-3,6,6,gold,45);
            }
        }
        void DrawStartup()
        {
            float x=ink.X,y=ink.Y;
            ink.Rect(0,0,ink.W,ink.H,Color.black);
            if(startup.Current==StartupSequence.Screen.Logo)
            {
                float scale=Mathf.Min(900f/developerLogo.width,420f/developerLogo.height);
                float w=developerLogo.width*scale,h=developerLogo.height*scale;
                // Fade in display space so the bright letters don't jump out early.
                float brightness=startup.Opacity;
                float logoAlpha=QualitySettings.activeColorSpace==ColorSpace.Linear
                    ?Mathf.GammaToLinearSpace(brightness):brightness;
                ink.Alpha=logoAlpha;
                ink.Img(developerLogo,x-w/2,y-h/2,w,h);
                ink.Alpha=1;
                // Blend the cropped outer glow into black, clear of the red tip.
                float side=w*.07f,cap=h*.045f;
                ink.Rect(x-w/2,y-h/2-1,w,cap+1,Color.black,0,Color.clear);
                ink.Rect(x-w/2,y+h/2-cap,w,cap+1,Color.clear,0,Color.black);
                ink.Rect(x-w/2+side/2-h/2,y-side/2,h,side,Color.black,-90,Color.clear);
                ink.Rect(x+w/2-side/2-h/2,y-side/2,h,side,Color.black,90,Color.clear);
                ink.Alpha=logoAlpha;
            }
            else
            {
                ink.Alpha=startup.Opacity;
                ink.Text("Предупреждение",x-500,y-163,1000,68,46,honey,C,true,ink.Title);
                ink.Separator(x-243,y-76,486);
                ink.Text("Игра находится в разработке. Возможны ошибки.\nСодержание и механики могут измениться к моменту релиза.",
                    x-560,y-53,1120,90,28,cream,C,false);
                ink.Rect(x-3,y+59,6,6,brass,45);
                ink.Text("В игре присутствуют яркие вспышки света и резкие звуки.",
                    x-560,y+83,1120,60,28,cream);
            }
            if(startup.CanSkip)
            {
                ink.KeyChip("Пробел",x-57,ink.H-58,86);
                ink.Text("Пропустить",x-2,ink.H-77,128,38,19,cream,L,false);
            }
            ink.Alpha=1;
        }
        void FrontPage()
        {
            float x=ink.X-.267f*ink.W,y=ink.Y;
            if(!Ready)ink.Rect(0,0,ink.W,ink.H,deep);
            // A strip of shade over the left side keeps the moving shaft away from the words.
            ink.Rect(ink.W*.3f-ink.H*.5f,ink.Y-ink.W*.3f,ink.H,.6f*ink.W,A(deep,0),90,A(night,.89f));
            float top=y-245,bottom=y+304;
            for(int i=-1;i<=1;i+=2)
            {
                float a=x+144*i;
                ink.Rect(a-5,0,10,top+8,deep);
                ink.Rect(a-2.5f,0,5,top+8,brass);
                for(float h=top-12;h>=-17;h-=27)
                {
                    ink.Frame(a-7,h-10,14,20,brass,night,5,2);
                    ink.Rect(a-1,h-8,2,16,honey);
                }
            }
            ink.Frame(x-211,top,422,bottom-top,A(night,.86f),A(night,.87f),41,5);
            ink.Frame(x-208,top+2,416,bottom-top-8,brass,A(lacquer,.94f),38,4);
            ink.Frame(x-199,top+10,398,bottom-top-24,A(gold,.47f),A(deep,.52f),33,1.4f);
            for(int k=-1;k<=1;k+=2)
            {
                ink.Ring(x+144*k,top+15,9,3,brass);
                ink.Disc(x+144*k,top+15,4,gold);
                ink.Rect(x+179*k-5,bottom-41,10,10,brass,45);
                ink.Rect(x+179*k-2,bottom-38,4,4,gold,45);
                ink.Rect(x+118*k-53,y-199,106,2,brass);
                ink.Rect(x+173*k-4,y-202,8,8,gold,45);
            }
            ink.Ring(x,y-248,64,5,brass,1,0,honey);
            ink.Img(Art.insignia,x-60,y-308,120,120);
            ink.Text("ТЕСТ-ИГРА",x-192,y-187,384,61,51,brass,C,true,ink.Title);
            ink.Text("ТЕСТ-ИГРА",x-192,y-191,384,61,51,honey,C,true,ink.Title);
            ink.Separator(x-161,y-117,322,gold);
            int hot=-1,hit=-1;
            for(int i=0;i<mainChoices.Length;i++)
            {
                float cy=y-77+i*49;
                bool enabled=i!=0 || lastAvailable>=0;
                bool over=enabled && ink.Over(x-180,cy-23,360,46);
                bool first=i==(lastAvailable<0?1:0);
                if(over)hot=i;
                if(over || first)
                {
                    var color=over?ConvertSpace.Hex("80503a"):carved;
                    ink.Frame(x-179,cy-22,358,44,over?honey:brass,color,12,over?2.5f:2);
                    for(int j=-1;j<2;j+=2)
                    {
                        ink.Rect(x+154*j-4,cy-4,8,8,brass,45);
                        ink.Rect(x+154*j-2.5f,cy-2.5f,5,5,over?aqua:gold,45);
                    }
                }
                ink.Text(mainChoices[i],x-146,cy-22,292,44,24,over?milk:first?honey:enabled?cream:A(faint,.52f),C,true);
                if(enabled && ink.Click(x-180,cy-23,360,46))hit=i;
            }
            ink.Separator(x-162,y+257,324,brass);
            ink.Text(Application.version+"   •   Тестовая версия",x-160,y+263,320,24,15,faint);
            if(Ready && ink.Button("Тестовый профиль",ink.W-296,ink.H-78,260,46,false,true,20))
            {
                BeginTest();return;
            }
            if(glow!=hot && hot>=0)LocalSound(new Pulse{name="hover"});
            glow=hot;
            if(hot==0 && lastAvailable>=0)
            {
                var slot=slots[lastAvailable].value;
                ink.Text(slot.lobby.title+"    ·    Ур. "+slot.run.level,x-200,y+310,400,30,18,honey,C,true,null,false,true,0,true);
            }
            switch(hit)
            {
                case 0:BeginRun(lastAvailable,false);break;
                case 1:Open(Page.Create);break;
                case 2:Open(Page.Load);break;
                case 3:Open(Page.Join);break;
                case 4:Open(Page.Options);break;
                case 5:Open(Page.Guide);break;
                case 6:Ask(Question.Quit);break;
            }
        }
        void PauseMenu()
        {
            float x=ink.X,y=ink.Y;
            Folio(x-265,y-275,530,550,Stopped?"Пауза":"Игра продолжается");
            ink.Text(World.Lobby.title,x-238,y-199,476,38,25,cream,C,true,ink.Title,false,true,0,true);
            ink.Text("Уровень "+Sim.Run.level+"    •    В команде "+World.Online()+" / "+World.Lobby.limit,
                x-226,y-162,452,30,18,faint);
            string info=IsClient?"В гостях у хоста":World.Lobby.limit>1?"Порт "+World.Lobby.port:"Одиночная игра";
            SessionInfo(ref info);
            ink.Text(info,x-230,y-132,460,29,17,aqua,C,true,null,false,true,0,true);
            if(ink.Button("Продолжить",x-181,y-86,362,43,true)){Back();return;}
            if(ink.Button("Настройки",x-181,y-33,362,43)){Open(Page.Options);return;}
            if(ink.Button(DeveloperProfile?"Панель разработчика":"Об игре",x-181,y+20,362,43))
            {
                if(DeveloperProfile)ToggleDeveloper();else Open(Page.Guide);
                return;
            }
            if(ink.Button(IsClient?"Покинуть команду":"Вернуться на базу",x-181,y+73,362,43,false,
                IsClient || Sim.Away && Sim.Lift.stage==Passage.Ground))Ask(IsClient?Question.Menu:Question.Return);
            if(ink.Button("В главное меню",x-181,y+126,362,43))Ask(Question.Menu);
            if(ink.Button("Выйти на рабочий стол",x-181,y+179,362,43))Ask(Question.Quit);
            if(offer)
            {
                if(ink.Button("Включить низкое качество графики",x-209,y+230,418,34,true,true,16))
                {
                    Config.Preset(0);Stage.Configure();SavePreferences();offer=false;
                }
            }
            else ink.Text("Esc    Продолжить",x-200,y+232,400,26,15,faint);
        }
        partial void SessionInfo(ref string text);
        void EditLine(Field f,string caption,string value,float x,float y,float w)
        {
            bool active=focus==f;
            ink.Text(caption,x,y,w,24,17,active?honey:faint,L);
            ink.Frame(x,y+30,w,46,active?gold:brass,night,8,2);
            if(active && selectAll)ink.Frame(x+7,y+37,w-14,32,A(aqua,.22f),A(aqua,.12f),4,1);
            bool caret=active && !selectAll && (int)(Now*2)%2==0;
            ink.Text(value+(caret?"|":""),x+13,y+32,w-23,42,21,active?milk:cream,L,true,null,false,true,0,true);
            if(ink.Click(x,y+29,w,49))FocusField(f);
        }
        void SlotPage()
        {
            float x=ink.X,y=ink.Y;
            ink.Rect(0,0,ink.W,ink.H,A(night,.53f));
            bool create=page==Page.Create;
            Folio(x-511,y-291,1022,582,create?"Новая игра":"Загрузить игру");
            for(int i=0;i<3;i++)
            {
                var s=slots[i];
                float left=x-470+i*320,top=y-204;
                bool pick=targetSlot==i;
                var text=pick?honey:cream;
                bool over=ink.Over(left,top,300,174);
                ink.Frame(left,top,300,174,pick?gold:over?honey:brass,over?carved:pick?brown:plum,15,pick?3:2);
                ink.Text("С Л О Т   "+(i+1),left+16,top+10,268,22,15,pick?aqua:faint);
                ink.Separator(left+29,top+41,242,pick?gold:brass);
                if(s.Available)
                {
                    var d=s.value;
                    ink.Text(d.lobby.title,left+14,top+48,272,46,23,text,C,true,ink.Title,false,true,0,true);
                    ink.Text("Ур. "+d.run.level+"      •      "+d.run.coins+" дубл.",left+12,top+99,276,24,18,cream);
                    ink.Text(s.status==FileStatus.Recovered?"Из резервной копии":
                        new DateTime(d.savedUtc,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy   HH:mm"),
                        left+10,top+132,280,25,16,s.status==FileStatus.Recovered?aqua:faint);
                }
                else
                {
                    string label=!s.Present?"Свободно":s.status==FileStatus.Newer?"Версия новее":"Файл повреждён";
                    ink.Text(label,left+8,top+66,284,49,22,s.Present?red:faint,C,true,ink.Title);
                    if(!s.Present && create)ink.Text("Новый забег",left+8,top+128,284,24,16,text);
                }
                if(ink.Click(left,top,300,174))SelectSlot(i);
            }
            var choice=slots[targetSlot];
            if(create)EditLine(Field.Name,"Название забега",runName,x-468,y-7,451);
            else
            {
                ink.Text("Сохранение хоста",x-466,y-7,420,24,17,faint,L);
                ink.Text(choice.Available?choice.value.lobby.title:choice.Present?"Забег недоступен":"Выберите занятый слот",
                    x-466,y+16,430,54,23,cream,L,true,ink.Title,false,true,0,true);
            }
            EditLine(Field.Alias,"Имя игрока",alias,x+15,y-7,451);
            float bottom=y+102;
            ink.Text("Лимит команды",x-467,bottom,214,44,19,cream,L);
            if(ink.Button("−",x-265,bottom,47,41,false,limit>1,24))limit--;
            ink.Text(limit.ToString(),x-217,bottom,69,41,23,honey,C,true,ink.Title);
            if(ink.Button("+",x-148,bottom,47,41,false,limit<10,24))limit++;
            ink.Text(limit>1?"Включая вас":"Только вы",x-78,bottom,182,43,17,faint,L);
            if(limit>1)EditLine(Field.Port,"Порт хоста",door,x+236,y+74,230);
            else ink.Text("Без сетевого подключения",x+123,bottom,345,43,17,aqua,R);
            ink.Separator(x-467,y+176,934);
            if(ink.Button("Назад",x-466,y+203,194,49)){Back();return;}
            if(!create && ink.Button("Удалить",x-248,y+203,191,49,false,choice.Present))Ask(Question.Retire);
            if(ink.Button(create?(choice.Present?"Перезаписать":"Начать игру"):"Загрузить",x+173,y+203,294,49,true,ValidFields(),22))Launch(false);
        }
        void JoinPage()
        {
            float x=ink.X,y=ink.Y;
            ink.Rect(0,0,ink.W,ink.H,A(night,.45f));
            Folio(x-376,y-236,752,472,"Присоединиться");
            ink.Text("Подключиться можно, пока команда на базе",x-329,y-152,658,36,19,cream);
            EditLine(Field.Host,"Адрес хоста",address,x-320,y-92,465);
            EditLine(Field.Port,"Порт",door,x+169,y-92,151);
            EditLine(Field.Alias,"Имя игрока",alias,x-320,y+3,640);
            ink.Separator(x-325,y+117,650);
            if(ink.Button("Назад",x-320,y+148,190,49)){Back();return;}
            if(ink.Button("Подключиться",x+61,y+148,259,49,true,ValidFields(),21))Launch(false);
        }
        void About()
        {
            float x=ink.X,y=ink.Y;
            Folio(x-537,y-309,1074,618,"ТЕСТ-ИГРА    •    Первая вылазка");
            ink.Text("Заброшенная фабрика игрушек     /     1–10 игроков",x-472,y-230,944,44,23,cream,C,true,ink.Title);
            string[] headings={"Подготовка","Спуск","На фабрике","Эвакуация","Мастерская"};
            string[] advice={
                "Ваш посох огня уже в инвентаре. Запаситесь похлёбкой у повара. У торговца есть зелья.",
                "Войдите в лифт. Наведите прицел на кнопку и удерживайте "+Key(4)+" три секунды.",
                "Следуйте рисункам к плюшевой игрушке. Отнесите её на постамент в главном зале.",
                "Лифт снова работает. Спасайтесь или сразитесь с боссом. За дверями кабины вас оставят.",
                "Храните находки в подвале. Улучшайте посохи за печати. Проклятый посох можно вернуть бесплатно."};
            for(int i=0;i<headings.Length;i++)
            {
                float yy=y-166+i*65;
                ink.Rect(x-481,yy+19,10,10,i==3?aqua:gold,45);
                ink.Text(headings[i],x-455,yy-3,201,57,21,honey,L,true,ink.Title);
                ink.Text(advice[i],x-251,yy-2,730,56,20,cream,L,false,null,false,true,0,true);
            }
            ink.Separator(x-475,y+164,950);
            ink.Text(Key(12)+"   Атака      "+Key(13)+"   Ультимейт      "+Key(14)+"   Бросить      "+Key(15)+"   Карта      "+Key(8)+"   Сменить вид",
                x-476,y+166,952,28,18,aqua,C,true,null,false,true,0,true);
            ink.Text("Удерживайте "+Key(13)+" на предмете для захвата лучом. Колесо вниз — ближе, вверх — дальше.",
                x-476,y+193,952,28,17,cream,C,false,null,false,true,0,true);
            if(ink.Button("Назад",x-113,y+228,226,46))Back();
        }
    }
}
