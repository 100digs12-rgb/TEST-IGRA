using System;
using System.Collections.Generic;

namespace Abyss.Core
{
    [Serializable] public sealed class PlayerSettings
    {
        public int width=1280,height=720,mode=0,quality=1,textures=0,shadows=1,lighting=1,antialias=1,particles=1,fpsLimit=60;
        public float scale=1, sensitivity=.16f, fov=76, hud=1, shake=.5f;
        public bool bloom=true, vsync, fps, invert, toggleRun, toggleCrouch, tips=true, subtitles=true, reduceFlash=true, micEnabled;
        public float master=.42f, music=.38f, ambience=.62f, sfx=.78f, ui=.65f, chat=.8f, friends=.78f, radio=.7f;
        public string microphone="";
        public string[] keys=(string[])Defaults.Clone();
        public static readonly string[] Defaults={
            "W","S","A","D","E","Space","LeftShift","LeftCtrl","V","Digit1","Digit2","Digit3",
            "Mouse0","Mouse1","G","Tab","M","R","T"
        };
        public static readonly string[] Actions={
            "Вперёд","Назад","Влево","Вправо","Взаимодействие","Прыжок","Спринт","Приседание","Смена вида",
            "Ячейка 1","Ячейка 2","Ячейка 3","Атака / применить","Ультимейт / союзнику","Бросить","Карта и добыча",
            "Эмоции","Рация","Голос рядом"
        };
        public void Preset(int tier)
        {
            quality=Math.Clamp(tier,0,3);
            textures=quality==0?1:0;shadows=lighting=particles=quality;
            antialias=quality<2?quality:2;
            scale=quality==0?.85f:1;
            bloom=quality>0;
        }
        public void Validate()
        {
            if(keys==null || keys.Length!=Defaults.Length || Array.Exists(keys,string.IsNullOrEmpty)
                || new HashSet<string>(keys).Count!=keys.Length) keys=(string[])Defaults.Clone();
            quality=Math.Clamp(quality,0,4);mode=Math.Clamp(mode,0,2);
            width=Math.Clamp(width,800,7680);height=Math.Clamp(height,540,4320);
            scale=Math.Clamp(scale,.5f,1.3f);hud=Math.Clamp(hud,.75f,1.4f);
            sensitivity=Math.Clamp(sensitivity,.02f,1);fov=Math.Clamp(fov,55,105);
            fpsLimit=Math.Clamp(fpsLimit,30,165);
            master=Math.Clamp(master,0,1);music=Math.Clamp(music,0,1);ambience=Math.Clamp(ambience,0,1);
            sfx=Math.Clamp(sfx,0,1);ui=Math.Clamp(ui,0,1);chat=Math.Clamp(chat,0,1);
            friends=Math.Clamp(friends,0,1);radio=Math.Clamp(radio,0,1);shake=Math.Clamp(shake,0,1);
            microphone??="";
            shadows=Math.Clamp(shadows,0,3);lighting=Math.Clamp(lighting,0,3);
            textures=Math.Clamp(textures,0,2);particles=Math.Clamp(particles,0,3);
            antialias=Math.Clamp(antialias,0,2);
        }
        public void Bind(int action,string code)
        {
            int existing=Array.IndexOf(keys,code);
            if(existing>=0) keys[existing]=keys[action];
            keys[action]=code;
        }
    }
}
