using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        readonly Dictionary<int,Earpiece> speakers=new();
        readonly List<int> vanished=new();
        readonly float[] decoded=new float[Speech.Samples];
        readonly byte[] encoded=new byte[Speech.Bytes];
        int voiceSerial;
        float VoicePower(float rms)=>Math.Clamp(rms/Math.Max(.02f,Rules.test.voiceLevel),0,1);
        bool Hears(PlayerState speaker,PlayerState listener,bool radio)=>speaker!=listener && listener!=null &&
            listener.connected && (radio || V.Distance(listener.p,speaker.p)<=Rules.test.voiceDistance);
        void SendSpeech(float[] samples,bool radio,float rms)
        {
            var p=Me;
            if(p==null || !p.Alive || !network || (!Serving && !IsClient))return;
            radio&=Sim.Run.radio;
            var bytes=Speech.Write(samples,++voiceSerial,radio,encoded);
            if(IsClient)Deliver(NetworkManager.ServerClientId,Channel.Speech,0,bytes,NetworkDelivery.Unreliable);
            else PassSpeech(p,bytes,radio,rms);
        }
        void PassSpeech(PlayerState talker,ArraySegment<byte> message,bool radio,float rms)
        {
            Sim.Voice(talker,VoicePower(rms),radio);
            foreach(var pair in guests)
            {
                var other=World.Player(pair.Value.id);
                if(Hears(talker,other,radio))Deliver(pair.Key,Channel.Speech,talker.Id,message,NetworkDelivery.Unreliable);
            }
        }
        partial void VoicePacket(ulong who,int player,ArraySegment<byte> data)
        {
            if(Sim==null || Me==null)return;
            Guest from=null;
            if(leader)
            {
                if(!guests.TryGetValue(who,out from) || from.id<=0)return;
                if(Now>=from.voiceWindow){from.voiceWindow=Now+1;from.spoken=0;}
                if(++from.spoken>74)return;
                player=from.id;
            }
            if(player<=0 || player==LocalId)return;
            var talker=World.Player(player);
            if(talker==null || !talker.Alive || !talker.connected)return;
            if(!Speech.Read(data,decoded,out int sequence,out bool radio,out float rms))return;
            if(radio && !Sim.Run.radio)return;
            if(leader)
            {
                if(sequence<=from.lastVoice || !talker.pending.Hold(radio?Buttons.Radio:Buttons.Voice))return;
                from.lastVoice=sequence;
                PassSpeech(talker,data,radio,rms);
            }
            if(!Hears(talker,Me,radio))return;
            if(!speakers.TryGetValue(player,out var ear))speakers[player]=ear=new Earpiece(this,player);
            if(ear.serial>=sequence)return;
            ear.Add(decoded,radio,rms,sequence);
            HeardQA(player,radio,rms);
        }
        partial void HeardQA(int player,bool radio,float rms);
        partial void ForgetVoice(int id)
        {
            if(!speakers.TryGetValue(id,out var ear))return;
            speakers.Remove(id);ear.Dispose();
        }
        void TalkFrame()
        {
            MicrophoneFrame();
            if(speakers.Count==0)return;
            vanished.Clear();
            foreach(var pair in speakers)
            {
                var body=World?.Player(pair.Key);
                if(body==null || !body.connected)vanished.Add(pair.Key);
                else pair.Value.Position(body);
            }
            foreach(int id in vanished)ForgetVoice(id);
        }
        void QuitVoice()
        {
            EndMicrophoneCheck();
            foreach(var part in speakers.Values)part.Dispose();
            speakers.Clear();voiceSerial=0;demoSpeech=0;
        }
    }
}
