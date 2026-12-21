using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Settings=Abyss.Core.PlayerSettings;

namespace Abyss
{
    public sealed partial class GameApp
    {
        GameFiles normalFiles;
        Profile normalOwner;
        Settings normalOptions;
        bool normalProfileLock,normalOptionsLock;
        public bool DeveloperProfile=>normalFiles!=null;
        void ApplyOptions(Settings options)
        {
            Config=options;
            Input.Dispose();Input=new Controls(Config,!IsQA);
            Stage.Configure();
            SetDisplay(Config.width,Config.height,Config.mode);
        }
        void BeginTest()
        {
            if(!IsMenu || DeveloperProfile || connecting || IsClient)return;
            try
            {
                var store=new GameFiles(Path.Combine(files.root,"Developer"),Rules);
                var run=store.Open(0);
                if(run.Present && !run.Available){Notify("Тестовый забег недоступен. Проверьте копию.",6);return;}
                var user=store.ReadProfile();
                if(user.status==FileStatus.Newer){Notify("Для этого профиля нужна более новая версия игры");return;}
                var owner=user.value??new Profile{alias="Разработчик"};
                owner.skins=31;
                if(!user.Available && run.Available)
                {
                    var host=run.value.run.records[0];
                    owner.id=host.profile;owner.skins|=1<<host.skin;
                }
                var prefs=store.ReadOptions();
                var options=prefs.value??JsonUtility.FromJson<Settings>(JsonUtility.ToJson(Config));
                options.Validate();
                if(options.keys.Any(k=>!Controls.CanBind(k) || k=="F1"))options.keys=(string[])Settings.Defaults.Clone();
                if(!user.Available || user.status==FileStatus.Recovered)store.Write(owner);
                if(IsQA){options.master=Config.master;options.vsync=false;options.micEnabled=false;}
                normalOwner=Profile;normalOptions=Config;
                normalProfileLock=profileReadOnly;normalOptionsLock=settingsReadOnly;
                normalFiles=files;
                files=store;Profile=owner;
                profileReadOnly=false;settingsReadOnly=prefs.status==FileStatus.Newer;
                ApplyOptions(options);
                if(!BeginRun(0,!run.Available,"Тестовый профиль",1))
                {
                    LeaveTest();ReloadList();return;
                }
                Notify("Тестовый профиль    ·    F1   Панель разработчика",4);
            }
            catch(Exception e)
            {
                if(!IsMenu)ToTitle();else LeaveTest();
                FileProblem("Не удалось открыть тестовый профиль",e);
            }
        }
        void LeaveTest()
        {
            if(!DeveloperProfile)return;
            files=normalFiles;normalFiles=null;
            Profile=normalOwner;normalOwner=null;
            profileReadOnly=normalProfileLock;settingsReadOnly=normalOptionsLock;
            ApplyOptions(normalOptions);normalOptions=null;
            clearMessage=0;offer=false;
        }
    }
}
