using System;
using System.Collections.Generic;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        readonly GameObject[,] stack=new GameObject[3,3];
        readonly ItemView[] stock=new ItemView[11];
        readonly Dictionary<int,ItemView> arranged=new Dictionary<int,ItemView>();
        readonly HashSet<int> visibleProducts=new HashSet<int>();
        readonly Lettering[] tags=new Lettering[15];
        readonly int[] priceShown=new int[15];
        readonly Lettering[] odds=new Lettering[4];
        readonly List<V> focusItems=new List<V>();
        readonly List<string> focusZones=new List<string>();
        ItemView cooking,smithWeapon;
        Wisp kettle;
        GameObject radio,radioStand,sealOnBench;
        Transform hammer;
        bool chestPlayed,chefPlayed,closetPlayed;
        float metalFlash,greeting,helloDelay;
        int previousOdds;
        Market Counter=>app.Sim.Shop;
        Core.Store Inventory=>app.Sim.Store;
        Quaternion Angle(string zone)=>Quaternion.Euler(0,-layout.zones[zone][3],0);
        Lettering Tag(string name,float x,float z,float y,float width,float height,float tilt=0,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            return new Lettering(app.Labels,room.transform,layout.At(name,x,z,y).U(),Angle(name)*Quaternion.Euler(tilt,0,0),width,height,anchor);
        }
        partial void MakeHome()
        {
            Upholster();
            arranged.Clear();visibleProducts.Clear();
            cooking=null;smithWeapon=null;radio=radioStand=null;sealOnBench=null;
            previousOdds=-1;metalFlash=helloDelay=greeting=0;
            chestPlayed=chefPlayed=closetPlayed=false;
            for(int j=0;j<3;j++)
            {
                float x=layout.soup_x[j];
                var position=layout.At("Soup",x,layout.bowl_rows_y[2],1.022f).U();
                for(int k=0;k<3;k++)
                    stack[j,k]=art.Place("bowl"+j,room.transform,position+Vector3.up*(k*layout.radii[j]*.724f),270);
                tags[j]=Tag("Soup",x-.06f,-.656f,.886f,.308f,.167f,12);
            }
            for(int i=0;i<11;i++)
            {
                float x=i==10?layout.relic_x:layout.vials_x[i];
                stock[i]=null;
                tags[i+3]=Tag("Vials",x-.043f,-.651f,.885f,.218f,.146f,12);
            }
            tags[14]=Tag("Vials",-.31f,.17f,1.461f,.488f,.128f);
            if(art.Contains("Radio"))
            {
                radioStand=art.Place("RadioStand",room.transform,layout.At("Vials",-.31f,.302f,1.022f).U(),270);
                radio=art.Place("Radio",room.transform,layout.At("Vials",-.31f,.264f,1.681f).U(),270);
                radio.transform.localScale=Vector3.one*1.4f;
            }
            for(int j=0;j<tags.Length;j++)priceShown[j]=int.MinValue;
            for(int j=0;j<4;j++)
            {
                bool title=j%2==0;
                odds[j]=Tag("Forge",title?1.267f:2.069f,.252f,j<2?2.335f:2.035f,title?1.104f:.445f,
                    title?.17f:.203f,0,title?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);
            }
            hammer=modules["Forge"].Part("Forge.Hammer");
            if(art.Contains("Seal"))sealOnBench=art.Place("Seal",room.transform,Vector3.zero,180);
            FitLocker();FitSmith();FitPress();
            art.Pose(modules["Chef"],"Chef_Idle",0);
            kettle=new Wisp(art.Place("spirit0",modules["Pot"].transform,Vector3.zero));
            seller=new CookRig(modules["Chef"],modules["Pot"],art.Mat("Base.Brew"));
            LivingCloset();
            wardrobe=new Wardrobe(modules["Closet"]);
            MakeOtherStations();
        }
        partial void MakeOtherStations();
        partial void OperateOtherStations(float dt);
        void FocusAt(V pos,string zone)
        {
            focusItems.Add(pos);focusZones.Add(zone);
        }
        partial void LookAtShop(PlayerState player,Action<V,string> visit)
        {
            for(int i=0;i<focusItems.Count;i++)
                if((player.p-focusItems[i]).Sqr<29)visit(focusItems[i],focusZones[i]);
        }
        void MarkPrice(int j,int price)
        {
            bool lack=price>app.Sim.Run.coins;
            int code=price<0?0:lack?-price:price;
            if(priceShown[j]==code)return;
            priceShown[j]=code;
            string label=price<0?"–":price.ToString();
            if(j==14)label=price<0?"":"Рация  "+label;
            tags[j].Set(label,lack?Ink.red:Ink.honey);
        }
        void Larder()
        {
            var wares=Counter;
            for(int i=0;i<3;i++)
            {
                int count=wares.soup[i];
                for(int j=0;j<3;j++)if(stack[i,j].activeSelf!=(j<count))stack[i,j].SetActive(j<count);
                if(count>0)FocusAt(stack[i,count-1].transform.position.Sim(),"Soup");
                MarkPrice(i,count>0?wares.soupPrice[i]:-1);
            }
            for(int i=0;i<11;i++)
            {
                bool relic=i==10;
                int variant=relic?wares.charm:wares.vial[i];
                MarkPrice(i+3,variant<0?-1:relic?rules.player.relic.price[variant]:wares.price[variant]);
                var thing=stock[i];
                if(thing!=null && thing.item.variant!=variant){thing.Remove();stock[i]=thing=null;}
                if(variant<0)continue;
                if(thing==null)
                {
                    float x=relic?layout.relic_x:layout.vials_x[i];
                    var it=new Item{kind=relic?Kind.Relic:Kind.Potion,variant=variant,id=-30-i};
                    stock[i]=thing=Item(it,room.transform);
                    thing.T.position=layout.At("Vials",x,-.066f,1.065f).U();
                    thing.T.rotation=Angle("Vials");
                }
                FocusAt(thing.T.position.Sim()+V.Up*.183f,"Vials");
            }
            MarkPrice(14,app.Sim.Run.radio?-1:rules.test.radioPrice);
            if(radio && radio.activeSelf==app.Sim.Run.radio)
            {radio.SetActive(!app.Sim.Run.radio);radioStand.SetActive(!app.Sim.Run.radio);}
            if(radio && radio.activeSelf)FocusAt(radio.transform.position.Sim()+V.Up*.16f,"Vials");
        }
        ItemView Put(Item it,V where,string zone,Quaternion orientation)
        {
            visibleProducts.Add(it.id);
            if(!arranged.TryGetValue(it.id,out var piece))
                arranged[it.id]=piece=Item(it,room.transform);
            piece.T.SetPositionAndRotation(where.U(),orientation);
            piece.Swirl(elapsed);
            if(!it.Staff)FocusAt(where+V.Up*(it.kind==Kind.Soup?.064f:.164f),zone);
            return piece;
        }
        void Shelving(string zone,Item[] array)
        {
            var angle=Angle(zone);
            for(int j=0;j<array.Length;j++)
            {
                var it=array[j];if(it==null)continue;
                bool inserting=false;
                foreach(var p in world.players)
                    if(p.pose==Pose.Insert && p.visual?.id==it.id && p.Phase<.903f)
                    {inserting=true;break;}
                if(!inserting)Put(it,layout.Shelf(zone,j),zone,angle);
            }
        }
        void StockRoom()
        {
            visibleProducts.Clear();
            Shelving("Stores",Inventory.supplies);Shelving("Relics",Inventory.relics);
            var meal=Counter.ready;
            for(int j=0;j<meal.Length;j++)
                if(meal[j]!=null) Put(meal[j],layout.Delivered(j),"Soup",Angle("Soup"));
            var staff=Inventory.press;
            if(staff!=null)
            {
                bool placing=false;
                foreach(var p in world.players) if(p.pose==Pose.Insert && p.visual?.id==staff.id && p.Phase<.9f)placing=true;
                if(!placing)OnPlaten(staff);
            }
            obsolete.Clear();
            foreach(var pair in arranged)if(!visibleProducts.Contains(pair.Key))obsolete.Add(pair.Key);
            foreach(var key in obsolete){arranged[key].Remove();arranged.Remove(key);}
        }
        static V Blend(V a,V b,float t,float first,float last)=>V.Lerp(a,b,HoldPose.Ease(t,first,last));
        void Kitchen(float dt)
        {
            var market=Counter;
            var order=market.preparing;
            float t=market.service;
            if(cooking!=null && cooking.item.id!=order?.id) {cooking.Remove();cooking=null;}
            if(order!=null)
            {
                int i=order.variant;
                if(cooking==null)cooking=Item(order,room.transform);
                cooking.T.position=Preparation(t,i,market.soup[i],market.mealIndex).U();
                cooking.T.rotation=Angle("Soup");
                cooking.Fill(HoldPose.Ease(t,rules.player.events_s.fill-.055f,rules.player.events_s.fill+.155f),Vector3.up);
                art.Pose(modules["Chef"],i==0?"Chef_Serve0":i==1?"Chef_Serve1":"Chef_Serve2",t);
                art.Pose(modules["Pot"],"Pot_Serve",t);
                chefPlayed=true;
            }
            else
            {
                if(chefPlayed){art.Pose(modules["Pot"],"Pot_Serve",0);chefPlayed=false;}
                helloDelay=Max(0,helloDelay-dt);
                if(helloDelay==0 && V.Distance(me.p,layout.At("Chef"))<4.2f)
                {greeting=1.63f;helloDelay=21;}
                greeting=Max(0,greeting-dt);
                if(market.reacting>0)art.Pose(modules["Chef"],market.reaction<0?"Chef_Refuse":"Chef_Approve",
                    market.reaction<0?(.42f-market.reacting)*1.84f:1.18f-market.reacting);
                else if(greeting>0)art.Pose(modules["Chef"],"Chef_Hello",1.63f-greeting);
            }
            CookFrame(dt);
            float hide=order==null?0:HoldPose.Arch(t,.37f,.89f,2.502f,2.968f);
            kettle.Steam(elapsed,new Vector3(-.068f,1.065f,-.076f),1.236f*(1-hide),180);
            if(Chance(8,dt))sparks.Add("Mist",layout.At("Pot",Random(-.28f,.28f),Random(-.28f,.28f),1.036f).U(),
                new Vector3(.026f,.284f,.043f),.027f,.74f,-.31f);
        }
        void Cabinets(float dt)
        {
            float open=world.chestOpen;
            if(open>0 || chestPlayed)Lid(open,dt);
            var p=world.Player(world.cabinet);
            bool playing=p?.pose==Pose.Dress;
            if(playing || closetPlayed)
            {
                float t=playing?p.poseTime:0;
                art.Pose(modules["Closet"],"Closet_Change",t);
                closetSheen=HoldPose.Arch(t,.26f,.664f,2.4f,2.89f);
                if(closetSheen>.1f && Chance(39,dt))
                {
                    float a=Random(-PI,PI);
                    var center=layout.At("Closet",Sin(a)*.554f,-.654f,1.39f+.75f*Cos(a));
                    sparks.Add(effects.Roll(3)>0?"Rim2":"Star",center.U(),new Vector3(Cos(a),-Sin(a),t<1.53f?.49f:-.57f),
                        Random(.01f,.032f),.445f,.26f);
                }
                closetPlayed=playing;
            }
            GazeAtVisitors(p,playing,dt);
        }
        void Blacksmith(float dt)
        {
            int chance=app.Sim.Odds();
            if(chance!=previousOdds)
            {
                var blue=ConvertSpace.Hex("83e7ff");var emerald=ConvertSpace.Hex("87ff63");
                odds[0].Set("УСПЕХ",emerald);odds[1].Set(chance+"%",emerald);
                odds[2].Set("БЕЗ ИЗМЕНЕНИЙ",blue);odds[3].Set((100-chance)+"%",blue);
                previousOdds=chance;
            }
            metalFlash=Max(0,metalFlash-4.9f*dt);
            ForgeFrame(dt);
        }
        partial void UpdateHome(float dt)
        {
            focusItems.Clear();focusZones.Clear();
            Fuel(dt);SettleSeats(dt);
            Recycling(dt);Larder();StockRoom();Kitchen(dt);Cabinets(dt);Blacksmith(dt);BenchShadows();
            OperateOtherStations(dt);
        }
        void HomeEffect(Pulse cue)
        {
            if(Factory || Title)return;
            var at=cue.origin.U();
            switch(cue.name)
            {
                case "seal":
                    sealFade=0;
                    sealBurst=sealAt;
                    break;
                case "hammer":
                    impactAge=0;
                    impactIndex=cue.number;
                    impactPoint=crystalTop;
                    metalFlash=1;
                    if(me.Id==cue.actor)Shake(cue.number==3?.391f:.261f);
                    break;
                case "upgradeStaff":
                case "steady":
                    resultTime=0;
                    resultActor=cue.actor;
                    resultOrigin=crystalTop;
                    resultSuccess=cue.name=="upgradeStaff";
                    resultLevel=smithLevel+(resultSuccess?1:0);
                    resultTier=cue.number;
                    resultSchool=smithWeapon?.item.weapon?.school??School.Fire;
                    if(!resultSuccess)Burst("Smoke",resultOrigin,5,.164f,.052f,.56f,-.41f,.62f);
                    break;
                case "crush":
                    Shatter(cue.number);
                    if(me.Id==cue.actor)Shake(.395f);
                    break;
                case "coins":
                    issued=Clamp(3+cue.number/87,3,14);
                    break;
                case "purchase":Burst("Star",at,11,.48f,.014f,.51f,-.47f,.31f);break;
                case "ready":Burst("Mist",at+Vector3.up*.22f,4,.06f,.031f,.8f,-.41f,.185f);break;
            }
        }
    }
}
