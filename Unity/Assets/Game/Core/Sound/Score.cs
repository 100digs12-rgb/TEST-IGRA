using System.Collections.Generic;
using static System.MathF;

namespace Abyss.Core
{
    public static partial class WorkSounds
    {
        static float Pitch(int midi)=>440*Pow(2,(midi-69)/12f);
        static void Score(Dictionary<string,float[]> bank)
        {
            // The melody, accompaniment and percussion have the same sample clock. Notes on
            // the last bar wrap their tails around to the first, so the loop has no silent seam.
            const float beat=.57f;
            int[,] harmony={
                {38,54,57,61,64},{35,54,57,62,66},{40,55,59,62,66},{33,55,59,61,64},
                {38,54,57,61,64},{42,52,57,61,66},{43,54,59,62,66},{33,55,58,61,64},
                {35,54,57,62,66},{40,56,59,62,66},{33,55,60,64,67},{38,54,60,64,69},
                {43,54,59,62,66},{36,55,58,62,64},{40,55,59,62,66},{33,55,59,61,66}
            };
            int[][] phrases={
                new[]{69,73,76,78,76},new[]{74,71,69},new[]{67,71,74,78,76},new[]{73,69},
                new[]{76,74,73,69},new[]{64,69,73,76,78},new[]{79,78,74},new[]{76,73,70,69},
                new[]{66,69,71,73,74},new[]{76,80,78,76},new[]{79,76,72,69},new[]{69,72,76,78},
                new[]{79,81,78,74,71},new[]{70,67,64},new[]{67,69,71,74,76},new[]{73,71,69,64}
            };
            float[] positions={0,.625f,1.58f,2,3.54f};
            var lift=new Bed(beat*64,95093);
            for(int i=0;i<16;i++)
            {
                float bar=i*4*beat;
                float bass=Pitch(harmony[i,0]);
                lift.Note(bar,beat*1.72f,bass*1.023f,bass,.315f,Voice.Pluck,.024f);
                lift.Note(bar+beat*2.52f,beat*1.39f,1.5f*bass,1.5f*bass,.24f,Voice.Pluck,.021f);
                for(int j=1;j<=4;j++)
                {
                    float f=Pitch(harmony[i,j]);
                    lift.Note(bar+beat*.24f,beat*2.31f,f,f,.086f,Voice.Reed,.052f,.72f);
                    lift.Note(bar+beat*2.66f,beat*1.141f,f,f,.069f,Voice.Pluck,.011f,.57f);
                }
                for(int j=0;j<phrases[i].Length;j++)
                {
                    float f=Pitch(phrases[i][j]);
                    float at=bar+beat*positions[j];
                    lift.Note(at,beat*(j==2?1.67f:1.04f),f,f,.177f,Voice.Bell,.012f,.789f);
                    if(i>=8)lift.Note(at+.077f,beat*.795f,f*.5f,f*.4987f,.071f,Voice.Reed,.081f,.62f);
                }
                for(int j=0;j<4;j++)
                {
                    float at=bar+j*beat;
                    lift.Air(at,.084f,3203,8294,j%2==0?.104f:.146f,.004f);
                    lift.Air(at+.33f,.081f,3368,8220,.072f,.006f);
                    if(j%2==1)lift.Air(at-.007f,.288f,584,4623,.16f,.019f);
                    else lift.Note(at,.259f,96,44,.141f,Voice.Round,.002f);
                }
            }
            bank.Add("elevatorMusic",lift.Finish(.126f));

            const float w=.762f;
            var inn=new Bed(16*3*w,62373);
            int[,] steps={
                {45,52,57,60,64},{43,50,55,59,62},{41,48,53,57,60},{40,47,52,56,59},
                {45,52,57,60,64},{48,55,60,64,67},{38,45,50,53,57},{40,47,52,56,62}
            };
            int[] lead={72,71,69,68,69,76,74,71,69,67,65,68,72,74,69,68};
            for(int i=0;i<16;i++)
            {
                float at=i*w*3;
                float low=Pitch(steps[i%8,0]);
                inn.Note(at,w*3.86f,low*.5f,low*.5f,.135f,Voice.String,.411f,.57f);
                for(int j=0;j<6;j++)
                {
                    int k=j<5?j:i%2==0?2:3;
                    float f=Pitch(steps[i%8,k]);
                    float start=at+j*.5f*w+inn.R(0,.026f);
                    inn.Note(start,1.767f,f,f,.212f/(1+k*.11f),Voice.Pluck,.008f,.928f);
                    inn.Air(start,.062f,1821,5912,.051f,.007f);
                }
                if(i%4==3 || i==10)continue;
                float note=Pitch(lead[i]);
                inn.Note(at+.154f,w*3.054f,note*.996f,note,.099f,Voice.Reed,.417f,.632f);
                if(i>=8)inn.Note(at+1.173f,w*1.937f,note*1.49f,note*1.49f,.096f,Voice.Bell,.012f);
            }
            bank.Add("baseMusic",inn.Finish(.101f));

            var box=new Bed(32,2717);
            int[] notes={74,77,81,82,81,76,73,72,74,77,80,81,76,73,69,70};
            for(int i=0;i<notes.Length;i++)
            {
                float at=i*1.86f+.38f;
                if(i%4==0)
                {
                    float f=(i==8?Pitch(39):i==12?Pitch(33):Pitch(38));
                    box.Note(at,8.52f,f,f*.996f,.21f,Voice.String,3.34f,.49f);
                    box.Note(at+1.47f,7.23f,f*1.51f,f*1.502f,.09f,Voice.Reed,2.1f,.55f);
                }
                if(i==6||i==11||i==14)continue;
                float bell=Pitch(notes[i]);
                box.Note(at,2.577f,bell,bell*.996f,.16f,Voice.Bell,.003f,.96f);
                box.Note(at+.312f,2.978f,bell*.5f,bell*.498f,.071f,Voice.Bell,.046f,.89f);
                if(i==9||i==3||i==12)
                    box.Note(at+.696f,2.329f,2*bell,2*bell*.999f,.051f,Voice.Bell,.022f);
            }
            bank.Add("abandoned",box.Finish(.087f));
            var drum=new Bed(3.84f,9271);
            for(int i=0;i<16;i++)
            {
                float at=i*.24f;
                if(i%4==0 || i==3 || i==13)
                {
                    drum.Note(at,.454f,95,54,.36f,Voice.Pluck,.007f);
                    drum.Air(at,.305f,172,1401,.347f,.029f);
                }
                float f=Pitch(i%4==2?51:i<12?50:45);
                drum.Note(at,.394f,f,f*.993f,.127f,Voice.String,.035f,.84f);
                drum.Air(at+.088f,.061f,2775,5978,.127f,.007f);
            }
            bank.Add("pursuit",drum.Finish(.129f));
            Instruments(bank);
        }

        static void Instruments(Dictionary<string,float[]> bank)
        {
            // Alternating mallets. The tip hits the rim at the extrema of sin(PI * Hz * age).
            void March(string key,int rate,float volume,int seed)
            {
                var b=new Bed(2,seed);
                for(int i=0;i<2*rate;i++)
                {
                    float at=(i+.5f)/rate;
                    float pressure=(i%4==0?1:i%2==1?.66f:.81f)*b.R(.93f,1.04f);
                    float pitch=(i%2==0?1:.931f)*b.R(.98f,1.02f);
                    b.Note(at,.137f,239*pitch,139*pitch,pressure*.67f,Voice.Round,.002f);
                    b.Note(at,.146f,134*pitch,92*pitch,pressure*.336f,Voice.Pluck,.003f);
                    b.Air(at,.457f/rate,944,7070,pressure*.958f,.001f,.81f);
                    b.Note(at,.034f,1184*pitch,771*pitch,pressure*.14f,Voice.Teeth,.0015f);
                }
                bank.Add(key,b.Finish(volume));
            }
            March("rataplan",Enemy.AlarmBeats,.177f,1635);
            March("quickstep",Enemy.ChaseBeats,.114f,2895);
            var pins=new Bed(8.61f,9481);
            int[] song={76,79,71,77,76,0,72,78,79,83,74,0,73,71};
            for(int i=0;i<song.Length;i++)
            {
                if(song[i]==0)continue;
                float t=.1f+i*.376f+pins.R(-.018f,.018f);
                float f=Pitch(song[i])*pins.R(.984f,1.012f);
                pins.Note(t,1.041f,f,f*.996f,.524f,Voice.Bell,.003f,.961f);
                pins.Note(t+.002f,.65f,f*2.016f,f*2.002f,.135f,Voice.Pluck,.001f);
                pins.Air(t-.013f,.064f,1654,5880,.278f,.002f);
            }
            bank.Add("musicBox",pins.Finish(.089f));
            var slow=new Bed(.987f,8520);
            for(int i=0;i<4;i++)
            {
                float t=i*(.073f+i*.025f),len=.116f+i*.061f;
                slow.Note(t,len,426-i*84,325-i*88,.579f,Voice.Animal,.019f,.55f,21-i*4);
                slow.Air(t,len,1000-i*237,4109-i*985,.77f,.022f);
            }
            slow.Note(.608f,.284f,227,75,.63f,Voice.Pluck,.002f);
            slow.Air(.61f,.171f,340,3491,1.17f,.002f,.93f);
            bank.Add("unravel",slow.Finish(.126f));
        }
    }
}
