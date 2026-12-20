using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Abyss.Core;
using Object=UnityEngine.Object;
using Pose=Abyss.Core.Pose;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        sealed class Bay
        {
            public Transform root;
            public Light overhead;
            public float intensity;
            public bool dark;
            public int index;
            public Vector3 middle;
        }
        Bay[] bays;
        readonly List<Mesh> siteMeshes=new List<Mesh>();
        readonly Dictionary<int,Transform> fallen=new Dictionary<int,Transform>();
        int lastRevision;
        Transform idol;
        Light omen;
        FloorPlan floor => app.Sim.Plan;

        partial void MakeFactory(ref IEnumerator build) => build = Fabricate();
        IEnumerator Fabricate()
        {
            var f=floor;
            int n=f.cells.Length;
            bays=new Bay[n+f.links.Length];
            // Only stage objects are rebuilt. The cabin, hands, camera and the progress instrument persist.
            foreach(var group in Architect.Structure(f).GroupBy(p=>p.cell))
            {
                if(!Factory || f.seed!=floor.seed)yield break;
                int index=group.Key;
                var cell=index<n?f.cells[index]:null;
                var link=index<n?null:f.links[index-n];
                var parent=new GameObject(cell!=null?cell.hall+" "+index:"Проход "+(index-n)).transform;
                parent.SetParent(room.transform,false);
                var bay=bays[index]=new Bay{index=index,root=parent,dark=cell?.dark??false,
                    middle=cell!=null?cell.p.U():link.Center(f).U()};
                var paint=cell!=null && (cell.design&1)!=0?"WorkshopB":"Workshop";
                var shell=new HallMesh();
                foreach(var b in group)
                {
                    if(b.style<=BuildPart.Beam)
                    {
                        string surface=b.style==BuildPart.Floor?"Warehouse":b.style==BuildPart.Roof?"Ceiling":paint;
                        shell.Box(surface,b.c,b.size,b.angle);
                        if(b.style==BuildPart.Wall)
                        {
                            var at=b.Bottom-V.Look(b.angle)*(b.size.z*.5f);
                            shell.Box("Rafter",at+V.Up*.183f,new V(b.size.x,.366f,.1f),b.angle,.76f);
                            shell.Box("Rust",at+V.Up*.381f,new V(b.size.x,.065f,.138f),b.angle,.76f);
                            shell.Box("Oxide",at+V.Up*(b.size.y-.446f),new V(b.size.x,.23f,.16f),b.angle,.76f);
                        }
                    }
                    else Furnish(b,parent);
                }
                if(cell!=null)Hang(cell,bay,shell);
                else Tunnel(link,bay,shell);
                siteMeshes.Add(shell.Finish(art,parent));
                AssembleBay(bay);
                Progress=.1f+.77f*(index+1)/bays.Length;
                if(index<n || index%3==1)yield return null;
            }
            lastRevision=f.revision;
            idol=art.Place("Toy"+f.beast,room.transform,f.toy.WithY(0).U(),f.ToyLook.Heading).transform;
            omen=Lamp(room.transform,f.toy.U(),"ff1d15",.71f,2.25f);
            IntroduceCast();
        }
        partial void AssembleBay(Bay bay);
        partial void IntroduceCast();
        void Furnish(Block b,Transform parent)
        {
            if(b.style==BuildPart.Collapse){AddRubble(b.cell-floor.cells.Length);return;}
            string key=b.style.ToString();
            float yaw=180+b.angle;
            V pos=b.Bottom;
            switch(b.style)
            {
                case BuildPart.Arch:key="Archway";pos=b.c;break;
                case BuildPart.Pile:
                    int k=b.angle/90;
                    int species=k==floor.pile?floor.beast:(floor.beast+1+((k+4-floor.pile)&1))%3;
                    key="Pile"+species;
                    yaw=(floor.Stacks.p-pos).Heading;
                    break;
                case BuildPart.Ramp:key="IronSteps";break;
                case BuildPart.Balcony:key="UpperDeck";break;
            }
            var go=art.Place(key,parent,pos.U(),yaw);
            if(b.style==BuildPart.Arcade || b.style==BuildPart.Stand)modules[key]=go;
            if(b.style==BuildPart.Arch || b.style==BuildPart.Balcony || b.style==BuildPart.Ramp)return;
            Contact(parent,pos.U(),b.size.x*.792f,b.size.z*.814f).rotation=Quaternion.Euler(0,b.angle,0);
            if(b.style==BuildPart.Arcade)
                lights.Add(Lamp(parent,(pos-V.Look(b.angle)*.887f+V.Up*1.72f).U(),"77ffcd",1.17f,2.84f));
            if(b.style==BuildPart.Boiler)
                lights.Add(Lamp(parent,(pos-V.Look(b.angle)*1.138f+V.Up*.72f).U(),"ff6532",1.72f,2.14f));
            if(b.style==BuildPart.Sewing || b.style==BuildPart.Belt)
                lights.Add(Lamp(parent,(pos-V.Look(b.angle)*.482f+V.Up*2.176f).U(),"ffaf5d",2.872f,3.682f));
        }

        void Hang(Cell c,Bay bay,HallMesh shell)
        {
            var parent=bay.root;
            bool hall=c.index==floor.chamber,entry=c.index==floor.entrance;
            float top=hall?floor.height+1.6f:floor.height;
            void Bracket(int s,float dx,float h,float intensity)
            {
                var socket=c.Rim(s,dx,h,.07f);
                art.Place("WorkshopLight",parent,socket.U(),s*90+180);
                lights.Add(Lamp(parent,(socket-V.Look(s*90)*.585f-V.Up*.174f).U(),"ff983e",intensity,5.47f));
            }
            void Mural(int s,float dx,float y,int step,float size)
            {
                var panel=art.Place("Chalk"+floor.beast+"Step"+step,parent,c.Rim(s,dx,y,.086f).U(),s*90+180);
                panel.transform.localScale=Vector3.one*size;
            }
            for(int s=0;s<4;s++)
            {
                bool opening=c.Has(s),isLift=entry && s==0;
                float span=c.Across(s);
                if(c.hall==Hall.Boiler || c.hall==Hall.Workshop && s%2==c.design%2 || hall && s==floor.frame)
                {
                    float height=hall?5.87f:5.46f;
                    shell.Box("Rust",c.Rim(s,0,height,.207f),new V(span*2f,.246f,.266f),s*90,.75f);
                    shell.Box("Patina",c.Rim(s,0,height+.281f,.192f),new V(span*2f,.113f,.171f),s*90,.75f);
                    for(int i=-2;i<=2;i++)
                    {
                        float x=span*.365f*i;
                        shell.Box("Glaze",c.Rim(s,x,height,.206f),new V(.084f,.317f,.326f),s*90,.75f);
                        shell.Box("Rafter",c.Rim(s,x-.092f,height+.117f,.176f),new V(.087f,.641f,.407f),s*90,.67f);
                    }
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    float x=span-.42f;
                    var post=art.Place("Girder",parent,c.Rim(s,sign*x,0,.227f).U(),s*90+180);
                    post.transform.localScale=new Vector3(1,top/6.7f,1);
                    if((opening||hall||isLift) && span>7.45f && !(entry && s==2))
                    {
                        float near=Max(2.84f,span*.39f);
                        var second=art.Place("Girder",parent,c.Rim(s,near*sign,0,.189f).U(),s*90+180);
                        second.transform.localScale=post.transform.localScale;
                    }
                }
                if(opening)
                {
                    lights.Add(Lamp(parent,c.Rim(s,0,2.992f,-.21f).U(),"16ebff",2.63f,4.14f));
                    if(!c.dark || (s+c.design)%3!=0)Bracket(s,0,4.56f,4.9f);
                }
                else if(isLift)
                {
                    Bracket(s,3.8f,3.72f,8.2f);Bracket(s,-3.8f,3.72f,8.2f);
                }
                else if(!c.dark || ((s+c.design)&1)==1)
                    Bracket(s,0,hall?5.31f:4.887f,8.05f);
                if(c.hall==Hall.Gallery && c.ClosedSide(c.design)==s)
                {
                    Bracket(s,3.94f,5.127f,5.2f);
                    art.Place("Crates",parent,c.Rim(s,5.56f,Architect.DeckHeight,1.97f).U(),s*90+180)
                        .transform.localScale=Vector3.one*.647f;
                }
            }
            // Cross-members, blue glazing and links carrying the caged lamps.
            foreach(int s in new[]{0,1})
            {
                int count=hall?2:1;
                for(int j=-count;j<=count;j++)
                {
                    var truss=art.Place("Truss",parent,c.Local(s,0,top-.963f,j*c.Side(s)/(count+.23f)).U(),s*90+180);
                    truss.transform.localScale=new Vector3(c.Across(s)/6f,1,1);
                }
            }
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
            {
                V center=c.p+new V(x*c.w*.426f,0,z*c.d*.423f);
                art.Place("Window",parent,(center+V.Up*(top-.059f)).U(),180);
                if(hall)
                {
                    Pendulum(parent,shell,center,5.38f,top,9.12f);
                    art.Place("Window",parent,(c.p+new V(x*c.w*.731f,top-.059f,z*c.d*.719f)).U(),90);
                }
                else if(c.hall==Hall.Toys)
                    lights.Add(Lamp(parent,(center*1.34f-c.p*.34f+V.Up*3.48f).U(),"ff9a4f",5.21f,6f));
            }
            bay.intensity=hall?21.57f:c.dark?4.1f:17.24f;
            bay.overhead=Pendulum(parent,shell,c.p,hall?5.75f:4.49f,top,bay.intensity);
            bay.overhead.name="Workshop";
            if(entry)
            {
                bool door=c.Has(2);
                float dx=door?4.537f:0;
                float scale=door?1.073f:1.381f;
                Mural(2,dx,door?3.59f:3.568f,1,scale);
                Mural(2,dx,door?1.792f:1.46f,2,scale);
                if(door)Bracket(2,dx,4.984f,6.91f);
            }
            if(c.hall==Hall.Toys)
            {
                int s=floor.pile<2?0:2;
                float x=(floor.pile==0 || floor.pile==2?-1:1)*5.39f;
                Mural(s,x,3.352f,1,1.027f);
                Bracket(s,x,4.74f,5.65f);
            }
            if(hall)
            {
                Mural(floor.frame,0,3.39f,2,1.671f);
                lights.Add(Lamp(parent,(floor.pedestal+V.Up*2.7f).U(),"ff8731",6.39f,5.32f));
            }
        }
        Light Pendulum(Transform parent,HallMesh shell,V at,float height,float top,float power)
        {
            var lamp=at+V.Up*height;
            float difference=top-.94f-height;
            if(difference>.32f)
                shell.Box("Rafter",lamp+V.Up*((difference+.304f)*.5f),new V(.057f,difference-.29f,.057f));
            art.Place("WorkshopLamp",parent,lamp.U(),180);
            Light l=Lamp(parent,(lamp-V.Up*.435f).U(),"ff9b48",power,9.327f);
            lights.Add(l);
            return l;
        }
        void Tunnel(Link l,Bay bay,HallMesh shell)
        {
            V center=l.Center(floor);
            int angle=l.side*90;
            float len=l.Length(floor);
            for(int j=-1;j<=1;j+=2)
            {
                shell.Box("Rust",center+new V(.5f*j*(floor.width-.188f),3.36f,0).Turn(angle),
                    new V(.226f,.26f,len),angle,.75f);
                shell.Box("Patina",center+new V(.5f*j*(floor.width-.54f),3.543f,0).Turn(angle),
                    new V(.128f,.147f,len),angle,.75f);
            }
            int frames=len<6?1:2;
            for(int i=0;i<frames;i++)
            {
                float offset=(i-(frames-1)*.5f)*len*.42f;
                V here=center+V.Look(angle)*offset;
                shell.Box("Rafter",here+V.Up*3.545f,new V(floor.width,.206f,.177f),angle,.75f);
                for(int j=-1;j<=1;j+=2)
                    shell.Box("Oxide",here+new V(j*floor.width*.5f,1.783f,0).Turn(angle),
                        new V(.283f,3.566f,.243f),angle,.75f);
            }
            bay.overhead=Lamp(bay.root,(center+V.Up*2.927f).U(),"20dfff",bay.intensity=2.3f,5.834f);
            lights.Add(bay.overhead);
            shell.Box("Neon",center+V.Up*3.437f,new V(1.05f,.065f,.124f),angle);
        }

        void AddRubble(int i)
        {
            if(fallen.ContainsKey(i))return;
            var l=floor.links[i];
            fallen[i]=art.Place("Rubble",room.transform,l.Center(floor).U(),180+l.side*90).transform;
        }
        void ToySmoke(Vector3 where,float dt,float scale=1)
        {
            if(Chance(13+app.Config.particles*6,dt))
            {
                Vector3 p=where+Scatter(.266f*scale);
                sparks.Add("Hex",p,Scatter(.174f*scale)+Vector3.up*.348f*scale,.012f*scale,
                    Random(.57f,.97f),-.45f*scale,.75f);
            }
        }

        partial void UpdateFactory(float dt)
        {
            if(!Factory || bays==null)return;
            var raid=app.Sim.Raid;
            if(lastRevision!=floor.revision)
            {
                lastRevision=floor.revision;
                for(int j=0;j<floor.links.Length;j++)if(floor.links[j].blocked)AddRubble(j);
            }
            float t=(app.Sim.Now-raid.placed)*rules.Dt;
            bool original=raid.toy!=null;
            bool visible=original || raid.powered && t>=app.Sim.Seconds("insert")*.87f && (raid.boss==0 || t<Rise);
            if(idol.gameObject.activeSelf!=visible)idol.gameObject.SetActive(visible);
            if(visible)
            {
                Vector3 pivot=original?floor.toy.WithY(0).U():floor.pedestal.U()+Vector3.up*1.232f;
                float yaw=original?floor.ToyLook.Heading:floor.frame*90+180;
                idol.SetPositionAndRotation(pivot,Quaternion.Euler(0,yaw,0));
                ToySmoke(pivot+Vector3.up*.31f,dt);
                omen.transform.position=pivot+Vector3.up*.41f+idol.forward*.254f;
            }
            else if(raid.carrier!=0 && world.Player(raid.carrier) is PlayerState runner)
                omen.transform.position=runner.p.U()+Vector3.up*1.26f+runner.Look.U()*.4f;
            else foreach(var d in world.loose)if(d.item.kind==Kind.Toy)omen.transform.position=d.p.U();
            omen.intensity=!visible && raid.powered?0:.617f+.186f*Sin(elapsed*5.72f);
            foreach(var pair in fallen)
            {
                var at=floor.links[pair.Key].Center(floor).U();
                pair.Value.position=at+Vector3.up*(3.53f*(1-Clamp01(t*t*4.9f)));
                if(t<1.38f && Chance(69,dt))
                    sparks.Add("Smoke",at+Scatter(1.37f)+Vector3.up*.783f,Scatter(1.073f),.296f,.73f,.11f,1.89f);
            }
            foreach(var bay in bays)if(bay.dark && bay.overhead)
            {
                float x=elapsed+bay.index*3.174f;
                bay.overhead.intensity=bay.intensity*(.945f+.078f*Sin(x*3.54f))*
                    (!app.Config.reduceFlash && Repeat(x,18.43f)<.42f?.58f+.4f*Cos(x*17):1);
            }
            if(Chance(6*app.Config.particles,dt))
            {
                var p=eye.transform.position+eye.transform.forward*Random(1.91f,5.43f)+Scatter(2.171f);
                sparks.Add("Mist",p,Scatter(.051f)+Vector3.down*.14f,.011f,2.75f,0);
            }
            if(raid.powered && t<2.74f && Chance(92,dt))
            {
                var drop=eye.transform.position+eye.transform.forward*3.411f+Scatter(2.78f);
                sparks.Add("Smoke",drop,Vector3.down*1.12f,.067f,1.65f,.73f,1.192f);
                sparks.Add("Rust",drop+Vector3.up,Vector3.down*1.62f,.034f,1.13f,5.51f);
            }
            Visibility();
            FactoryFrame(dt);
        }
        partial void FactoryFrame(float dt);
        partial void FieldEffect(Pulse cue)
        {
            switch(cue.name)
            {
                case "landLift":Shake(.824f);break;
                case "gate":Shake(.135f);break;
                case "wakeLift":Burst("Neon",layout.LiftButton.U(),26,1.54f,.03f,.63f,6,1.17f);break;
                case "power":Shake(.286f);Burst("Hex",cue.origin.U(),40,2.63f,.04f,1.23f,-.6f,.68f);break;
                case "hunt":Burst("Hex",cue.origin.U()+Vector3.up,17,.62f,.026f,.83f,1.24f,.77f);break;
                case "rubble":
                    if(V.Distance(cue.origin,me.p)<13) Shake(.428f);
                    break;
            }
            FieldResponse(cue);
        }
        partial void FieldResponse(Pulse cue);
        partial void ClearAreaEffects()
        {
            foreach(var mesh in siteMeshes)if(mesh)Object.Destroy(mesh);
            siteMeshes.Clear();fallen.Clear();bays=null;omen=null;idol=null;
            lastView=0;shadowFocus=null;
            ClearPassage();
            ResetCast();
        }
        partial void ClearPassage();
        partial void ResetCast();
    }
}
