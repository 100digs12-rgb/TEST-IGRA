using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using Unity.Collections;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    public sealed partial class GameApp
    {
        enum Channel : byte { State=1, Input=2, Speech=3 }
        Wire buffers;
        byte[] incoming;
        readonly List<ulong> sendTo=new List<ulong>(),latePeers=new List<ulong>();
        double sendAt,nextOrder;
        int mark,orderIndex,latestPulse;
        Intent recent;
        long sentTraffic,receivedTraffic;
        const double Step=1d/20;

        void ResetTransfers()
        {
            nextOrder=sendAt=0;mark=latestPulse=orderIndex=0;
            recent=default;receivedTraffic=sentTraffic=0;
            sendTo.Clear();latePeers.Clear();ResetBlend();
        }
        void Deliver(ulong peer,Channel code,int player,ArraySegment<byte> data,NetworkDelivery delivery)
        {
            if(!network || !network.IsListening || network.ShutdownInProgress)return;
            using var packet=new FastBufferWriter(5+data.Count,Allocator.Temp);
            packet.WriteValueSafe((byte)code);
            packet.WriteValueSafe(player);
            packet.WriteBytesSafe(data.Array,data.Count,data.Offset);
            network.CustomMessagingManager.SendUnnamedMessage(peer,packet,delivery);
            sentTraffic+=packet.Length;
        }
        void Reject(ulong client,string reason)
        {
            if(!leader){lostReason=reason;return;}
            if(network && guests.ContainsKey(client))network.DisconnectClient(client,reason);
        }
        void Received(ulong who,FastBufferReader packet)
        {
            if(!network || lostReason!=null || network.ShutdownInProgress)return;
            if(leader && !guests.ContainsKey(who) || !leader && who!=NetworkManager.ServerClientId)return;
            try
            {
                if(packet.Length-packet.Position<6)throw new InvalidDataException();
                packet.ReadValueSafe(out byte type);
                packet.ReadValueSafe(out int player);
                int n=packet.Length-packet.Position;
                var kind=(Channel)type;
                int max=kind==Channel.State && !leader?Wire.Limit:kind==Channel.Speech?768:96;
                if(n<1 || n>max || leader && player!=0)throw new InvalidDataException();
                receivedTraffic+=n+5;
                packet.ReadBytesSafe(ref incoming,n);
                var data=new ArraySegment<byte>(incoming,0,n);
                if(kind==Channel.Speech) {VoicePacket(who,player,data);return;}
                if(leader && kind==Channel.Input){ApplyCommand(who,data);return;}
                if(!leader && kind==Channel.State && player>0){ApplyWorld(player,data);return;}
                throw new InvalidDataException();
            }
            catch(Exception e)
            {
                Debug.LogWarning("ABYSS NET | получены несовместимые данные "+e.GetType().Name+" "+e.Message);
                Reject(who,"Неверные данные сессии. Проверьте версии игры.");
            }
        }
        partial void VoicePacket(ulong who,int player,ArraySegment<byte> data);
        void ApplyCommand(ulong who,ArraySegment<byte> bytes)
        {
            if(!guests.TryGetValue(who,out var guest) || guest.id==0 || Sim==null)return;
            if(Now>=guest.window){guest.window=Now+1;guest.received=0;}
            if(++guest.received>175){Reject(who,"Слишком много команд");return;}
            var c=buffers.ReadOrder(bytes);
            if(c.serial<=guest.serial || c.ack>guest.lastSent)return;
            guest.serial=c.serial;
            if(c.ack>guest.ack){guest.ack=c.ack;guest.pending=0;}
            guest.heard=Now;
            if(c.level!=World.levelSerial)return;
            if(World.lift.stage==Passage.Travel)Sim.ReportLoaded(guest.id,c.level,c.loaded);
            Sim.Command(guest.id,c.intent);
        }
        void SuperviseGuests()
        {
            if(Sim==null || !Serving)return;
            latePeers.Clear();
            foreach(var pair in guests)
            {
                var player=pair.Value;
                if(Now-player.heard>15){latePeers.Add(pair.Key);continue;}
                if(Now-player.heard>.52 && player.id!=0)
                {
                    var p=World.Player(player.id);
                    if(p!=null)Sim.Command(p.Id,new Intent{yaw=p.yaw,pitch=p.pitch});
                }
            }
            foreach(var id in latePeers)Reject(id,"Истекло время ожидания команд");
        }
        partial void Publish(float dt)
        {
            if(!Serving || Sim==null || guests.Count==0 || Now<sendAt)return;
            sendAt=Math.Max(Now,sendAt+Step);
            if(Now-sendAt>=0)sendAt=Now+Step;
            sendTo.Clear();
            int after=World.serial;
            foreach(var pair in guests)
            {
                var g=pair.Value;
                if(g.id==0 || g.pending>=6)continue;
                sendTo.Add(pair.Key);after=Math.Min(after,g.seen);
            }
            if(sendTo.Count==0)return;
            try
            {
                var bytes=buffers.Snapshot(World,++mark,after,out _);
                foreach(var id in sendTo)
                {
                    if(!guests.TryGetValue(id,out var g))continue;
                    Deliver(id,Channel.State,g.id,bytes,NetworkDelivery.ReliableFragmentedSequenced);
                    g.lastSent=mark;g.seen=World.serial;g.pending++;
                }
            }
            catch(Exception e)
            {
                Debug.LogWarning("ABYSS NET | отправка мира "+e.Message);
                lostReason="Обмен данными остановлен. Можно продолжить в одиночку.";
            }
        }
        partial void Send(Intent intent,float dt)
        {
            if(!IsClient || !network || !network.IsConnectedClient)return;
            bool urgent=intent.down!=0 || intent.wheel!=0 || intent.choice!=Choice.None || recent.held!=intent.held ||
                recent.forward!=intent.forward || recent.strafe!=intent.strafe;
            if(!urgent && Now<nextOrder)return;
            recent=intent;
            nextOrder=Now+1d/40;
            var order=new ClientOrder{serial=++orderIndex,level=World.levelSerial,ack=mark,loaded=Stage.Progress,intent=intent};
            var bytes=buffers.Order(order);
            Deliver(NetworkManager.ServerClientId,Channel.Input,0,bytes,NetworkDelivery.ReliableSequenced);
        }
        void ApplyWorld(int assigned,ArraySegment<byte> data)
        {
            var state=buffers.OpenSnapshot(data,out int serial);
            if(serial<=mark)return;
            var local=state.Player(assigned);
            if(local==null || !local.connected)throw new InvalidDataException("Нет персонажа");
            if(IsMenu && OpeningConnection)
            {
                var sim=new Simulation(Rules);
                sim.Mirror(state);connecting=false;
                Enter(sim,assigned,true);
                latestPulse=state.serial;
                Debug.Log($"ABYSS NET | Связь установлена, игрок {assigned}");
            }
            else if(IsClient && LocalId==assigned && Sim!=null)
            {
                if(state.levelSerial!=World.levelSerial || !Me.Alive && local.Alive || Me.seat!=local.seat)
                {
                    ResetBlend();
                    Input.Sync(local);
                }
                else TrackPositions(state);
                Sim.Mirror(state);
            }
            else return;
            mark=serial;latestData=Now;
            CollectSkin(local);
            foreach(var e in state.cues)
            {
                if(e.seq>latestPulse)RemoteCue(e);
                latestPulse=Math.Max(e.seq,latestPulse);
            }
        }
    }
}
