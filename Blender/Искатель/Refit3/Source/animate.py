from math import sin,cos,pi,hypot,acos,atan2,exp
def limit(v,l=-1,h=1):return min(h,max(l,v))
def bell(t,p,w):return exp(-((t-p)/w)**2)
class Follow:
    """Damped rotational springs integrated at 120 Hz, in radians."""
    def __init__(self):
        self.x={k:0. for k in SPRINGS}
        self.v=self.x.copy()
        self.speed=self.turn=self.previous=0.
        self.time=0
    def step(self,walk,run,phase,up,land,yaw,speed):
        dt=1/120
        self.time+=dt
        accel=limit((speed-self.speed)/20/dt)
        self.speed=speed
        self.turn+=.18*(limit((yaw-self.previous)/dt/3)-self.turn)
        self.previous=yaw
        for name,(freq,damp,bound,amplitude) in SPRINGS.items():
            side=-1 if name.endswith('R') else 1
            gait=sin(phase*2*pi)*side if name.startswith(('Pocket','Strap','Curls')) else sin(phase*4*pi)
            force=walk*(.52+.47*run)*gait+.55*accel-.75*up+land*1.6
            if name in ('Hood','Goggles','CurlsL','CurlsR','Bangs'):force-=self.turn*side
            value=self.x[name]
            vel=self.v[name]+(freq*freq*(amplitude*force-value)-2*freq*damp*self.v[name])*dt
            self.v[name]=vel
            self.x[name]=limit(value+vel*dt,-bound,bound)
    def tick(self,p):
        self.step(p.move,p.run,p.phase,p.vz/6,p.land/.19,p.yaw,p.speed)

def set_face(rig,expr,t):
    b=rig.pose.bones['Face']
    for k in BLENDS:b[k]=float(expr.get(k,0))
    for i,s in SIDES:
        eye=rig.pose.bones['Eye'+s]
        eye.location=(expr.get('LookX',.002*sin(1.7*t)),0,expr.get('LookZ',.0014*cos(t*1.2)))
        eye.rotation_euler=(0,0,0)
    rig.update_tag()

def pose_state(rig,follow,t,step,walk,run,low,air,rise,impact,expr=None):
    pose=rig.pose.bones
    def rot(name,x=0,y=0,z=0):pose[name].rotation_euler=(x,y,z)
    move=walk*(1-air)
    p=step*2*pi
    breath=sin(t*2*pi/3)
    low=low*low*(3-2*low)
    depth=DUCK_DROP*low+.104*impact
    lean=.033+.11*move*(1-.71*low)+.16*run+DUCK_LEAN*low+.15*air+.13*impact
    sprint=run*(1-low)*(1-air)
    lean+=sprint*(RUN_PITCH-.303)
    bob=(.005*breath*(1-walk)-(.071+.019*cos(2*p)+run*.061)*move*(1-low))
    z=.80-depth+bob
    sway=(.013*sin(p)*move+.006*breath*(1-move))
    pose['Hip'].location=(sway,DUCK_SHIFT*low+.042*impact-RUN_FORWARD*sprint,z-.8)
    rot('Hip',0,.031*sin(p)*move,.041*sin(p)*move)
    rot('Chest',lean+.015*breath,-.058*sin(p)*move,-(.15+.07*run)*sin(p)*move+.018*breath)
    rot('Head',-lean*(.85-.305*low)+.01*breath+.08*impact,.022*sin(p)*move,.086*sin(p)*move+.036*sin(t*2*pi/3))
    for i,s in SIDES:
        phase=(step+(0 if i==1 else .5))%1
        contact=.5-.132*run
        flight=min(1.,phase/(1-contact))
        a=cos(pi*flight) if flight<1 else -1+2*(phase-1+contact)/contact
        swing=sin(pi*flight)*move
        dy=(.338+.109*run-.138*low)*a*move-DUCK_SHIFT*low-.22*i*air+RUN_FORWARD*sprint*.48
        lift=(.114+.144*run-.052*low)*swing-.002+.002*move+.0016*low
        dz=max(.05,z-.1-lift-air*(.204+.084*i))
        # At the back of a stride the heel lifts around the toe. Solve again
        # for knee flexion at the displaced ankle while limiting dorsiflexion.
        roll=swing*(.49-.74*flight)+air*(.21+.11*i)
        for iteration in range(6):
            heel=max(0,.226*sin(roll)-.1*(1-cos(roll))-max(0,lift))
            reach=max(.05,dz-heel)
            bend=acos(limit(hypot(dy,reach)/.702,0,1))
            tilt=min(atan2(dy,reach),1.37-bend)
            if tilt+bend-roll<.795 or iteration==5:break
            roll=tilt+bend-.794
        rot('Thigh'+s,tilt-bend,0,-i*(.018+.094*low))
        rot('Shin'+s,2*bend)
        rot('Boot'+s,-tilt-bend+roll,0,.045*i)
        rot('Toe'+s,-.26*swing*(1-flight)-.048*air)
        # Counter-swing is sagittal. Lift from the elbow without a lateral sweep.
        upper=.109-.53*lean-a*.72*move+air*i*.84
        spread=.543+.146*move+.41*air
        flex=.21+.29*move+.38*air
        for amount,(pitch,arc,width,bend_arm),pulse in [(sprint,RUN_ARMS,.16),(low,LOW_ARMS,.085)]:
            upper+=amount*(pitch-lean-arc*a*move-upper)
            spread+=amount*(width-spread)
            flex+=amount*(bend_arm+pulse*a*move-flex)
        pose['Arm'+s].location=(i*(RUN_SHOULDER*sprint+.17*low*(1-low)),0,0)
        rot('Arm'+s,upper,0,-i*spread)
        rot('Sleeve'+s,-flex,i*(.29-.17*low-.18*run+sprint*(-.355+.53*limit((a-.34)/.63,0,1)+.21*limit((-a-.5)/.5,0,1))))
        rot('Hand'+s,.12+.03*sin(p)*i,i*(.18-.125*run),i*(.115-.13*run))
        grip=.14+.25*move+.44*run+.14*low-.13*air+.032*breath
        for j,key in enumerate(DIGITS):
            for ix in range(2 if j==0 else 3):
                rot(key+'.'+s+str(ix),(.008*(j-2.5) if j else -.03) if ix==0 else 0,i*(grip*(.51 if j==0 else .64+j*.055+ix*.2)+ix*.041),0)
    for name,value in follow.x.items():
        direction=-1 if name.endswith('R') else 1
        if name.startswith('Pocket'):rot(name,value*.43,0,direction*value)
        elif name.startswith('Strap'):rot(name,value*.35,value*.22)
        elif name=='Bag':
            raised=limit(-pose['ThighL'].rotation_euler.x-.2,0,1.58)
            rot(name,value*.45-1.024*raised,value*.22,value*.32-.1*raised)
            pose[name].location=(.01*raised,-.023*raised-.016*impact,.035*raised+.015*impact)
        else:rot(name,value,.34*value*direction,.18*value)
    rot('Crown',.07*follow.x['Hood'])
    for k in ('Bag','Breast','PocketL','PocketR'):
        rot('Flap'+k,-abs(follow.x[k])*.67)
    if expr is None:
        blink=bell(t%3,2.4,.061)
        expr={'BlinkL':blink,'BlinkR':blink,'BrowR':.031+.026*breath,'Frown':.25*run,'JawOpen':.15*run+.21*air,'Squint':impact*.39,'CheekL':.22+.1*breath}
    set_face(rig,expr,t)

def facial(t):
    poses=[{},*MOODS.values(),*VISEMES.values(),{'BlinkL':1,'SmileR':1},{'BlinkR':1,'BrowL':1},{}]
    u=t/.54
    j=min(int(u),len(poses)-2)
    a=limit((u-j-.57)/.43,0,1)
    a=a*a*(3-2*a)
    values={k:(1-a)*poses[j].get(k,0)+a*poses[j+1].get(k,0) for k in BLENDS}
    values.update(LookX=.007*sin(t*2),LookZ=.004*cos(t*2))
    return values

def preview_state(mode,t):
    # time in real seconds
    if mode==6:
        if t<6.45:
            def ease(u):
                v=limit(u,0,1)
                return v*v*(3-2*v)
            walk=ease((t-1.42)/.24)*ease((6.41-t)/.33)
            run=ease((t-3.85)/.32)*ease((6.36-t)/.34)
            tm=t-1.5
            return (tm*2.15+.3*max(0,t-4),walk,run,0,0,0,0,0)
        if t<9.5:mode=3;t-=6.45
        elif t<11:mode=4;t-=9.5
        else:mode=0;t-=11
    phase=t*(2.15 if mode==1 else 2.45 if mode==2 else 1.56)
    walk=float(mode in (1,2))
    run=float(mode==2)
    low=air=rise=impact=h=0
    if mode==3:
        low=limit(min(t/.4,(3-t)/.4),0,1)
        walk=limit(min((t-.52)/.28,(2.48-t)/.28),0,1)
    if mode==4:
        u=t-.21
        h=max(0,5.656854*u-8*u*u)
        if u>0 and h>0:
            air=limit(h*3,0,1)
            rise=(5.656854-16*u)/6
        else:h=0
        impact=bell(t,.148,.073)+bell(t,.977,.082)
    return (phase,walk,run,low,air,rise,impact,h)
def bake(rig):
    rig.animation_data_create()
    pose=rig.pose.bones
    for mode,name in enumerate(CLIPS):
        action=bpy.data.actions.new(name)
        action.use_fake_user=True
        rig.animation_data.action=action
        follow=Follow()
        total=[72,45,39,72,36,246,288][mode]
        for j in range(-24,total+1):
            t=j/24
            if mode in (1,2):t=j/total*(4/2.15 if mode==1 else 4/2.45)
            for k in range(5):
                step,walk,run,low,air,rise,impact,h=preview_state(mode,t-(4-k)/120)
                follow.step(walk,run,step,rise,impact if t>.7 else 0,0,walk*(3+3*run))
            if j<0:continue
            pose_state(rig,follow,t,step,walk,run,low,air,rise,impact,facial(t) if mode==5 else None)
            pose['Hip'].location.z+=h
            for b in pose:
                if b.name.startswith(('Pole.','IK.','Brow')) or b.name in ('Face','Tongue','Jaw','Lift'):continue
                b.keyframe_insert('rotation_euler',frame=j+1,group=b.name)
                if b.name in ('EyeL','EyeR','Hip','Bag','ArmL','ArmR'):b.keyframe_insert('location',frame=j+1,group=b.name)
            for k in BLENDS:pose['Face'].keyframe_insert('["'+k+'"]',frame=j+1,group='Face')
    rig.animation_data.action=None
    pose_state(rig,Follow(),0,0,0,0,0,0,0,0)
