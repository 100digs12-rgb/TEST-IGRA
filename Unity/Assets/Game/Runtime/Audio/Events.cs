using System;
using UnityEngine;
using Abyss.Core;

namespace Abyss
{
    internal sealed partial class Orchestra
    {
        static readonly string[] shots={"torch","ice","toxin","fury","bloom"};
        public void Play(Pulse cue)
        {
            string key=cue.name;
            if(string.IsNullOrEmpty(key))return;
            int actor=cue.actor;
            bool self=actor==0 || actor==app.LocalId;
            V spot=cue.origin;
            float intensity=cue.strength;
            void At(string name,float loud=1,float range=12,float pitch=1,float delay=0,float duration=0,float gap=.033f)
                =>One(name,spot,loud,range,pitch,actor,delay,duration,gap:gap);
            void Here(string name,float gain=1,float pitch=1,float delay=0)
            {
                if(self)One(name,spot,gain,0,pitch,actor,delay,channel:Bus.Interface);
            }
            switch(key)
            {
                case "relief":case "dieStrike":case "shuttle":case "beltJam":case "pawl":
                    One(key,spot,intensity,key=="dieStrike"?11.35f:8.61f,1,channel:Bus.Room,gap:key=="shuttle"?.116f:.28f);break;
                case "beamStart":At("halo",.41f,9,1.42f);break;
                case "beamEnd":At("switch",.36f,8,.75f);break;
                case "flameRaise":case "flameStart":case "fireCharge":case "fireCast":case "fireImpact":
                    FireCue(cue);break;
                case "hover":Here(key);break;
                case "click":Here("select");break;
                case "refuse":case "menu":case "full":case "purchase":Here(key);break;
                case "stepStone":case "stepWood":At(key,intensity,self?8:13,1,0,0,.063f);break;
                case "jump":At("hop",.75f);break;
                case "land":At(app.Sim?.Away==true || spot.y<-1?"stepStone":"stepWood",1.01f,12,.741f);At("thud",.36f,9,1.43f);break;
                case "sit":case "stand":At("seat",.89f,8,key=="sit"?.87f:1.04f,.107f);break;
                case "emote":
                    At(cue.number switch{1=>"chuckle",2=>"yawn",3=>"chef",_=>"rustle"},.66f,10,.913f);
                    break;
                case "yawn":At("yawn",intensity);break;
                case "hurt":At("pain",.86f);break;
                case "knockdown":At("thud",1.1f,14);break;
                case "death":At("faint",.92f,19);break;
                case "heal":At("bloom",.48f,11,1.25f);break;
                case "soul":At("halo",.747f,14,1.38f);break;
                case "equip":At("switch",.499f,5,1.19f);break;
                case "pickup":At("pickup",.91f,8);break;
                case "toss":At("swing",.904f,9,.93f);break;
                case "fallItem":At("land_item",1,9,cue.number==(int)Kind.Staff?.896f:1.123f);break;
                case "store":At("place",1,8,1,.072f);break;
                case "uncork":At("rustle",.32f,7);break;
                case "cork":At("cork",.98f,9);break;
                case "splash":At("splash",.91f,9,1.086f);break;
                case "discard":At("swing",.674f,7,1.217f);break;
                case "glass":At("glass",1,17);break;
                case "upgrade":At("bloom",.77f,11,1.23f);break;
                case "drink":
                    At("soup",.56f,7);
                    At("slurp",.797f,8,1.49f,.331f,.629f);
                    break;
                case "gulp":
                    At("gulp",.81f,8,1.18f);
                    At("swing",.671f,9,1.17f,.126f);
                    At("bowl",.65f,8,1.031f,.521f);
                    break;
                case "slosh":At("soup",intensity);break;
                case "swallow":At("slurp",.43f,9,1.27f);At("gulp",.72f,10,1.15f,.651f);break;
                case "closet":At("closet",1,14);break;
                case "open":At("chest",1,9);break;
                case "serve":At("chef",.657f,11);At("bowl",.815f,10,1,.617f);break;
                case "ladle":At("ladle",1,9);break;
                case "ready":At("bowl",1,9);At("bell",.37f,8,1.144f,.082f);break;
                case "forge":At("place",1,10,.894f,.426f);break;
                case "seal":At("break",.857f,11);break;
                case "hammer":At("hammer",1.072f,14);break;
                case "steady":At("steady",.9f,10,1,.085f);break;
                case "upgradeStaff":At("success",.94f,13,1,.122f);break;
                case "reels":At("reel",1,9);break;
                case "lever":At("leverLarge",.928f,12);break;
                case "crush":At("crush",1,13);break;
                case "coins":At("coins",.915f,11,1,.157f);break;
                case "returnPress":At("piston",.414f,10,1.74f);break;
                case "drawer":At("tray",1,9);break;
                case "pierce":At("switch",1,11);break;
                case "needle":At("snap",1,10,.84f);break;
                case "awake":At("halo",.621f,12,.91f);break;
                case "revive":case "auto":At("resurrect",.92f,15);break;
                case "tink":At("tingle",intensity,10);break;
                case "creak":At("creak",intensity,11,.75f);break;
                case "hold":At("button",1.03f,8,1,0,3,0);break;
                case "stopHold":Mute("button",actor);break;
                case "return":case "departure":
                    Mute("button");One(key,spot);break;
                case "ghost":At("halo",intensity*.89f,17,.664f);At("whip",intensity*.775f,13,1,.354f);break;
                case "gate":At("grille",1,14);break;
                case "motor":At("brake",.659f,12,.76f);break;
                case "ash":At("torch",.59f,10,1.167f);break;
                case "landLift":
                    At("thud",1.61f*intensity,18,.83f);
                    At("brake",.78f*intensity,16);
                    if(!app.IsMenu)At("grille",.872f,12,1.116f,.023f);
                    break;
                case "safe":Here("bloom",.589f,1.07f,.257f);break;
                case "returnLife":At("halo",.87f,13);break;
                case "recallBase":At("whip",.844f);break;
                case "home":At("grille",.79f,14);break;
                case "failure":One("loss",spot,1.137f,0,pin:true);break;
                case "rush":One("call",spot,.646f,0,1.27f);break;
                case "lockIn":At("snap",.828f,7);break;
                case "unlatch":At("latch",.99f,8,1+cue.number*.05f);break;
                case "clang":At("clang",1.27f,23);break;
                case "coffer":At("chest",.931f,11);break;
                case "lockTick":At("snap",.77f,9,.866f);break;
                case "latch":At("latch",.86f,9,.955f);break;
                case "snap":At("chomp",1.145f,13,.83f);break;
                case "prize":case "outfit":At("success",1,12);break;
                case "doubloons":At("coins",1,11);break;
                case "lottery":At("coins",1,11);At("win",.98f,14,1,.111f);break;
                case "confetti":At("partyHorn",1.14f,14);At("rattle",1,12,1,.112f);break;
                case "windup":case "charge":
                    float rate=.469f/Mathf.Max(.022f,intensity);
                    At("focus",key=="charge"?.828f:.51f,12,Mathf.Clamp(rate,.59f,1.86f),0,intensity);
                    break;
                case "spell":case "burst":
                    string name=intensity<0?"spark":shots[Math.Clamp(cue.number,0,4)];
                    float factor=key=="burst"?1.25f:.84f;
                    At("swing",factor,14,1.26f);
                    At(name,factor,20,key=="burst"?.89f:1.16f);
                    One("whip",spot,.57f,16,1.7f,actor,end:cue.end);
                    One(name,cue.end,factor*.53f,19,1,actor,.064f,gap:0);
                    if(key=="burst")One("thud",cue.end,1.28f,24,.873f,actor);
                    break;
                case "confirm":
                    if(app.Sim?.Away!=true)At("board",.974f,14,.935f);
                    else At("strike",.837f,19,1.018f);
                    if(cue.number==1)Here("tingle",.701f,1.2f);
                    break;
                case "summon":At("halo",.86f,16,.791f);break;
                case "spirit":One("bell",spot,.391f,14,1.319f,actor,gap:.08f,end:cue.end);break;
                case "fadeSpirit":At("tingle",.27f,8,1.172f);break;
                case "release":At("release",1,12);break;
                case "tick":At(cue.number==(int)School.Fire?"torch":"toxin",.278f,11,1.33f,0,.31f,.172f);break;
                case "freeze":case "thaw":At("ice",.75f,14,key=="freeze"?.69f:1.29f);break;
                case "notice":At(intensity<.5f?"squeak":intensity<1.5f?"drum":"chuckle",.91f,18);break;
                case "windBox":case "ratKey":case "rewind":At("winder",.791f,12,key=="rewind"?.87f:1.04f);break;
                case "jester":At("spring",1.01f,17,.813f);At("chuckle",.728f,17,1.14f,.043f);break;
                case "clickKey":At("snap",1.21f,13,1.21f);break;
                case "sticks":At("rattle",1.15f,13);At("snap",.72f,11,.751f,.067f);break;
                case "raise":At("spring",.811f,14,.62f);break;
                case "laugh":At("chuckle",1.086f,17);break;
                case "alarm":break; // spatial voices follow the current enemy action and stop on interruption
                case "roll":At("drum",.507f,13,1.18f,0,0,.068f);break;
                case "hide":At("chest",.726f,11,1.32f);break;
                case "scurry":At("skitter",.693f,12);break;
                case "wheel":At("rattle",.679f,14,.781f);break;
                case "march":
                    At("march",.741f,14);
                    if(app.Sim?.FindEnemy(cue.number)?.mind==Mind.Patrol && noise.Percent(29))At("drum",.399f,13,1.11f,.058f);
                    break;
                case "stretch":One("spring",spot,.922f,16,1.22f,actor,end:cue.end);break;
                case "pounce":One("whip",spot,.944f,11,1.46f,actor,end:cue.end);break;
                case "clap":At("board",.93f*intensity,15,.74f);At("thud",.87f*intensity,15);break;
                case "drumHit":At("drum",1.4f*intensity,18,.74f);At("board",.92f,14);break;
                case "gnaw":At("chomp",.941f,12,1.336f);break;
                case "skid":At("skitter",.797f,9,.78f);break;
                case "grab":At("spring",1.036f,16,1.183f);break;
                case "bite":At("chomp",1.31f,16,.758f);break;
                case "slain":
                    if((int)intensity==(int)Breed.Clown)
                    {
                        At("unravel",1.184f,18,1,0,0,0);
                        At("burstFoe",.76f,18,.89f,.664f);
                    }
                    else At("burstFoe",.94f,18,1.166f-.111f*intensity);
                    break;
                case "hunt":At("squeak",.97f,16,.718f);One("call",spot,.584f,0,1.09f);break;
                case "power":At("halo",1.16f,21,.78f);One("switch",spot,1.075f,0,.974f);break;
                case "wakeLift":At("bell",1.231f,21,.75f);break;
                case "rubble":At("rubble",1.158f,25,.978f);break;
                case "wakeBeast":
                    At("thread",1.148f,27,.931f);
                    At("growl",1.18f,32,.783f,.79f);
                    At("rubble",.741f,25,1.14f,1.477f);
                    break;
                case "sew":At("thread",.97f,20);break;
                case "challenge":At("growl",.72f,25,1.24f);break;
                case "heavy":
                    At("thud",intensity>1?1.54f:1.196f,27,intensity>1?.711f:.826f);
                    At("march",.738f,19,.742f,.012f);
                    break;
                case "rushStart":At("chargeRoar",1.04f,32,.874f);break;
                case "heart":At("thread",1.1f,26,.61f);break;
                case "bellow":At("growl",1.24f,33,.941f);break;
                case "sweep":At("chargeRoar",.763f,26,.81f);break;
                case "backhand":At("whip",1.124f,21,.667f);At("thud",1.21f*intensity,21,1,.047f);break;
                case "pierceThreat":At("tingle",1.16f,22,.653f);At("brake",.43f,17,1.322f);break;
                case "spike":At("clang",intensity,22,.61f);At("thud",1.172f,23,.992f);break;
                case "rushHit":
                    At("thud",1.48f,24,.627f);
                    if(self){ringing=1;Here("tinnitus",.743f);}
                    break;
                case "crash":At("rubble",1.323f,29,.821f);At("thud",1.51f,26,.617f);break;
                case "thump":At("thud",1.253f,27,.742f);break;
                case "totter":At("collapse",1.29f,29,.954f);break;
                case "knees":At("thud",1.63f,28,.76f);break;
                case "rupture":At("thread",1.27f,26,.818f);At("burstFoe",1.117f,24,.681f);break;
                case "shrink":At("rustle",1.041f,21,.816f);At("halo",.928f,22,1.463f);break;
                case "squeak":At("squeak",.857f,17,.863f);break;
                case "seals":One("win",spot,.96f,0,1,pin:true);break;
                default:
                    if(library.ContainsKey(key))One(key,spot);
                    else Debug.LogWarning("ABYSS Audio | Неизвестное событие "+key);
                    break;
            }
        }
    }
}
