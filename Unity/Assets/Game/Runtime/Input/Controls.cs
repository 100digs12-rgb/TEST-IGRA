using System;
using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using Settings=Abyss.Core.PlayerSettings;

namespace Abyss
{
    public sealed class Controls : IDisposable
    {
        public const int UseKey=4,LookKey=8;
        readonly Settings settings;
        readonly ButtonControl[] parts=new ButtonControl[Settings.Defaults.Length];
        public readonly CameraSwitch view=new CameraSwitch();
        public float yaw,pitch;
        bool run,duck,ignore,lockPointer,ignoreMotion,viewEvent;
        readonly bool listen;
        Keyboard keyboard;
        Mouse mouse;
        public Controls(Settings cfg,bool listen=true)
        {
            settings=cfg;this.listen=listen;Rebind();
            if(listen)InputSystem.onEvent+=ViewEdge;
        }
        public void Dispose()
        {
            if(listen)InputSystem.onEvent-=ViewEdge;
        }
        void ViewEdge(InputEventPtr e,InputDevice device)
        {
            // A movement key in the same frame can overwrite the device's last update time.
            // Use the time of this button's edge for the 300 ms tap/hold decision.
            var button=parts[LookKey];
            if(!lockPointer || ignore || button?.device!=device ||
               !e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>() ||
               !button.ReadValueFromEvent(e,out float value))return;
            bool held=value>.5f;
            if(held==button.isPressed)return;
            viewEvent=true;
            if(held)view.Press(e.time);else view.Release(e.time);
        }
        public static string Label(string code)
        {
            switch(code)
            {
                case "Mouse0":return "ЛКМ";
                case "Mouse1":return "ПКМ";
                case "Mouse2":return "СКМ";
                case "Mouse3":return "М4";
                case "Mouse4":return "М5";
                case "LeftCtrl":return "Ctrl";
                case "LeftShift":return "Shift";
                case "Space":return "Пробел";
                default:return code.StartsWith("Digit")?code.Substring(5):code;
            }
        }
        public string KeyName(int i) => Label(settings.keys[i]);
        public static bool CanBind(string code)
        {
            if(string.IsNullOrEmpty(code))return false;
            if(code.StartsWith("Mouse",StringComparison.Ordinal))
                return code.Length==6 && code[5]>='0' && code[5]<='4';
            return Enum.TryParse<Key>(code,out var key) && Enum.IsDefined(typeof(Key),key) &&
                key!=Key.None && key!=Key.Escape && !char.IsDigit(code[0]);
        }
        public void Rebind()
        {
            keyboard=Keyboard.current;mouse=Mouse.current;
            for(int i=0;i<parts.Length;i++) {
                string k=settings.keys[i];
                if(k.StartsWith("Mouse")) parts[i]=k switch {
                    "Mouse0"=>mouse?.leftButton, "Mouse1"=>mouse?.rightButton, "Mouse2"=>mouse?.middleButton,
                    "Mouse3"=>mouse?.backButton, "Mouse4"=>mouse?.forwardButton,_=>null};
                else parts[i]=keyboard!=null && Enum.TryParse(k,out Key code) && Enum.IsDefined(typeof(Key),code)
                    && code!=Key.None ? keyboard[code]:null;
            }
        }
        public string ReadBinding()
        {
            if(Keyboard.current!=null) foreach(var b in Keyboard.current.allKeys)
                if(b.wasPressedThisFrame)return b.keyCode.ToString();
            var m=Mouse.current;
            if(m==null) return null;
            if(m.leftButton.wasPressedThisFrame)return "Mouse0";
            if(m.rightButton.wasPressedThisFrame)return "Mouse1";
            if(m.middleButton.wasPressedThisFrame)return "Mouse2";
            if(m.backButton.wasPressedThisFrame)return "Mouse3";
            if(m.forwardButton.wasPressedThisFrame)return "Mouse4";
            return null;
        }
        bool waitFire,waitUse;
        public void Sync(PlayerState p)
        {
            yaw=p.yaw; pitch=p.pitch;run=duck=false;ignore=true;
        }
        public void Lock(bool active,bool capture)
        {
            if(active!=lockPointer) {ignore=true;run=duck=viewEvent=false;view.Reset(view.back);lockPointer=active;}
            var mode=active&&capture?CursorLockMode.Locked:CursorLockMode.None;
            if(Cursor.lockState!=mode){Cursor.lockState=mode;ignoreMotion=true;}
            Cursor.visible=mode==CursorLockMode.None;
        }
        public bool Held(int i) => parts[i]?.isPressed==true;
        public bool Tap(int i) => parts[i]?.wasPressedThisFrame==true;
        public Intent Poll(PlayerState p,bool active,double now,float seatedLimit,bool selectingGesture=false)
        {
            if(keyboard!=Keyboard.current || mouse!=Mouse.current) Rebind();
            Intent cmd=new Intent{yaw=yaw,pitch=pitch};
            if(!active && !selectingGesture || ignore)
            {
                waitFire=Held(12);waitUse=Held(13);
                ignore=false;return cmd;
            }
            if(!Held(12) || Tap(12))waitFire=false;
            if(!Held(13) || Tap(13))waitUse=false;
            if(!viewEvent)
            {
                if(Tap(LookKey))view.Press(parts[LookKey].device.lastUpdateTime);
                if(parts[LookKey]?.wasReleasedThisFrame==true)view.Release(parts[LookKey].device.lastUpdateTime);
            }
            viewEvent=false;
            view.Update(now);
            if(selectingGesture)
            {
                if(view.front)cmd.held|=Buttons.Front;
                Button(ref cmd,17,Buttons.Radio);Button(ref cmd,18,Buttons.Voice);
                ignoreMotion=true;
                return cmd;
            }
            Vector2 d=ignoreMotion?Vector2.zero:mouse?.delta.ReadValue()??Vector2.zero;
            ignoreMotion=false;
            yaw=V.Wrap(yaw+d.x*settings.sensitivity);
            if(p.Seated) yaw=p.seatYaw+Mathf.Clamp(V.Wrap(yaw-p.seatYaw),-seatedLimit,seatedLimit);
            pitch=Mathf.Clamp(pitch+d.y*settings.sensitivity*(settings.invert?-1:1),-81,82);
            cmd.yaw=yaw;cmd.pitch=pitch;
            cmd.forward=(Held(0)?1:0)-(Held(1)?1:0);
            cmd.strafe=(Held(3)?1:0)-(Held(2)?1:0);
            if(Tap(4)||Tap(12)||Tap(13)) view.Action(now);
            if(Tap(6))run=!run;
            if(Tap(7))duck=!duck;
            if(settings.toggleRun?run:Held(6))cmd.held|=Buttons.Run;
            if(settings.toggleCrouch?duck:Held(7))cmd.held|=Buttons.Crouch;
            if(view.front)cmd.held|=Buttons.Front;
            Button(ref cmd,4,Buttons.Interact);Button(ref cmd,5,Buttons.Jump);
            Button(ref cmd,9,Buttons.Slot1);Button(ref cmd,10,Buttons.Slot2);Button(ref cmd,11,Buttons.Slot3);
            if(!waitFire)Button(ref cmd,12,Buttons.Fire);
            if(!waitUse)Button(ref cmd,13,Buttons.Use);
            float wheel=mouse?.scroll.y.ReadValue()??0;
            if(cmd.Hold(Buttons.Use) && Mathf.Abs(wheel)>.0001f)
                cmd.wheel=Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(wheel)>=60?wheel/120:wheel),-12,12);
            Button(ref cmd,14,Buttons.Drop);
            Button(ref cmd,15,Buttons.Map);Button(ref cmd,17,Buttons.Radio);Button(ref cmd,18,Buttons.Voice);
            return cmd;
        }
        void Button(ref Intent cmd,int i,Buttons b)
        {
            if(Tap(i))cmd.down|=b;
            if(Held(i))cmd.held|=b;
        }
    }
}
