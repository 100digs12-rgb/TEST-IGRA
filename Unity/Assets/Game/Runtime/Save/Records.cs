using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Settings=Abyss.Core.PlayerSettings;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        GameFiles files;
        FileStream slotLease;
        Stored<SaveGameData>[] slots;
        int activeSlot=-1,lastAvailable=-1;
        string announcement;
        double clearMessage,savedOn=-12;
        bool saveAlert,settingsReadOnly,profileReadOnly;

        partial void ReadUser()
        {
            string root=Path.Combine(Application.persistentDataPath,"Progress");
#if UNITY_EDITOR
            // Editor preview and automated tests can never overwrite the standalone player's slots.
            root=InSceneTest?Path.Combine(Application.dataPath,"../Temp/Cases",Guid.NewGuid().ToString("N")):
                Path.Combine(Application.persistentDataPath,"EditorProgress");
#endif
#if ABYSS_QA
            if(IsQA)root=Path.Combine(output,"Profile");
            if(IsQA && suite=="reload")
                root=Path.Combine(Path.GetDirectoryName(output),Path.GetFileName(output).Replace("-reload-","-disk-"),"Profile");
#endif
            files=new GameFiles(root,Rules);
            ReloadList();
            var owner=files.ReadProfile();
            profileReadOnly=owner.status==FileStatus.Newer;
            if(owner.Available)Profile=owner.value;
            else if(lastAvailable>=0)
            {
                var old=slots[lastAvailable].value.run.records[0];
                Profile.id=old.profile;Profile.alias=old.name;
                Profile.skins|=1<<old.skin;
            }
            if(!owner.Available || owner.status==FileStatus.Recovered)SaveProfile();
            var prefs=files.ReadOptions();
            settingsReadOnly=prefs.status==FileStatus.Newer;
            if(prefs.Available && (!IsQA || CheckSettings()))
            {
                Config=prefs.value;
                Config.Validate();
                if(Config.keys.Any(k=>!Controls.CanBind(k)))Config.keys=(string[])Settings.Defaults.Clone();
            }
            if(IsQA){Config.master=0;Config.micEnabled=false;Config.vsync=false;}
            if(owner.status==FileStatus.Recovered || prefs.status==FileStatus.Recovered)
                Notify("Профиль или настройки восстановлены из копии");
            else if(owner.status==FileStatus.Damaged || prefs.status==FileStatus.Damaged)
                Notify("Часть настроек профиля не удалось прочитать. Применены исходные значения.",8);
            else if(profileReadOnly || settingsReadOnly)Notify("Часть файлов создана более новой версией. Запись отключена.",8);
            if(!IsQA && !Application.isBatchMode && !Application.isEditor)
                SetDisplay(Config.width,Config.height,Config.mode);
        }
        bool CheckSettings()
        {
#if ABYSS_QA
            return suite=="reload" || suite=="resume" || suite=="disk";
#else
            return false;
#endif
        }
        void ReloadList()
        {
            slots=files.All();lastAvailable=GameFiles.Latest(slots);
        }
        void Notify(string message,float seconds=4.5f)
        {
            announcement=message;clearMessage=Now+seconds;
        }
        void FileProblem(string issue,Exception ex)
        {
            Debug.LogWarning("ABYSS "+issue+" | "+ex.GetType().Name+" "+ex.Message);
            Notify(issue,6);
        }
        bool SaveProfile()
        {
            if(profileReadOnly)return false;
            try {files.Write(Profile);return true;}
            catch(Exception e){FileProblem("Не удалось записать профиль",e);return false;}
        }
        bool SavePreferences()
        {
            if(settingsReadOnly)return false;
            try {Config.Validate();files.Write(Config);return true;}
            catch(Exception e){FileProblem("Не удалось сохранить настройки",e);return false;}
        }
        bool SaveAtBase(SaveGameData game)
        {
            if(activeSlot<0 || slotLease==null || IsClient)return false;
            try
            {
                files.Write(activeSlot,game);
                savedOn=Now;saveAlert=false;
                return true;
            }
            catch(Exception e)
            {
                if(!saveAlert)FileProblem("Прогресс не записан. Игра повторит попытку.",e);
                saveAlert=true;
                return false;
            }
        }
        void CollectSkin(PlayerState p)
        {
            if(p.Id!=LocalId)return;
            int bits=Profile.skins|(p.skins&31);
            if(bits==Profile.skins)return;
            Profile.skins=bits;
            SaveProfile();
        }
        bool BeginRun(int index,bool create,string name=null,int limit=0,int port=0,bool replace=false)
        {
            if(Sim!=null || index<0 || index>=GameFiles.Slots)return false;
            FileStream lease=null;
            bool recovered=false;
            try
            {
                lease=files.OwnSlot(index);
                var stored=files.Open(index);
                var sim=new Simulation(Rules,DeveloperProfile);
                if(DeveloperProfile)limit=1;
                if(create)
                {
                    if(stored.Present && !replace){Notify("Слот уже занят");return false;}
                    if(!SaveIntegrity.Name(name,32)){Notify("Укажите название забега");return false;}
                    int seed=Rules.test.startingSeed!=0?Rules.test.startingSeed:Guid.NewGuid().GetHashCode();
                    sim.New(name.Trim(),limit,seed,Profile,port==0?7777:port);
                    files.Write(index,sim.state.game,stored.Present);
                }
                else
                {
                    if(!stored.Available){Notify("Этот слот нельзя загрузить");return false;}
                    recovered=stored.status==FileStatus.Recovered;
                    var save=stored.value;
                    if(limit>0)save.lobby.limit=Math.Clamp(limit,1,10);
                    if(port>0)save.lobby.port=Math.Clamp(port,1,65535);
                    // The first record always belongs to the owner, even after moving a run to a fresh PC.
                    var host=save.run.records[0];
                    if(host.profile!=Profile.id && !save.run.records.Any(r=>r.profile==Profile.id))
                        host.profile=Profile.id;
                    sim.Load(save,Profile);
                }
                activeSlot=index;slotLease=lease;lease=null;
                saveAlert=false;
                Enter(sim,sim.Players[0].Id);
                if(!create)sim.Save();else savedOn=Now;
                if(recovered)Notify("Забег восстановлен из резервной копии");
                if(World.Lobby.limit>1)HostNetwork(World.Lobby);
                return true;
            }
            catch(Exception ex)
            {
                if(Sim!=null)ToTitle();
                else {slotLease?.Dispose();slotLease=null;activeSlot=-1;}
                FileProblem("Не удалось открыть забег. Проверьте, свободен ли слот.",ex);
                return false;
            }
            finally {lease?.Dispose();}
        }
        void RetireRun(int index)
        {
            try{files.Retire(index);ReloadList();Notify("Слот освобождён");}
            catch(Exception e){FileProblem("Не удалось освободить слот",e);}
        }
        void RestoreBase()
        {
            if(activeSlot<0 || IsClient || !Sim.Away || Sim.Lift.stage!=Passage.Ground)return;
            if(!files.Open(activeSlot).Available){Notify("Контрольная точка недоступна");return;}
            int i=activeSlot;
            bool developer=DeveloperProfile;
            ToTitle();
            if(developer)BeginTest();else BeginRun(i,false);
        }

        partial void WatchGame()
        {
            if(!IsClient && activeSlot>=0)Sim.Commit=SaveAtBase;
            Sim.CollectionChanged+=CollectSkin;
            wheel=false;former=Panel.None;
            OnEnter();
        }
        partial void OnEnter();
        partial void HostNetwork(LobbyState settings);
        partial void LeaveNetwork();
        partial void ResetAudio();
        partial void EndSession()
        {
            if(Sim!=null)
            {
                if(!IsClient && activeSlot>=0 && Sim.AtRest && World.raid==null && World.lift.stage==Passage.Ground)
                    Sim.Save();
                Sim.Commit=null;Sim.CollectionChanged-=CollectSkin;
            }
            LeaveNetwork();QuitVoice();ResetAudio();
            slotLease?.Dispose();slotLease=null;
            activeSlot=-1;savedOn=-12;wheel=false;
            if(DeveloperProfile && !quitting)LeaveTest();
            if(!quitting)ReloadList();
        }
        partial void OnAlerts()
        {
            if(Now<clearMessage && !string.IsNullOrEmpty(announcement))
            {
                float width=Mathf.Min(ink.W-42,Mathf.Max(255,announcement.Length*11+44));
                float line=ink.H-(IsMenu || Paused?58:183);
                ink.Frame(ink.X-width*.5f,line,width,40,brass,A(night,.96f),8,2);
                ink.Text(announcement,ink.X-width*.5f+10,line,width-20,40,18,cream,C,true,null,false,true,0,true);
            }
            if(!IsMenu && !Paused && !Sim.Away && activeSlot>=0 && !World.lift.Locked &&
                Me?.panel==Panel.None && (saveAlert || Now-savedOn<1.6))
            {
                float opacity=saveAlert?1:Mathf.Clamp01((float)(1.6-(Now-savedOn))*2);
                ink.Text(saveAlert?"Ошибка записи":"Сохранено",24,ink.H-57,209,29,17,A(saveAlert?red:aqua,opacity),L);
            }
            OtherAlerts();
        }
        partial void OtherAlerts();
    }
}
