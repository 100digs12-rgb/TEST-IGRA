using System;
using System.Collections;
using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Settings=Abyss.Core.PlayerSettings;
using Pose=Abyss.Core.Pose;

#if UNITY_EDITOR
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Abyss.PlayMode")]
#endif

namespace Abyss
{
    [DefaultExecutionOrder(-500)]
    public sealed partial class GameApp : MonoBehaviour
    {
        public ArtBank Art {get;private set;}
        public Rules Rules {get;private set;}
        public Profile Profile {get;private set;}=new Profile();
        public Settings Config {get;private set;}=new Settings();
        public Controls Input {get;private set;}
        public Simulation Sim {get;private set;}
        public WorldView Stage {get;private set;}
        public int LocalId {get;private set;}
        public PlayerState Me=>Sim?.state?.Player(LocalId);
        public GameState World=>Sim?.state;
        public bool Paused {get;private set;}
        public bool IsClient {get;private set;}
        public bool IsQA {get;private set;}
#if UNITY_EDITOR
        internal static bool InSceneTest;
        public bool WithoutGraphics=>InSceneTest;
#else
        public bool WithoutGraphics=>IsQA && Application.isBatchMode;
#endif
        public bool IsMenu => Sim==null;
        public bool Ready=>Stage!=null && Stage.Loaded;
        bool inspecting;
        internal bool Inspecting=>inspecting && DeveloperProfile && Sim?.Testing==true && !IsClient;
        public bool Stopped=> Inspecting || !IsClient && (World?.Online()??0)<=1 && Paused;
        public bool Focused => Application.isFocused || IsQA;
        public bool CanPlay => !IsMenu && !Paused && !wheel && Me!=null && Me.panel==Panel.None && Focused &&
            (Ready || World.lift.Riding);
        public double Now=>Time.realtimeSinceStartupAsDouble;
        public float Frame {get;private set;}
        public Intent Orders;
        bool quitting;
        public string error;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            InitialiseQA();
            Art=Resources.Load<ArtBank>("Collection");
            Art.Initialise();
            Rules=Rules.Load(Art.Table);
#if UNITY_EDITOR
            IsQA=InSceneTest;
#endif
            ReadUser();
            Config.Validate();
            Input=new Controls(Config,!IsQA);
            Stage=new WorldView(this);
            Stage.Configure();
            InitAudio();
            if(!WithoutGraphics)InitMenus();
            InitNetwork();
            if(IsMenu) Stage.Load(false,true);
            Debug.Log($"ABYSS | {Application.version} | {SystemInfo.graphicsDeviceName} | {SystemInfo.systemMemorySize} MB | {Screen.width} x {Screen.height}");
        }

        public void Enter(Simulation sim,int playerId,bool client=false)
        {
            inspecting=false;Sim=sim;LocalId=playerId;IsClient=client;Paused=false;
            Sim.LocationChanged+=Location;
            Sim.Sound+=Receive;
            Input.Sync(Me);
            Input.view.Reset();Orders=default;
            Stage.Load(Sim.Away,false);
            WatchGame();
        }
        void Location(int serial)
        {
            Stage.Load(Sim.Away,false);
            if(Me!=null) Input.Sync(Me);
        }
        public void ToTitle()
        {
            if(Sim!=null) { Sim.LocationChanged-=Location;Sim.Sound-=Receive; }
            EndSession();
            inspecting=false;IsClient=false;Sim=null;Paused=false;Orders=default;LocalId=0;
            Input.Lock(false,false);
            Stage.Load(false,true);
            ShowTitle();
        }
        public void SetPause(bool pause)
        {
            if(pause)inspecting=false;
            Paused=pause;Orders=default;
            if(Me!=null) Input.Sync(Me);
            Input.Lock(false,false);
        }

        void Update()
        {
            if(quitting) return;
            float dt=Math.Min(.2f,Time.unscaledDeltaTime);
            SampleFrame(0,ref dt);
            ReadNetwork(dt);
            ReadMenus();
            Input.Lock(CanPlay||wheel,!IsQA&&!wheel);
            if(DeveloperProfile && Sim?.SlowMotion==true && !World.lift.Locked)dt/=3;
            Frame=Stopped?0:dt;
            SampleFrame(1,ref dt);
            if(Me!=null)
            {
                var p=Me;
                if(World.lift.LockMovement || p.Seated && p.pose==Pose.Sit) Input.Sync(p);
                Intent command=Input.Poll(p,CanPlay && !Inspecting && !World.lift.LockMovement,Now,Rules.player.sit_limit_deg,wheel);
                if (Orders.choice!=Choice.None) {
                    command.choice=Orders.choice;command.arg=Orders.arg;command.arg2=Orders.arg2;command.item=Orders.item;
                    Orders=default;
                }
                Replay(ref command,dt);
                bool fallen=!p.Alive;
                if(fallen && !WithoutGraphics && CanPlay && !World.lift.Locked)
                {
                    if(command.Press(Buttons.Fire))Stage.Spectate(1);
                    else if(command.Press(Buttons.Use))Stage.Spectate(-1);
                }
                if(IsClient) Send(command,dt);
                else if(!Stopped && (Ready || World.lift.Locked))
                {
                    if(World.lift.stage==Passage.Travel)Sim.ReportLoaded(LocalId,World.levelSerial,Stage.Progress);
                    Sim.Command(LocalId,command);
                    Sim.Advance(dt);
                    if(fallen && p.Alive)Input.Sync(p);
                }
            }
            Publish(dt);
            SampleFrame(2,ref dt);
            if(VoicePreview)demoSpeech=Mathf.Max(0,demoSpeech-Frame);
            Stage.Update(Frame);
            SampleFrame(3,ref dt);
            TickAudio(Frame);
            TalkFrame();
            SampleFrame(4,ref dt);
            if(!WithoutGraphics)Paint();
            SampleFrame(5,ref dt);
            TickQA(dt);
        }
        partial void SampleFrame(int boundary,ref float dt);
        void Receive(Pulse cue) { if(!quitting){ Stage.Cue(cue);Play(cue); } }
        public void RemoteCue(Pulse cue) => Receive(cue);
        public void LocalSound(Pulse cue){if(!quitting)Play(cue);}
        void OnApplicationFocus(bool focused)
        {
            if (!focused && !IsQA && Me!=null && !IsClient && World.Online()==1 && !Paused && Me.panel==Panel.None)
                FocusPause();
        }
        public void ExitGame()
        {
            if(quitting)return;
            quitting=true;
            Input?.Lock(false,false);
            Application.Quit();
        }
        void OnApplicationQuit()
        {
            quitting=true;
#if ABYSS_QA
            SilenceOutput();
#endif
            DisposePages();EndSession();StopAudio();
        }
        void OnDestroy() { Input?.Dispose();ink?.Dispose();Stage?.Dispose(); }
        partial void InitialiseQA();
        partial void Replay(ref Intent intent,float dt);
        partial void TickQA(float dt);
        partial void ReadUser();
        partial void WatchGame();
        partial void EndSession();
        partial void InitAudio();
        partial void TickAudio(float dt);
        partial void StopAudio();
        partial void Play(Pulse cue);
        partial void InitNetwork();
        partial void ReadNetwork(float dt);
        partial void Send(Intent intent,float dt);
        partial void Publish(float dt);
        partial void InitMenus();
        partial void ReadMenus();
        partial void Paint();
        partial void FocusPause();
        partial void ShowTitle();
    }
}
