using System;
using static System.MathF;

namespace Abyss.Core
{
    public sealed partial class Simulation
    {
        // Keep the drop in the authoritative world until it has physically reached the hand.
        // No client sends a target position, item id, or a request to add an item to a bag.
        public Target BeamAim(PlayerState p)
        {
            if(p==null || !p.Controlled || p.Busy && p.pose!=Pose.Tether || p.Seated || Lift.Locked ||
                p.panel!=Panel.None || p.Bag.carry!=null || p.lockId>=0 || p.grabbedBy>=0 || p.liftHold>0)return null;
            if(p.Held?.kind==Kind.Potion && Recipient(p)!=null)return null;
            V from=p.Eye(rules);
            var focus=new Focus(this,p);
            foreach(var d in Drops)
            {
                if(d.grabber!=0 || d.source==p.Id && d.wait>0 || V.Distance(from,d.p)<=rules.test.beamHand)continue;
                float r=d.item.kind==Kind.Toy?.39f:d.item.Staff?.29f:ItemRadius(d.item)+.105f;
                focus.Test(ActionId.Pickup,d.item.id,d.p,r,max:rules.test.beamRange);
                if(d.item.Staff && d.axis.Sqr>.9f)
                {
                    float span=d.item.weapon.FireStaff?.58f:.51f;
                    for(int i=-1;i<=1;i+=2)
                    {
                        V end=d.p+d.axis*(span*i);
                        if(V.Distance(from,d.p)<=rules.test.beamRange && map.Visible(from,d.p))
                            focus.Test(ActionId.Pickup,d.item.id,end,.215f,max:rules.test.beamRange);
                    }
                }
            }
            if(Away && Raid.toy!=null && V.Distance(from,Plan.toy.WithY(.348f))>rules.test.beamHand)
                focus.Test(ActionId.Toy,Raid.toy.id,Plan.toy.WithY(.348f),.418f,"Pile"+Plan.pile,
                    max:rules.test.beamRange);
            if(!Away)BeamShelves(p,from,ref focus);
            return focus.best;
        }
        public Item BeamItem(Target target)=>target?.key switch {
            ActionId.Pickup=>FindDrop(target.index)?.item,
            ActionId.Toy=>Raid?.toy,ActionId.Meal=>Shop.ready[target.index],
            ActionId.Shelf=>Store.supplies[target.index],ActionId.Charms=>Store.relics[target.index],
            ActionId.TakePress=>state.press.Used?null:Store.press,_=>null
        };
        // Only objects already owned by the party can be detached. The displays for
        // purchases, locked containers and the resurrection machine never enter this query.
        void BeamShelves(PlayerState p,V eye,ref Focus focus)
        {
            bool Available(Item item)
            {
                if(item==null)return false;
                foreach(var q in Players)
                    if(q.pose==Pose.Insert && q.visual?.id==item.id)return false;
                return true;
            }
            void Slots(ref Focus test,Item[] array,ActionId key,string station,float radius)
            {
                for(int i=0;i<array.Length;i++)
                {
                    if(!Available(array[i]))continue;
                    V at=StationPoint(key,i);
                    if(V.Distance(eye,at)<=rules.test.beamHand)continue;
                    test.Test(key,i,at,radius,station,max:rules.test.beamRange,other:key==ActionId.Charms?"Forge":null);
                }
            }
            if(p.p.y>-2)Slots(ref focus,Shop.ready,ActionId.Meal,"Soup",.225f);
            else
            {
                Slots(ref focus,Store.supplies,ActionId.Shelf,"Stores",.246f);
                Slots(ref focus,Store.relics,ActionId.Charms,"Relics",.223f);
                if(!state.press.Used && Available(Store.press))
                {
                    var at=StationPoint(ActionId.TakePress);
                    if(V.Distance(eye,at)>rules.test.beamHand)
                        for(int j=-3;j<=3;j++)
                            focus.Test(ActionId.TakePress,0,at+V.Forward*(j*.36f),.307f,"Large",max:rules.test.beamRange,other:"Bench");
                }
            }
        }
        Drop TakeFromShelf(PlayerState p,Target target,Item item)
        {
            // Start the dynamic collider on the player's side of the solid display case.
            V from=p.Eye(rules),axis=(target.center-from).Unit;
            float distance=map.Ray(from,axis,target.distance,null,null,ItemRadius(item)+.035f);
            if(distance<.19f || target.distance-distance>1.75f)return null;
            switch(target.key)
            {
                case ActionId.Meal:Shop.ready[target.index]=null;break;
                case ActionId.Shelf:Store.supplies[target.index]=null;break;
                case ActionId.Charms:Store.relics[target.index]=null;break;
                case ActionId.TakePress:Store.press=null;state.press=new Machine();break;
                default:return null;
            }
            var d=Scatter(item,from+axis*distance,heading:-Layout.zones[target.zone][3],staticItem:true);
            if(item.Staff)d.ahead=V.Look(d.yaw);
            return d;
        }
        bool StartBeam(PlayerState p)
        {
            var target=BeamAim(p);
            if(target==null)return false;
            if(!p.input.Hold(Buttons.Use))return true;
            p.Begin(Pose.Tether,rules.test.beamHold,BeamItem(target).id);
            p.aimTarget=target.center;
            p.beamDistance=target.distance;
            return true;
        }
        void DropBeam(PlayerState p)
        {
            foreach(var d in Drops)
            {
                if(d.grabber!=p.Id)continue;
                ReleaseBeam(p,d);
                break;
            }
            if(p.pose==Pose.Tether)
            {
                p.Begin(Pose.Idle,0);
                p.itemTime=DrawTime;
            }
        }
        void ReleaseBeam(PlayerState p,Drop d)
        {
            d.grabber=0;d.resting=false;d.quiet=0;
            d.source=p.Id;d.wait=rules.test.dropDelay;
            d.velocity=d.velocity.Limited(4.5f);
            d.spin=(d.spin+V.Cross(V.Up,d.velocity)*.57f+V.Look(p.yaw)*1.31f).Limited(10);
            if(d.item.Special)SpecialDrop(p,d);
            Cue("beamEnd",d.p,p);
            Mark();
        }
        void BeamFrame(PlayerState p)
        {
            var input=p.input;
            if(!input.Hold(Buttons.Use) || !p.Controlled || p.panel!=Panel.None || Lift.Locked || p.grabbedBy>=0 ||
               p.Bag.carry!=null || input.Press(Buttons.Fire|Buttons.Drop|Buttons.Slot1|Buttons.Slot2|Buttons.Slot3|Buttons.Interact))
            {DropBeam(p);return;}
            var cfg=rules.test;
            p.beamDistance=Math.Clamp(p.beamDistance+input.wheel*cfg.beamStep,cfg.beamHand-.14f,cfg.beamRange);
            if(!p.committed)
            {
                if(p.poseTime+.00002f<cfg.beamHold)return;
                var target=BeamAim(p);
                var item=BeamItem(target);
                if(item==null || item.id!=p.poseArg){DropBeam(p);return;}
                Drop loose;
                if(target.key==ActionId.Toy)
                {
                    // The initial toy is recessed in the pile. Clear its rim before applying the spring.
                    var toy=Raid.toy;
                    Raid.toy=null;
                    loose=Scatter(toy,Plan.toy.WithY(.415f)+Plan.ToyLook*.694f,default,null,Plan.ToyLook.Heading);
                }
                else loose=target.key==ActionId.Pickup?FindDrop(p.poseArg):TakeFromShelf(p,target,item);
                if(loose==null || loose.grabber!=0){DropBeam(p);return;}
                RemoveSupport(loose);
                loose.grabber=p.Id;loose.resting=false;loose.quiet=0;
                loose.velocity=loose.velocity.Limited(2.4f);
                loose.spin=loose.spin.Limited(3.2f);
                p.committed=true;
                if(loose.item.Special)SpecialPickup(p,loose.item);
                Cue("beamStart",loose.p,p);
            }
            var drop=FindDrop(p.poseArg);
            if(drop==null || drop.grabber!=p.Id){DropBeam(p);return;}
            V eye=p.Eye(rules);
            float length=V.Distance(eye,drop.p);
            if(length>cfg.beamRange+.66f || !map.Visible(eye,drop.p))
            {DropBeam(p);return;}
            p.aimTarget=drop.p;
            if(length>cfg.beamHand)return;
            // Do the same inventory checks as E, even if the player acquired something during the pull.
            if(!PickUp(p,drop.item.id,true))
            {
                DropBeam(p);
                return;
            }
            drop.grabber=0;
        }

        // Critically damped tracking at the host tick. Geometry and other items still block the drop.
        bool PullDrop(Drop d,float dt)
        {
            if(d.grabber==0)return false;
            var p=state.Player(d.grabber);
            if(p==null){d.grabber=0;return false;}
            if(!p.Controlled || p.pose!=Pose.Tether || p.poseArg!=d.item.id || !p.committed || Lift.Locked)
            {ReleaseBeam(p,d);return false;}
            var eye=p.Eye(rules);
            float radius=ItemRadius(d.item);
            float z=map.Ray(eye,p.Look,p.beamDistance,null,null,radius);
            var goal=eye+p.Look*Max(.25f,z-.012f);
            var speed=((goal-d.p)*14).Limited(rules.test.beamSpeed);
            d.velocity=V.Lerp(d.velocity,speed,1-Exp(-42*dt));
            d.spin=d.spin*Exp(-3.2f*dt)+V.Cross(V.Up,d.velocity)*dt;
            return true;
        }
    }
}
