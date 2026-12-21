using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Abyss.Core;
using Settings=Abyss.Core.PlayerSettings;
using static Abyss.Ink;

namespace Abyss
{
    public sealed partial class GameApp
    {
        enum Page { Start, Create, Load, Join, Options, Guide, Pause, Developer }
        enum Question { None, Replace, Retire, Return, Menu, Quit, Swap, Reset, Display }
        enum Field { None, Name, Alias, Host, Port }
        Page page;
        Question question;
        Field focus;
        int targetSlot,limit;
        string runName,alias,address="127.0.0.1",door="7777";
        bool selectAll,connecting;
        Keyboard typing;
        readonly StringBuilder typed=new StringBuilder();
        double eraseAt;
        int glow=-1;
        string Edit
        {
            get=>focus switch{Field.Name=>runName,Field.Alias=>alias,Field.Host=>address,Field.Port=>door,_=>""};
            set
            {
                switch(focus)
                {
                    case Field.Name:runName=value;break;
                    case Field.Alias:alias=value;break;
                    case Field.Host:address=value;break;
                    case Field.Port:door=value;break;
                }
            }
        }
        void Open(Page where)
        {
            page=where;question=Question.None;focus=Field.None;glow=-1;
            bindKey=-1;dragSlider=-1;typed.Clear();selectAll=false;
            alias=Profile.alias;
            if(where==Page.Options)StartOptions();
            if(where==Page.Create || where==Page.Load)
            {
                ReloadList();
                int free=Array.FindIndex(slots,s=>!s.Present);
                SelectSlot(where==Page.Create?Math.Max(0,free):Math.Max(0,lastAvailable));
            }
            if(where==Page.Join)FocusField(Field.Host);
        }
        void SelectSlot(int slot)
        {
            targetSlot=slot;
            var save=slots[slot].value;
            bool old=page==Page.Load && save!=null;
            runName=old?save.lobby.title:"Вылазка "+(slot+1);
            limit=old?save.lobby.limit:1;
            door=(old?save.lobby.port:7777).ToString();
            if(page==Page.Create)FocusField(Field.Name);
            else focus=Field.None;
        }
        partial void ShowTitle()=>Open(Page.Start);
        partial void PauseStart()=>Open(Page.Pause);
        void Ask(Question q)
        {
            focus=Field.None;question=q;typed.Clear();dragSlider=-1;
        }
        void Back()
        {
            if(connecting){CancelConnect();connecting=false;return;}
            if(bindKey>=0 && question==Question.None){bindKey=-1;return;}
            if(question!=Question.None){Answer(false);return;}
            if(page==Page.Start){Ask(Question.Quit);return;}
            if(page==Page.Pause || page==Page.Developer){SetPause(false);return;}
            if(page==Page.Options)LeaveOptions();
            Open(Paused?Page.Pause:Page.Start);
        }
        void Answer(bool yes)
        {
            Question q=question;question=Question.None;
            if(q==Question.Display){ConfirmDisplay(yes);return;}
            if(q==Question.Swap)
            {
                if(yes)SetBinding(requestedKey);
                bindKey=-1;return;
            }
            if(!yes)return;
            switch(q)
            {
                case Question.Return:RestoreBase();break;
                case Question.Menu:ToTitle();break;
                case Question.Quit:ExitGame();break;
                case Question.Replace:Launch(true);break;
                case Question.Retire:RetireRun(targetSlot);SelectSlot(Math.Max(0,lastAvailable));break;
                case Question.Reset:RestoreDefaults();break;
            }
        }
        void FocusField(Field field)
        {
            focus=field;selectAll=true;typed.Clear();
        }
        void EnterCharacter(char c)
        {
            if(focus!=Field.None && question==Question.None && !char.IsControl(c) && !char.IsSurrogate(c)
                && typed.Length<80)typed.Append(c);
        }
        void InsertText(string value)
        {
            if(string.IsNullOrEmpty(value))return;
            int max=focus==Field.Name?32:focus==Field.Alias?24:focus==Field.Port?5:64;
            string result=selectAll?"":Edit;
            foreach(char c in value)
            {
                if(result.Length>=max)break;
                if(char.IsControl(c) || char.IsSurrogate(c) || c=='\u007f' ||
                    System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format)continue;
                if(focus==Field.Port && (c<'0' || c>'9'))continue;
                if(focus==Field.Host && !char.IsLetterOrDigit(c) && c!='.' && c!='-')continue;
                selectAll=false;
                result+=c;
            }
            if(!selectAll)Edit=result;
        }
        void ReadTyping(Keyboard k)
        {
            if(k.tabKey.wasPressedThisFrame)
            {
                var fields=page==Page.Join?new[]{Field.Host,Field.Port,Field.Alias}:
                    new[]{Field.Name,Field.Alias,Field.Port}.Where(f=>!(f==Field.Name && page==Page.Load) &&
                        !(f==Field.Port && limit==1)).ToArray();
                int i=Array.IndexOf(fields,focus);
                FocusField(fields[(i+fields.Length+(k.shiftKey.isPressed?-1:1))%fields.Length]);
            }
            if(focus==Field.None)return;
            if(k.ctrlKey.isPressed)
            {
                if(k.aKey.wasPressedThisFrame)selectAll=true;
                if(k.vKey.wasPressedThisFrame)InsertText(GUIUtility.systemCopyBuffer);
            }
            else if(k.backspaceKey.wasPressedThisFrame || k.deleteKey.wasPressedThisFrame ||
                k.backspaceKey.isPressed && Now>eraseAt)
            {
                Edit=selectAll || Edit.Length==0?"":Edit.Substring(0,Edit.Length-1);
                eraseAt=Now+(k.backspaceKey.wasPressedThisFrame?.39:.048);selectAll=false;
            }
            else if(typed.Length>0)InsertText(typed.ToString());
            typed.Clear();
        }
        partial void MenuKeys(bool cancel,ref bool used)
        {
            if(!IsMenu && !Paused)return;
            used=true;
            if(typing!=Keyboard.current)
            {
                if(typing!=null)typing.onTextInput-=EnterCharacter;
                typing=Keyboard.current;
                if(typing!=null)typing.onTextInput+=EnterCharacter;
            }
            if(!Focused){typed.Clear();return;}
            if(cancel){Back();return;}
            if(connecting || question!=Question.None)return;
            if(bindKey>=0)
            {
                string key=Input.ReadBinding();
                if(DeveloperProfile && key=="F1"){Notify("F1 открывает панель разработчика");return;}
                if(Controls.CanBind(key)){RequestBinding(key);consumePointer=true;}
                return;
            }
            var k=Keyboard.current;if(k==null)return;
            if(page!=Page.Create && page!=Page.Load && page!=Page.Join)return;
            ReadTyping(k);
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)Launch(false);
        }
        void DisposePages()
        {
            if(typing!=null)typing.onTextInput-=EnterCharacter;
            if(page==Page.Options)LeaveOptions();
        }
        int Port()=>int.TryParse(door,out int p) && p>0 && p<65536?p:0;
        bool ValidFields()
        {
            if(!SaveIntegrity.Name(alias,24))return false;
            if((limit>1 || page==Page.Join) && Port()==0)return false;
            if(page==Page.Create)return SaveIntegrity.Name(runName,32);
            if(page==Page.Load)return slots[targetSlot].Available;
            return !string.IsNullOrWhiteSpace(address);
        }
        void Launch(bool replace)
        {
            if(!ValidFields()){Notify("Проверьте имя, адрес и номер порта");return;}
            if(!replace && page==Page.Create && slots[targetSlot].Present){Ask(Question.Replace);return;}
            if(alias.Trim()!=Profile.alias){Profile.alias=alias.Trim();SaveProfile();}
            focus=Field.None;
            if(page==Page.Join){DialNetwork(address,Port());return;}
            BeginRun(targetSlot,page==Page.Create,runName,limit,limit==1?7777:Port(),replace);
        }
        partial void DialNetwork(string host,int port);
        partial void CancelConnect();
        bool consumePointer;
        partial void UserInterface()
        {
            if(consumePointer){ink.pressed=ink.down=false;consumePointer=false;}
            if(question==Question.Display && Now>=keepDisplayUntil)Answer(false);
            if(!ink.down || !ink.available)previewHeld=false;
            if(page==Page.Options && tab==ShaderTab && question==Question.None && ink.available &&
                (previewHeld || (!IsQA && Keyboard.current?.spaceKey.isPressed==true)))return;
            if(Paused)ink.Rect(0,0,ink.W,ink.H,A(night,.68f));
            bool input=ink.available;
            bool block=question!=Question.None || connecting || bindKey>=0;
            if(block)ink.available=false;
            if(!block && ink.pressed)focus=Field.None;
            switch(page)
            {
                case Page.Start:FrontPage();break;
                case Page.Pause:PauseMenu();break;
                case Page.Developer:DeveloperMenu();break;
                case Page.Guide:About();break;
                case Page.Join:JoinPage();break;
                case Page.Create:case Page.Load:SlotPage();break;
                case Page.Options:SettingsPage();break;
            }
            ink.available=input;
            if(question!=Question.None)Dialog();
            else if(connecting)Curtain("Подключаемся","Ищем команду по адресу "+address+":"+door,"Отмена");
            else if(bindKey>=0)Curtain("Выберите кнопку",Settings.Actions[bindKey]+"   •   Нажмите клавишу или кнопку мыши","Esc   Отмена");
        }
        void Curtain(string title,string body,string label)
        {
            ink.Rect(0,0,ink.W,ink.H,A(night,.8f));
            float x=ink.X,y=ink.Y;
            Folio(x-326,y-115,652,230,title);
            ink.Text(body,x-304,y-32,608,50,21,cream,C,true,null,false,true,0,true);
            if(ink.Button(label,x-106,y+47,212,44))Back();
        }
        void Dialog()
        {
            string title="",body="",okay="Да",no="Отмена";
            string exit=IsMenu?"До следующей вылазки!":IsClient?"Вы покинете команду. Хост сможет продолжить игру.":
                Sim.Away?"Добыча этой вылазки пропадёт. Вы вернётесь к сохранению перед спуском без штрафа.":
                !Sim.AtRest?"Сейчас идёт операция. Сохранится последняя завершённая операция на базе.":
                saveAlert?"Не удалось записать прогресс. Может потеряться часть изменений.":"Текущий забег сохранится на базе.";
            if(!IsMenu && !IsClient && World.Online()>1)exit+=" Команда отключится.";
            switch(question)
            {
                case Question.Menu:title="В главное меню?";body=exit;okay="Выйти";break;
                case Question.Quit:title="Закрыть игру?";body=exit;okay="Выйти";break;
                case Question.Return:title="Прервать вылазку?";body=exit;okay="На базу";break;
                case Question.Retire:
                    title="Удалить забег из слота "+(targetSlot+1)+"?";
                    body="Файлы забега переместятся в архив. Другие слоты и открытые облики останутся на месте.";
                    okay="Удалить";break;
                case Question.Replace:
                    title="Перезаписать слот "+(targetSlot+1)+"?";
                    body="Новый забег «"+runName+"» займёт этот слот. Прошлое сохранение переместится в архив.";
                    okay="Перезаписать";break;
                case Question.Swap:
                    title="Обменять кнопки?";
                    body=Controls.Label(requestedKey)+" уже назначена на действие «"+Settings.Actions[otherKey]+"». Оно перейдёт на "+Key(bindKey)+".";
                    okay="Обменять";break;
                case Question.Reset:
                    title="Сбросить настройки?";
                    body="Вернутся исходные настройки игры и управления. Параметры окна и сохранения останутся прежними.";
                    okay="Сбросить";break;
                case Question.Display:
                    title="Оставить изображение?";
                    body="Возврат к прежним параметрам через "+Math.Max(1,Math.Ceiling(keepDisplayUntil-Now))+" с";
                    okay="Оставить";no="Вернуть";break;
            }
            ink.Rect(0,0,ink.W,ink.H,A(night,.81f));
            float x=ink.X,y=ink.Y;
            Folio(x-317,y-132,634,264,title);
            ink.Text(body,x-282,y-49,564,85,21,cream,C,false,null,false,true,0,true);
            if(ink.Button(no,x-218,y+59,205,45))Answer(false);
            else if(ink.Button(okay,x+13,y+59,205,45,true))Answer(true);
        }
    }
}
