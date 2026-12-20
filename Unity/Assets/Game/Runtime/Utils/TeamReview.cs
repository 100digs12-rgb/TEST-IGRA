#if ABYSS_QA
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Pose=Abyss.Core.Pose;

namespace Abyss
{
    // Multi-process integration fixture. Only the server sets up the scenes. All guest
    // selections, interactions, shots and lift operation pass through the ordinary network code.
    public sealed partial class GameApp
    {
        int teamSize, seat, teamPort, seen=-1, ownId, itemKey, rescueId, coinsAtStart;
        bool started, once, rejoin, returning, sawDeath, sawHands, sawRestored, sawEnemy, sawHunt, sawBoss,
            sawSeals, sawHome, disconnected, finishTeam;
        double sinceStep, attempted;
        int scout;V firstPoint;
        bool enemyMoved,aimShot;
        float Elapsed=>(float)(Now-sinceStep);
        string SelfName=>seat==0?"Якорь":"Гость "+seat;
        PlayerState Member(int index)=>World?.players.FirstOrDefault(q=>q.record.name==(index==0?"Якорь":"Гость "+index));
        void TeamLog(string label)=>Debug.Log($"ABYSS TEAM {seat} [{Now-began,5:F1}] {label}");
        void BeginTeam()
        {
            started=true;
            seat=int.Parse(Cli("-seat","0"));teamSize=int.Parse(Cli("-group","2"));teamPort=int.Parse(Cli("-port","17777"));
            Profile.alias=SelfName;
            Require(IsQA && !Config.micEnabled && teamSize>=2 && teamSize<=10 && seat>=0 && seat<teamSize,"Параметры прогона");
            if(Application.isBatchMode)Application.targetFrameRate=seat==0?30:20;
            else Application.targetFrameRate=40;
            if(seat==0)
            {
                Rules.test.startingSeed=9174;
                Require(BeginRun(0,true,"Связь",teamSize,teamPort,true),"Создание хоста");
            }
            else DialNetwork("127.0.0.1",teamPort);
            active=true;attempted=sinceStep=Now;
        }
        void TeamReview()
        {
            if(finishTeam)return;
            if(frame%12==1 && File.Exists(Path.Combine(output,"cancel.txt")) &&
               File.GetLastWriteTimeUtc(Path.Combine(output,"cancel.txt"))>DateTime.UtcNow.AddSeconds(-Math.Max(1,Now-began)))
            {finishTeam=true;faults++;Done();return;}
            if(!started){if(frame>=4)BeginTeam();return;}
            if(IsMenu)
            {
                if(seat==0){Require(false,"Хост закончил сессию прежде времени");return;}
                if(OpeningConnection || awaitStart)return;
                if(disconnected)
                {
                    if(!rejoin && !departing)
                    {
                        rejoin=true;attempted=Now;DialNetwork("127.0.0.1",teamPort);return;
                    }
                    if(!rejoin)return;
                    if(string.IsNullOrEmpty(announcement) || !announcement.Contains("лифт") && !announcement.Contains("фабрик"))
                    {
                        Require(false,"Ожидался отказ во время вылазки, получено "+announcement);return;
                    }
                    TeamLog("Отказ при попытке подключения на фабрике подтверждён");
                    finishTeam=true;Done();return;
                }
                if(rejoin && !returning)
                {
                    if(!departing && Now-attempted>.66)
                    {
                        returning=true;attempted=Now;DialNetwork("127.0.0.1",teamPort);
                    }
                    return;
                }
                if(seen>=14 && sawHome)
                {
                    TeamLog("Хост завершил сессию, показано главное меню. "+announcement);
                    Require(!IsClient && network==null && files.All().All(s=>!s.Present),"Слот остаётся у хоста");
                    finishTeam=true;Done();return;
                }
                Require(false,"Выход в меню на этапе "+seen+" "+announcement);return;
            }
            if(seat==0 && !Serving)
            {
                Require(Now-attempted<8,"Сервер не запустился");
                return;
            }
            if(seat!=0 && !IsClient)return;
            if(ownId==0)
            {
                ownId=LocalId;
                Require(Me.record.name==SelfName && Sim.Run.level==1,"Профиль и уровень");
                coinsAtStart=Sim.Run.coins;
                if(seat==0)File.WriteAllText(Path.Combine(output,"listening.txt"),teamPort.ToString());
                TeamLog($"Идентификатор {LocalId}. Профиль {SelfName}");
            }
            var other=Member(1);
            int k=World.signal;
            if(k!=seen)
            {
                seen=k;sinceStep=Now;once=false;
                injected=new Intent{yaw=Me.yaw,pitch=Me.pitch};
                TeamLog($"Этап {k} | игроки {World.Online()} | уровень {Sim.Run.level} | пакеты {mark} | отправлено {sentTraffic} Б | принято {receivedTraffic} Б");
            }
            if(Elapsed>(k==0?98:k==5||k==11?45:19))
            {
                Require(false,$"Задержка этапа {k}, лифт {Sim.Lift.stage}, команда {World.Online()}, цель {Sim.Aim(Me)?.key}, гость {other?.pose}/{other?.Held?.kind}, {other?.record.hp} HP, {announcement}");return;
            }
            if(k>0 && k<12 && other==null){Require(false,"Нет оператора");return;}
            if(k==0)
            {
                if(seat==0 && World.Online()==teamSize && guests.All(p=>p.Value.ack>2))
                {
                    Require(World.players.Select(p=>p.record.team).Distinct().Count()==teamSize,"Цвета команды");
                    PlaceTeam();
                    Warp(new V(-1.32f,0,-1.7f),31,-11);
                    other.Warp(new V(.22f,0,-1.07f),0);
                    Sim.Scatter(Sim.Run.New(Kind.Potion,2),new V(.22f,.207f,.26f),staticItem:true);
                    Sim.Mark();World.signal=1;
                }
                return;
            }
            ReadTeam(k,other);
            VoiceReview(k);
            if(seat==0)HostTeam(k,other);
            else if(seat==1)OperateTeam(k);
            else if(k==6 && seat==teamSize-1 && teamSize>2 && Elapsed>.45)
            {
                Require(sawEnemy,"Вылет после появления врагов");
                disconnected=true;TeamLog("Имитируем выход с фабрики");ToTitle();return;
            }
            else if(k==1 && !once){injected.choice=Choice.Gesture;injected.arg=seat%4;once=true;}
            if(Me!=null){Input.yaw=injected.yaw;Input.pitch=injected.pitch;}
        }
        void PlaceTeam()
        {
            int index=4;
            foreach(var q in World.players)
            {
                if(q==Member(1))q.Warp(Sim.Layout.At("Lift",.25f,1.53f),139,-7);
                else q.Warp(Sim.Layout.Berth(q==Me?1:index++),180);
            }
            injected=new Intent{yaw=180,pitch=6};
        }
        void ReadTeam(int k,PlayerState guest)
        {
            var host=Member(0);
            if(k==1)
            {
                var d=Sim.Drops.FirstOrDefault(d=>d.item.kind==Kind.Potion);
                if(d!=null)itemKey=d.item.id;
                Require(World.Online()==teamSize,"Все участники");
            }
            if(k==2 && guest.Held?.id==itemKey)sawHands=true;
            if(k==3 && !host.Alive && Sim.Drops.Any(d=>d.item.kind==Kind.Soul))sawDeath=true;
            if(k==4 && host.record.hp==10 && guest.record.hp==75)sawRestored=true;
            if(k==5 && Sim.Lift.stage==Passage.Announcing)Require(Sim.Lift.operatorId==guest.Id,"Лифт вызван гостем");
            if(k==6 && Sim.Away)
            {
                sawEnemy=World.enemies.Count>0 && World.enemies.Any(e=>!e.Dummy && !e.Boss && e.Alive);
                Require(Sim.Raid.participants==teamSize && Sim.Plan.Connected(),"Общая карта и размер команды");
                if(scout==0)
                {
                    var patrol=World.enemies.First(e=>e.Alive && !e.Boss && e.breed==Breed.Mouse);
                    scout=patrol.id;firstPoint=patrol.p;
                }
                else if(V.Distance(firstPoint,Sim.FindEnemy(scout).p)>.025f)enemyMoved=true;
            }
            if(k==9 && Elapsed>4.22 && !aimShot){Shot("Target");aimShot=true;}
            if(k==8 && Sim.Hunted==guest.Id && guest.Held?.kind==Kind.Toy)sawHunt=true;
            if(k==9 && Sim.Power && Sim.Beast!=null && Sim.Raid.installedBy==guest.Id)sawBoss=true;
            if(k==10 && Sim.Raid.settled && guest.raidSeals==Sim.SealCount(1,teamSize))sawSeals=true;
            if(k==12 && Sim.Run.level==2 && !Sim.Away && guest!=null && guest.record.seals==Sim.SealCount(1,teamSize))
                sawHome=true;
            if(k==12 && Elapsed>.22 && !once)
            {
                TeamLog($"Предмет={sawHands} смерть={sawDeath} игла={sawRestored} монстры={sawEnemy} погоня={sawHunt} босс={sawBoss} награды={sawSeals} база={sawHome}");
                Require(enemyMoved,"Движение мыши");
                Require(sawHands && sawDeath && sawRestored && sawEnemy && sawHunt && sawBoss && sawSeals && sawHome &&
                    Sim.Run.radio && Sim.Run.coins==coinsAtStart-Rules.test.radioPrice,"Состояния двух сцен");
                Require(nearCount>=5 && airCount>=5 && sawSpeaker,"Два канала связи и индикатор говорящего");
                once=true;
            }
            if(k==14 && !once)
            {
                Require(guest!=null && guest.Id==rescueId && guest.record.seals==Sim.SealCount(1,teamSize) && ownId==LocalId,
                    "Повторный вход с восстановлением идентификатора и награды");
                TeamLog($"Награда {guest.record.seals}, дублоны {Sim.Run.coins}, повторный вход ОК");
                once=true;
            }
            if(k==5 && Sim.Lift.stage==Passage.Countdown && Sim.Lift.time>2.31f && Sim.Lift.time<2.61f && lastStage!=Passage.Countdown)
            {Shot("Departure");lastStage=Passage.Countdown;}
            if(k<12 && guest!=null)rescueId=guest.Id;
            if(k!=n && Elapsed>.36 && k!=13 && k!=14)
            {
                n=k;
                Shot("Stage"+k.ToString("00"));
            }
        }

        void HostTeam(int k,PlayerState guest)
        {
            switch(k)
            {
                case 1:
                    if(guest.Held?.kind==Kind.Potion)
                    {
                        Require(guest.Held.id==itemKey && Sim.FindDrop(itemKey)==null,"Единственный предмет");
                        World.signal=2;
                    }
                    break;
                case 2:
                    if(Sim.FindDrop(itemKey)!=null && !guest.Busy && Elapsed>1.3f)
                    {
                        Require(!guest.Bag.slots.Any(s=>s.Top?.id==itemKey),"Бросок без дублирования");
                        Warp(new V(.22f,0,.24f),90);
                        Sim.Hurt(Me,123);
                        World.signal=3;
                    }
                    break;
                case 3:
                    if(guest.Held?.kind==Kind.Soul)
                    {
                        Require(guest.Held.variant==Me.Id,"Верная душа");
                        guest.Warp(Sim.ArcadePoint(.278f,0,-1.906f),0);
                        World.signal=4;
                    }
                    break;
                case 4:
                    if(Me.Alive && !World.arcade.Used && !guest.Busy)
                    {
                        Require(sawRestored,"Здоровье после иглы");
                        var radio=Sim.StationPoint(ActionId.Radio);
                        Warp(radio.WithY(0)-V.Right*1.65f,0);AimAt(radio);
                        World.signal=15;
                    }
                    break;
                case 15:
                    if(!Sim.Run.radio && Elapsed>.68){injected.down=Buttons.Interact;return;}
                    if(Sim.Run.radio && Elapsed>1.3)
                    {
                        PlaceTeam();AimAt(guest.p+V.Up);World.signal=5;
                    }
                    break;
                case 5:
                    if(Sim.Away && Sim.Lift.stage==Passage.Ground)
                    {
                        Require(World.players.All(p=>p.ready),"Все загрузили сцену");
                        AimAt(Sim.Plan.Start.p+V.Up*1.35f);
                        World.signal=6;
                    }
                    break;
                case 6:
                    if(Elapsed<2.8f)return;
                    if(teamSize>2)
                    {
                        if(World.Online()==teamSize)return;
                        var gone=Member(teamSize-1);
                        Require(gone!=null && !gone.Alive && !gone.connected && Sim.Raid.participants==teamSize,
                            "Отсоединение на этаже засчитано как гибель");
                    }
                    Isolate();
                    var f=Sim.Plan;
                    guest.Warp(f.toy.WithY(0)+f.ToyLook*1.41f,0);
                    World.signal=7;
                    break;
                case 7:
                    if(Sim.Hunted==guest.Id)
                    {
                        guest.Warp(Sim.Plan.pedestal-V.Look(Sim.Plan.frame*90)*1.77f,0);
                        World.signal=8;
                    }
                    break;
                case 8:
                    if(Sim.Beast!=null)
                    {
                        V axis=V.Look(Sim.Plan.frame*90);
                        var center=Sim.Plan.Arena.p;
                        Warp(center-axis*5.31f+axis.Turn(90)*2.46f,0);
                        AimAt(center+V.Up*2.18f);
                        World.signal=9;
                    }
                    break;
                case 9:
                    var e=Sim.Beast;
                    if(e.Alive && !once)
                    {
                        // Test only the network round trip for the last attack. Normal HP is used in the full tour.
                        e.hp=1;e.frozen=Sim.Now+Sim.Ticks(12);
                        e.p=Sim.Plan.Arena.p;
                        guest.Warp(e.p-V.Look(Sim.Plan.frame*90)*3.96f,0);
                        once=true;
                    }
                    if(Sim.Raid.settled)
                    {
                        Require(guest.dealt>0 && guest.raidSeals==Sim.SealCount(1,teamSize),"Гость нанёс урон и получил печати");
                        World.signal=10;
                    }
                    break;
                case 10:
                    if(Elapsed>1.41f)
                    {
                        PlaceTeam();AimAt(guest.p+V.Up);
                        World.signal=11;
                    }
                    break;
                case 11:
                    if(!Sim.Away && Sim.Lift.stage==Passage.Ground)World.signal=12;
                    break;
                case 12:
                    if(guest==null)
                    {
                        Require(World.Online()==(teamSize>2?teamSize-2:1),"Отсоединение на базе");
                        World.signal=13;
                    }
                    break;
                case 13:
                    if(guest!=null && Elapsed>1)
                    {
                        var saved=files.Open(0);
                        Require(saved.Available && saved.value.run.level==2 && saved.value.run.records.Find(r=>r.id==guest.Id)?.seals==Sim.SealCount(1,teamSize),
                            "Хост сохранил результат вылазки");
                        World.signal=14;
                    }
                    break;
                case 14:
                    if(Elapsed>1.27f)
                    {
                        TeamLog("Завершаем сессию");
                        ToTitle();finishTeam=true;Done();
                    }
                    break;
            }
        }
        void OperateTeam(int k)
        {
            if(Sim.Lift.Locked){injected=new Intent{yaw=Me.yaw,pitch=Me.pitch};return;}
            if(k==5 || k==11)
            {
                if(Sim.Lift.stage==Passage.Ground && Sim.Away==(k==11))
                {
                    AimAt(Sim.Layout.LiftButton);
                    if(!once && Elapsed>.45){injected.down=Buttons.Interact;injected.held=Buttons.Interact;once=true;}
                }
                else
                {
                    injected.held=0;
                    injected.yaw=180;injected.pitch=7;
                }
                return;
            }
            if(k==12 && Elapsed>1.18)
            {
                rejoin=true;attempted=Now;TeamLog("Повторный вход на базу");
                ToTitle();return;
            }
            if(Me.Busy)return;
            switch(k)
            {
                case 1:
                case 3:
                    var kind=k==1?Kind.Potion:Kind.Soul;
                    var item=Sim.Drops.FirstOrDefault(d=>d.item.kind==kind);
                    if(item!=null)
                    {
                        AimAt(item.p);
                        if(Elapsed>(k==1?.96f:1.55f) && Me.Held?.kind!=kind)injected.down=Buttons.Interact;
                    }
                    break;
                case 2:
                    injected.yaw=57;injected.pitch=6;
                    if(!once && Elapsed>.89){injected.down=Buttons.Drop;once=true;}
                    break;
                case 4:
                    bool insert=World.tray==null;
                    AimAt(insert?Sim.Layout.At("Arcade",0,-.415f,1.16f):Sim.ArcadePoint(-.25f,1.31f,-.419f));
                    if(!Member(0).Alive && !World.arcade.Used && Elapsed>.81 && (insert || Elapsed>2.12))
                        injected.down=Buttons.Interact;
                    break;
                case 7:
                    AimAt(Sim.Plan.toy.WithY(.37f));
                    if(Elapsed>.97 && Me.Held?.kind!=Kind.Toy)injected.down=Buttons.Interact;
                    break;
                case 8:
                    AimAt(Sim.Plan.pedestal+V.Up*1.17f);
                    if(Elapsed>1.45 && Me.Held?.kind==Kind.Toy)injected.down=Buttons.Interact;
                    break;
                case 9:
                    var beast=Sim.Beast;
                    if(beast==null)return;
                    AimAt(beast.Center);
                    if(Me.Bag.active!=0){injected.down=Buttons.Slot1;break;}
                    if(beast.Alive && beast.hp==1 && Elapsed>4.49)
                        injected.down=Buttons.Fire;
                    break;
            }
        }
    }
}
#endif
