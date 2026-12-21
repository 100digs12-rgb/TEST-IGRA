using UnityEngine;

namespace Abyss
{
    public sealed class StartupSequence
    {
        public enum Screen { Logo, Warning, Finished }
        const double LogoRevealSeconds=4, LogoHoldSeconds=5, LogoFadeSeconds=2;
        const double LogoFadeStartSeconds=LogoRevealSeconds+LogoHoldSeconds;
        const double WarningSkipSeconds=1.5, WarningHoldUntilSeconds=5, WarningFadeSeconds=.5;

        public Screen Current {get;private set;}
        public double Elapsed {get;private set;}
        double? previous;

        public StartupSequence(bool hasLogo)
        {
            Current=hasLogo?Screen.Logo:Screen.Warning;
        }

        public bool CanSkip=>Current switch {
            Screen.Logo=>Elapsed>=LogoRevealSeconds,
            Screen.Warning=>Elapsed>=WarningSkipSeconds,
            _=>false
        };
        public float Opacity=>Current switch {
            Screen.Logo=>Mathf.SmoothStep(0,1,(float)(Elapsed/LogoRevealSeconds))*
                Mathf.SmoothStep(1,0,(float)((Elapsed-LogoFadeStartSeconds)/LogoFadeSeconds)),
            Screen.Warning=>Mathf.SmoothStep(0,1,(float)(Elapsed/WarningFadeSeconds))*
                Mathf.SmoothStep(1,0,(float)((Elapsed-WarningHoldUntilSeconds)/WarningFadeSeconds)),
            _=>0
        };

        // Start on the first presented frame. Time spent outside the game doesn't count.
        public void Tick(double now,bool focused,bool spacePressed)
        {
            if(Current==Screen.Finished)return;
            if(!focused){previous=null;return;}
            Elapsed+=now-(previous??now);
            previous=now;
            double duration=Current==Screen.Logo?LogoFadeStartSeconds+LogoFadeSeconds:
                WarningHoldUntilSeconds+WarningFadeSeconds;
            if(Elapsed<duration && !(spacePressed && CanSkip))return;
            Current=Current==Screen.Logo?Screen.Warning:Screen.Finished;
            Elapsed=0;
        }
    }
}
