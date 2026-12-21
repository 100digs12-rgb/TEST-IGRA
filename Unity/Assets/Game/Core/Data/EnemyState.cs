using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    public sealed partial class Enemy
    {
        public const int AlarmBeats=12, ChaseBeats=5;
        public float stride, pace, tracking, actionRate=1;
        public bool connectedHit;
        public int serial;
        public V aim;
        [JsonIgnore] public float noise, checkedFor, travel, beat, jam, carriedFor;
        [JsonIgnore] public int source,previousCell=-1;
        [JsonIgnore] public V heard,destination,last,step,begin,lunge,heldFrom;
        [JsonIgnore] public long audible, reconsider, routeTime, progressAt, nextLife;
        [JsonIgnore] internal bool trialSpawn;
        [JsonIgnore] public int pathRevision=-1, cursor;
        [JsonIgnore] public readonly List<V> route=new List<V>();
        [JsonIgnore] public readonly HashSet<int> contacts=new HashSet<int>();
        [JsonIgnore] public float Hop => breed==Breed.Mouse && mind==Mind.Strike?.48f*MathF.Sin(MathF.PI*Phase):0;
        [JsonIgnore] public bool Committed => mind==Mind.Prime || mind==Mind.Strike || mind==Mind.Alarm ||
            mind==Mind.Drag || mind==Mind.Extend || mind==Mind.WindKey || mind==Mind.Recover || mind==Mind.Wake;
    }

    public sealed partial class ExpeditionState
    {
        public int nextEnemy=1,boss;
        public bool vanquished,settled;
        public long blast;
        [JsonIgnore] public bool NoRebirth => boss!=0 && !vanquished;
    }
}
