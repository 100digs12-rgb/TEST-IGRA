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
        readonly Lettering[] tags=new Lettering[15],figures=new Lettering[4];
        readonly int[] priceShown=new int[15];
        readonly Lettering[] odds=new Lettering[4];
        readonly List<V> focusItems=new List<V>();
        readonly List<string> focusZones=new List<string>();
        ItemView cooking,smithWeapon;
        GameObject radio,radioStand,sealOnBench;
        Light chestLamp,wardrobeGlow,heat;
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
                figures[j]=Tag("Large",.569f+j*.072f,-.69f,.212f,.066f,.108f);
                bool title=j%2==0;
                odds[j]=Tag("Forge",title?1.267f:2.069f,.252f,j<2?2.335f:2.035f,title?1.104f:.445f,
                    title?.17f:.203f,0,title?TextAnchor.MiddleLeft:TextAnchor.MiddleRight);
            }
            hammer=modules["Forge"].Part("Forge.Hammer");
            if(art.Contains("Seal"))sealOnBench=art.Place("Seal",room.transform,Vector3.zero,180);
            heat=Lamp(room.transform,layout.At("Forge",.811f,-.163f,1.895f).U(),"ff9736",0,2.4f);
            chestLamp=Lamp(room.transform,layout.At("Chest",0,-.116f,1.011f).U(),"4bfff8",0,2.8f);
            wardrobeGlow=Lamp(room.transform,layout.At("Closet",0,-.782f,1.591f).U(),"b047ff",0,2.79f);
            LivingCloset();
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
                if(!placing)
                {
                    float flat=world.press.Used?HoldPose.Ease(world.press.time,1.853f,2):0;
                    V foot=layout.At("Large",-.516f,-.048f,.561f-.101f*flat);
                    var piece=Put(staff,foot,"Large",LieFlat(Angle("Large")));
                    piece.T.localScale=new Vector3(1-.92f*flat,1,1);
                    if(flat<.87f)FocusAt(piece.T.TransformPoint(0,.61f,0).Sim(),"Large");
                }
            }
            obsolete.Clear();
            foreach(var pair in arranged)if(!visibleProducts.Contains(pair.Key))obsolete.Add(pair.Key);
            foreach(var key in obsolete){arranged[key].Remove();arranged.Remove(key);}
        }
        static V Blend(V a,V b,float t,float first,float last)=>V.Lerp(a,b,HoldPose.Ease(t,first,last));
        V Preparation(float t,int i,int count,int slot)
        {
            V bowl=layout.At("Soup",layout.soup_x[i],layout.bowl_rows_y[2],1.022f+count*layout.radii[i]*.724f);
            V to=layout.Delivered(slot);
            float x=layout.soup_x[i]+.30f;
            if(t<.784f)return bowl;
            V lift=layout.At("Chef",x,-.801f,1.47f);
            V ready=layout.At("Chef",-1.693f,-.855f,1.479f);
            V pot=layout.At("Chef",-1.693f,-.981f,1.084f);
            V toss=layout.At("Chef",x,-.758f,1.476f);
            V release=layout.At("Chef",x,Max(-.959f,layout.bowl_rows_y[slot/3]-1.19f),1.428f);
            if(t<1.05f)return Blend(bowl,lift,t,.784f,1.05f);
            if(t<1.69f)return Blend(lift,ready,t,1.05f,1.69f);
            if(t<1.978f)return Blend(ready,pot,t,1.69f,1.978f);
            if(t<2.372f)return Blend(pot,ready,t,2.195f,2.372f);
            if(t<2.84f)return Blend(ready,toss,t,2.372f,2.84f);
            var velocity=(to-release)/.302f+V.Up*(4.905f*.302f);
            if(t<3)
            {
                float a=(t-2.84f)/.16f;
                return Blend(toss,release,t,2.84f,3)+velocity*(.16f*a*a*(a-1));
            }
            float d=Min(t-3,.302f);
            return release+velocity*d-V.Up*(4.905f*d*d);
        }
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
                cooking.Fill(HoldPose.Ease(t,1.991f,2.194f),Vector3.up);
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
            if(Chance(8,dt))sparks.Add("Mist",layout.At("Pot",Random(-.28f,.28f),Random(-.28f,.28f),1.036f).U(),
                new Vector3(.026f,.284f,.043f),.027f,.74f,-.31f);
        }
        void Cabinets(float dt)
        {
            float open=world.chestOpen;
            if(open>0 || chestPlayed)
            {
                art.Pose(modules["Chest"],"Chest_Open",open*.83333f);
                chestPlayed=open>0;
                chestLamp.intensity=open*4;
                if(open>.38f && Chance(13,dt))
                    sparks.Add("Phantom",layout.At("Chest",Random(-.96f,.96f),Random(-.36f,.42f),.821f).U(),
                        Vector3.up*.435f,.018f,.635f,-.496f);
            }
            var p=world.Player(world.cabinet);
            bool playing=p?.pose==Pose.Dress;
            if(playing || closetPlayed)
            {
                float t=playing?p.poseTime:0;
                art.Pose(modules["Closet"],"Closet_Change",t);
                wardrobeGlow.intensity=HoldPose.Arch(t,.26f,.664f,2.4f,2.89f)*5;
                if(wardrobeGlow.intensity>.5f && Chance(39,dt))
                {
                    float a=Random(-PI,PI);
                    var center=layout.At("Closet",Sin(a)*.554f,-.654f,1.39f+.75f*Cos(a));
                    sparks.Add(effects.Roll(3)>0?"Rim2":"Star",center.U(),new Vector3(Cos(a),-Sin(a),t<1.53f?.49f:-.57f),
                        Random(.01f,.032f),.445f,.26f);
                }
                closetPlayed=playing;
            }
        }
        void Recycling()
        {
            var job=world.press;
            float age=job.time;
            bool filled=Inventory.press!=null;
            art.Pose(modules["Large"],job.Used?"Large_Press":"Large_Reels",job.Used||filled?age:0);
            for(int j=0;j<4;j++)
            {
                string number="–";
                if(filled || job.Used)
                {
                    int digit=job.quote/(j==3?1:j==2?10:j==1?100:1000)%10;
                    if(!job.Used && age<.347f+.064f*j)digit=(j+FloorToInt(age*39))%10;
                    number=digit.ToString();
                }
                figures[j].Set(number,Ink.honey);
            }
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
            var job=world.smith;
            float t=job.time;
            bool seal=job.Used && t<rules.player.events_s.@break;
            if(sealOnBench && sealOnBench.activeSelf!=seal)sealOnBench.SetActive(seal);
            if(seal && sealOnBench)
            {
                float a=HoldPose.Ease(t,0,.51f);
                sealOnBench.transform.position=layout.At("Forge",Lerp(.04f,-.95f,a),-.14f,1.285f+.295f*Sin(a*PI)).U();
                sealOnBench.transform.rotation=Quaternion.Euler(12,180+t*475,0);
            }
            metalFlash=Max(0,metalFlash-4*dt);
            heat.intensity=metalFlash*(app.Config.reduceFlash?1.18f:3.26f);
            if(smithWeapon!=null && smithWeapon.item.id!=job.weaponId)
            {smithWeapon.Remove();smithWeapon=null;}
            art.Pose(modules["Forge"],"Forge_Upgrade",t);
            if(!job.Used)return;
            var user=world.Run.records.Find(r=>r.id==job.operatorId);
            var item=app.Sim.InBag(user,job.weaponId);if(item==null)return;
            if(smithWeapon==null)smithWeapon=Item(item,room.transform);
            V start=layout.At("Forge",-.16f,-.811f,1.204f),bath=layout.At("Forge",-1.553f,-.07f,.987f),
                centre=layout.At("Forge",.301f,-.007f,1.614f);
            V a0=t<1.258f?Blend(start,bath,t,.41f,1.233f):Blend(bath,centre,t,1.516f,2.253f);
            a0.y+=.367f*(t<1.258f?Sin(PI*HoldPose.Ease(t,.41f,1.233f)):Sin(PI*HoldPose.Ease(t,1.516f,2.253f)));
            smithWeapon.T.SetPositionAndRotation(a0.U(),LieFlat(Quaternion.identity));
            smithWeapon.T.localScale=Vector3.one*HoldPose.Ease(t,.1f,.45f);
            if(t>.24f)FocusAt(smithWeapon.T.TransformPoint(0,.61f,0).Sim(),"Forge");
            if(t>.75f && t<3.86f && Chance(27,dt))
                sparks.Add("Rim"+item.weapon.rarity,smithWeapon.T.position+new Vector3(Random(.02f,1.013f),.061f,Random(-.081f,.081f)),
                    new Vector3(.026f,.456f,.013f),Random(.013f,.026f),.524f,-.24f);
        }
        partial void UpdateHome(float dt)
        {
            focusItems.Clear();focusZones.Clear();
            Larder();StockRoom();Kitchen(dt);Cabinets(dt);Blacksmith(dt);Recycling();
            OperateOtherStations(dt);
        }
        void HomeEffect(Pulse cue)
        {
            if(Factory || Title)return;
            var at=cue.origin.U();
            switch(cue.name)
            {
                case "seal":
                    Burst("Rim2",layout.At("Forge",-.96f,0,1.21f).U(),23,.77f,.034f,.633f,5,1.2f);
                    Burst("Hot",layout.At("Forge",-.96f,0,1.14f).U(),21,1,.022f,.62f,4.7f,1.29f);break;
                case "hammer":
                    metalFlash=1;
                    Burst("Hot",layout.At("Forge",.852f,0,1.668f).U(),27,1.374f,.021f,.43f,5,1.3f);
                    if(me.Id==cue.actor)Shake(.669f);break;
                case "upgradeStaff":
                    Burst("Rim"+cue.number,at+Vector3.up*.32f,58,.921f,.032f,.87f,.82f,.921f);break;
                case "steady":
                    Burst("Smoke",at+Vector3.up*.32f,9,.29f,.07f,.85f,-.4f,.42f);break;
                case "crush":
                    Burst("Rim"+cue.number,at,21,.7f,.023f,.53f,4,1);
                    Burst("Glow",at,18,.75f,.036f,.48f,3.8f,.41f);
                    if(me.Id==cue.actor)Shake(.875f);
                    break;
                case "coins":
                    for(int i=0;i<Min(13,2+cue.number/28);i++)
                        ThrowShell("coin0",cue.origin,new V(Random(.14f,.74f),Random(.43f,1.17f),Random(-.235f,.235f)),Random(.296f,.484f),.019f,false,false);
                    break;
                case "purchase":Burst("Star",at,11,.48f,.014f,.51f,-.47f,.31f);break;
                case "ready":Burst("Mist",at+Vector3.up*.22f,4,.06f,.031f,.8f,-.41f,.185f);break;
            }
        }
    }
}
