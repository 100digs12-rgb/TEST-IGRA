using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    // One authority for solo and co-op. The host plays on the local simulation, the NGO endpoint
    // runs as a server without a second copy of the host or a second scene manager.
    public sealed partial class GameApp
    {
        sealed class Guest
        {
            public Profile user;
            public int id,serial,lastSent,ack,pending,seen;
            public double heard,window,voiceWindow;
            public int received,spoken,lastVoice;
        }
        readonly Dictionary<ulong,Guest> guests=new Dictionary<ulong,Guest>();
        NetworkManager network,departing;
        UnityTransport transport;
        bool leader,awaitStart;
        string hostAddress,localInfo,lostReason;
        int endpoint;
        double tryBefore,latestData;
        public bool Serving=>network && leader && network.IsListening && !network.ShutdownInProgress;
        bool OpeningConnection=>connecting && !leader && !IsClient;
        partial void HostNetwork(LobbyState settings)
        {
            endpoint=settings.port;leader=true;awaitStart=true;connecting=false;
            hostAddress="127.0.0.1";tryBefore=Now+8;
        }
        partial void DialNetwork(string host,int port)
        {
            if(connecting || IsClient || !IsMenu)return;
            host=host.Trim();
            if(host.Equals("localhost",StringComparison.OrdinalIgnoreCase))host="127.0.0.1";
            if(!IPAddress.TryParse(host,out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork ||
               ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.Broadcast) || ip.GetAddressBytes()[0]>=224 ||
               host.Count(c=>c=='.')!=3 || port<1 || port>65535)
            {
                Notify("Укажите IPv4-адрес хоста и порт от 1 до 65535");
                return;
            }
            leader=false;connecting=true;awaitStart=true;
            hostAddress=ip.ToString();endpoint=port;tryBefore=Now+14;
        }
        partial void CancelConnect()
        {
            if(OpeningConnection)LeaveNetwork();
        }
        static string LocalIPv4()
        {
            try
            {
                var entries=new List<string>();
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(nic.NetworkInterfaceType==NetworkInterfaceType.Loopback || nic.OperationalStatus!=OperationalStatus.Up)continue;
                    foreach(var uni in nic.GetIPProperties().UnicastAddresses)
                    {
                        if(uni.Address.AddressFamily!=AddressFamily.InterNetwork || IPAddress.IsLoopback(uni.Address))continue;
                        byte[] b=uni.Address.GetAddressBytes();
                        if(b[0]==169 && b[1]==254)continue;
                        entries.Add(uni.Address.ToString());
                        if(entries.Count==2)return string.Join("   /   ",entries);
                    }
                }
                if(entries.Count>0)return entries[0];
            }
            catch(Exception e){Debug.Log("ABYSS адрес недоступен "+e.GetType().Name);}
            return "";
        }
        partial void SessionInfo(ref string text)
        {
            if(IsClient)text="Хост  "+hostAddress+"     Порт  "+endpoint;
            else if(World.Lobby.limit>1)text=Serving?(string.IsNullOrEmpty(localInfo)?"Локальная сеть":localInfo)+
                "     Порт  "+endpoint:awaitStart?"Открываем лобби":"Лобби недоступно";
        }
        void ConnectNow()
        {
            awaitStart=false;
            var hub=new GameObject("Локальная команда");
            hub.SetActive(false);
            transport=hub.AddComponent<UnityTransport>();
            transport.MaxPacketQueueSize=256;
            transport.MaxSendQueueSize=512*1024;
            transport.ConnectTimeoutMS=900;
            transport.MaxConnectAttempts=8;
            transport.DisconnectTimeoutMS=12000;
            transport.HeartbeatTimeoutMS=1000;
            transport.SetConnectionData(hostAddress,(ushort)endpoint,leader?(IsQA?"127.0.0.1":"0.0.0.0"):null);
            network=hub.AddComponent<NetworkManager>();
            network.NetworkConfig=new NetworkConfig{
                NetworkTransport=transport,ConnectionApproval=true,EnableSceneManagement=false,
                PlayerPrefab=null,ForceSamePrefabs=false,ProtocolVersion=Wire.Protocol,TickRate=30,
                ClientConnectionBufferTimeout=10,AutoSpawnPlayerPrefabClientSide=false,
                EnableNetworkLogs=false,NetworkProfilingMetrics=false
            };
            hub.SetActive(true);
            buffers??=new Wire();
            incoming??=new byte[Wire.Limit];
            network.OnClientConnectedCallback+=Connected;
            network.OnClientDisconnectCallback+=Disconnected;
            network.OnTransportFailure+=TransportProblem;
            if(leader)network.ConnectionApprovalCallback=Admit;
            else network.NetworkConfig.ConnectionData=buffers.Join(Profile);
            bool ok=leader?network.StartServer():network.StartClient();
            if(!ok){TransportProblem();return;}
            network.MaximumFragmentedMessageSize=Wire.Limit+512;
            network.CustomMessagingManager.OnUnnamedMessage+=Received;
            latestData=Now;
            if(leader)
            {
                localInfo=IsQA?"127.0.0.1":LocalIPv4();
                Debug.Log($"ABYSS NET | Хост готов, порт {endpoint}, максимум {World.Lobby.limit}");
                Notify("Команда открыта    •    Порт "+endpoint);
            }
        }
        void TransportProblem()=>lostReason=leader?"Не удалось открыть порт. Забег доступен в одиночку.":
            "Не удалось связаться с хостом";
        void Admit(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved=response.CreatePlayerObject=response.Pending=false;
            if(!leader || Sim==null || !World.Available){response.Reason="Команда уже в лифте или на фабрике";return;}
            if(guests.Count+1>=World.Lobby.limit){response.Reason="В команде нет места";return;}
            try
            {
                var user=buffers.OpenJoin(request.Payload);
                if(Profile.id==user.id || guests.Values.Any(g=>g.user.id==user.id))
                {response.Reason="Этот профиль уже в команде";return;}
                guests[request.ClientNetworkId]=new Guest{user=user,heard=Now};
                response.Approved=true;
            }
            catch(Exception){response.Reason="Проверьте версию игры и профиль";}
        }
        void Connected(ulong client)
        {
            if(!network || !leader)return;
            if(!guests.TryGetValue(client,out var guest) || guest.id!=0 || Sim==null)return;
            var person=Sim.Join(guest.user);
            if(person==null)
            {
                guests.Remove(client);
                network.DisconnectClient(client,"Войти можно только на базе");
                return;
            }
            guest.id=person.Id;guest.heard=Now;guest.seen=World.serial;
            sendAt=0;
            Debug.Log($"ABYSS NET | Участник {person.Id} вошёл, всего {World.Online()}");
            Notify(person.record.name+" в команде");
        }
        void Disconnected(ulong client)
        {
            if(!network)return;
            if(!leader)
            {
                var why=network.DisconnectReason;
                lostReason=!string.IsNullOrEmpty(why) && why.Length<140 && why.Any(c=>c>127)?why:
                    IsClient?"Хост завершил игру или связь потеряна":"Не удалось подключиться. Проверьте адрес хоста и порт.";
                return;
            }
            if(!guests.TryGetValue(client,out var guest))return;
            guests.Remove(client);
            if(guest.id==0 || Sim==null)return;
            Sim.Leave(guest.id);
            ForgetVoice(guest.id);
            Debug.Log($"ABYSS NET | Участник {guest.id} вышел, всего {World.Online()}");
            Notify(guest.user.alias+" покидает команду");
        }
        partial void ForgetVoice(int id);
        partial void LeaveNetwork()
        {
            awaitStart=connecting=false;
            if(network)
            {
                var retiring=network;
                network=null;
                retiring.OnClientConnectedCallback-=Connected;
                retiring.OnClientDisconnectCallback-=Disconnected;
                retiring.OnTransportFailure-=TransportProblem;
                if(retiring.CustomMessagingManager!=null)retiring.CustomMessagingManager.OnUnnamedMessage-=Received;
                if(leader)retiring.ConnectionApprovalCallback=null;
                if(retiring.IsListening && !retiring.ShutdownInProgress)
                {
                    if(leader)
                    {
                        foreach(ulong client in retiring.ConnectedClientsIds.ToArray())
                            if(client!=NetworkManager.ServerClientId)retiring.DisconnectClient(client,"Хост завершил игру");
                    }
                    retiring.Shutdown();
                }
                departing=retiring;
                if(!quitting)Destroy(retiring.gameObject,.12f);
            }
            guests.Clear();leader=false;lostReason=null;
            ResetTransfers();
        }
        partial void ReadNetwork(float dt)
        {
            if(awaitStart && !departing && !network)
            {
                try{ConnectNow();}
                catch(Exception e)
                {
                    Debug.LogWarning("ABYSS NET | запуск "+e.Message);
                    TransportProblem();
                }
            }
            if((OpeningConnection || awaitStart) && Now>tryBefore)lostReason="Время подключения истекло";
            if(IsClient && Now-latestData>15)lostReason="Связь с хостом потеряна";
            if(lostReason!=null)
            {
                string reason=lostReason;
                if(IsClient)ToTitle();
                else
                {
                    if(leader && Sim!=null)
                        foreach(var g in guests.Values)if(g.id!=0)Sim.Leave(g.id);
                    LeaveNetwork();
                }
                Notify(reason,6);
                return;
            }
            if(!network)return;
            if(leader)SuperviseGuests();
            else if(IsClient)BlendPositions(dt);
        }
    }
}
