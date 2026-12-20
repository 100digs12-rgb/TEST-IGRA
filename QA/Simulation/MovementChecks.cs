using System;
using Abyss.Core;
using System.Linq;

internal static partial class Probe
{
    static Simulation Fresh(int seed=1209,int limit=10)
    {
        var sim=new Simulation(rules);
        sim.New("Ночная смена",limit,seed,new Profile{id="guest0"});
        return sim;
    }
    static void Walk(Simulation s,V goal,int fps=60, float timeout=10)
    {
        var p=s.Players[0];
        for(int i=0;i<timeout*fps;i++)
        {
            V delta=(goal-p.p).Flat;
            if(delta.Length<.085f)return;
            s.Command(p.Id,new Intent{yaw=delta.Heading,forward=1});
            s.Advance(1.0/fps);
        }
        throw new Exception($"Walk blocked {p.p} -> {goal}");
    }
    static void Movement()
    {
        TestCameraSweep();
        Doorway();
        foreach(int fps in new[]{30,60,120})
        {
            var s=Fresh();var p=s.Players[0];
            float height=0;
            s.Command(p.Id,new Intent{forward=1,down=Buttons.Jump});
            for(int i=0;i<fps;i++) { s.Advance(1.0/fps);height=Math.Max(height,p.p.y); }
            Check(Math.Abs(p.p.z+.08f)<.002f && Math.Abs(height-1)<.003f && p.grounded && p.record.stamina==90,"jump");
            foreach(var target in new[]{new V(-8.48f,0,-2.5f),new V(-8.48f,0,-5.4f),new V(-1.65f,0,-5.4f),new V(-1.65f,0,-1.4f),new V(0,0,8.4f)}) Walk(s,target,fps);
            Check(s.Layout.InRange(p.p),"range");
            foreach(var target in new[]{new V(-1.65f,0,-1.4f),new V(-1.65f,0,-5.4f),new V(-8.48f,0,-5.4f),new V(-8.48f,0,-2.5f),new V(1.25f,0,-2.5f),new V(1.25f,0,8.6f)}) Walk(s,target,fps);
            Check(s.Layout.InCabin(p.p) && p.record.hp==100,"return");
            s.Command(p.Id,new Intent{forward=1,held=Buttons.Run});
            s.Advance(10);
            Check(p.exhausted && p.record.stamina==0 && p.p.z<10.7f,"exhaustion");
            s.Command(p.Id,new Intent());
            s.Advance(4.05);
            Check(!p.exhausted && Math.Abs(p.record.stamina-10.25)<.09f,"recovery "+p.record.stamina);
            var view=new CameraSwitch();
            view.Press(0);view.Release(.29);view.Update(.54);
            Check(view.value==-1 && view.back,"camera tap");
            view.Press(1);view.Update(1.55);
            Check(view.front && view.value==1,"camera front");
            view.Action(1.56);view.Release(1.8);view.Update(1.9);
            Check(!view.front && view.back && view.value==-1,"camera action");
            view.Press(2);view.Release(2.3);view.Update(2.7);
            Check(view.value==-1 && view.back,"camera threshold");
        }
    }
    static void Doorway()
    {
        var s=RaidGame(654,1,1);
        s.state.enemies.Clear();
        var p=s.Players[0];
        var mid=s.Plan.Start.p;
        // Same 3.40 m opening and 0.38 m wall thickness as the exit of a workshop.
        foreach(int side in new[]{-1,1})
            s.map.Add("DoorJamb",mid+V.Up*1.52f+side*V.Right*2.7f,new V(2,3.04f,.38f));
        foreach(int hz in new[]{30,60,120})
        foreach(int side in new[]{-1,1})
        foreach(bool sprint in new[]{false,true})
        {
            foreach(float offset in new[]{.342f,.255f,0,-.55f})
            {
                var begin=mid+side*V.Right*(1.7f-offset)-V.Forward*1.42f;
                p.Warp(begin,0);p.record.stamina=100;
                var command=new Intent{forward=1,held=sprint?Buttons.Run:0};
                for(int i=0;i<hz;i++)
                {
                    var old=p.p;
                    s.Command(p.Id,command);s.Advance(1d/hz);
                    Check(!s.map.Blocked(p.p,s.Height(p),s.Radius),"clear capsule");
                    Check(V.Planar(old,p.p)<=(sprint?6:3)/(float)hz+.00013f,"no wall boost");
                }
                float moved=p.p.z-mid.z;
                if(offset>0)
                    Check(moved>.89f,$"slide past jamb {hz}Hz {side} sprint={sprint} offset={offset} stuck at {p.p}");
                else
                    Check(moved<-.545f && Math.Abs(p.p.x-begin.x)<.001f,"flat wall stops player");
            }
        }
        Console.WriteLine("Factory door shoulders, both edges, walking, sprint and straight wall OK");
    }

    static void TestCameraSweep()
    {
        foreach(bool back in new[]{true,false})
        foreach(int fps in new[]{30,60,120})
        foreach(double held in new[]{.29,.3,.4,.55,.72})
        {
            var cam=new CameraSwitch();
            cam.Reset(back);cam.Press(1);
            for(int i=1;i<fps*held;i++)
            {
                double dt=(double)i/fps;
                cam.Update(1+dt);
                Check(cam.front==(dt>=.3) && cam.orbit>=0 && cam.orbit<=1,"Порог удержания");
                if(back) Check(cam.distance==1,"Орбита без перехода сквозь голову");
            }
            cam.Update(1+held);
            var angle=cam.orbit;
            cam.Release(1+held);
            Check(angle==cam.orbit && cam.back==(held<.3?!back:back),"Освобождение V без скачка");
            if(held>=.55)Check(angle==1,"Поворот к лицу");
            if(held==.4)Check(angle>0 && angle<1,"Промежуточный вид");
            cam.Update(1+held+.25);
            Check(cam.distance==(cam.back?1:0) && cam.orbit==0,"Возврат к базовому ракурсу");
        }
        var space=Fresh().map;
        var cabin=rules.layout.Cabin;
        Check(space.CameraDistance(cabin+V.Up*1.72f,V.Up,3.05f,.19f)<1.07f,"Плафон над кабиной");
        var panel=rules.layout.At("Lift",0,.43f,2.597f);
        Check(space.CameraDistance(panel+V.Forward*2,-V.Forward,3.05f,.19f)<1.72f,"Козырёк циферблата");
        var lamp=rules.layout.At("Lift",1.074f,3.869f,2.23f);
        Check(space.CameraDistance(lamp-V.Forward*2,V.Forward,3.05f,.19f)<1.7f,"Бра");
        var stair=rules.layout.stairs;
        for(int i=0;i<16;i++)
        {
            var pos=new V(stair.top[0]+(i+.5f)*stair.run[0]/16,0,stair.top[1]);
            var eye=pos.WithY(space.Terrain(pos)+1.55f);
            float distance=space.CameraDistance(eye,-V.Up,3.05f,.19f);
            Check(distance<1.37f && distance>1.02f,"Наклонный марш "+i+" > "+distance);
        }
    }
    static partial void Tests(string[] args)
    {
        Movement();
        MoreTests(args);
    }
    static partial void MoreTests(string[] args);
}
