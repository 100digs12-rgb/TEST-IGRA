using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Abyss.Core
{
    public sealed partial class Enemy
    {
        public long since,due,regularDue,chargeDue;
        public bool initial,torn;
        public V chargeDir;
        [JsonIgnore] public int stepCount;
        [JsonIgnore] public long nextRumble;
    }

    public sealed partial class ExpeditionState
    {
        public int[] roster=Array.Empty<int>();
        public long resultAt;
        public int seals;
        public bool even;
        public V remains;
    }
    public sealed partial class GameState
    {
        public int disintegrated;
    }
}
