using System;
using static System.MathF;

namespace Abyss.Core
{
    public static partial class WorkSounds
    {
        delegate void MakeEffect(string key,float seconds,Action<Bed> lay,float rms=.132f);

        static void Devices(MakeEffect make)
        {
            make("brake",1.044f,b=>{
                b.Air(0,.889f,110,2288,1.02f,.101f,.36f,13);
                b.Note(.083f,.884f,879,403,.147f,Voice.Teeth,.128f,.65f,6);
                b.Note(.053f,.988f,151,72,.19f,Voice.Reed,.16f,.56f);
            });
            make("grille",.817f,b=>{
                b.Air(0,.767f,189,2355,1.21f,.09f,.47f,17);
                for(int j=0;j<7;j++)
                {
                    float t=(float)j/12;
                    b.Note(t,.258f,1134-j*64,1001-j*61,.155f,Voice.Teeth,.003f);
                    b.Air(t,.076f,1014,5300,.635f);
                }
                b.Note(.613f,.195f,189,65,.65f,Voice.Pluck,.003f);
                b.Air(.614f,.168f,131,4110,.93f);
            });
            make("button",3,b=>{
                b.Note(0,3,155,899,.29f,Voice.String,.74f,.06f,7);
                b.Note(.42f,2.58f,281,1210,.095f,Voice.Teeth,1.33f,.08f);
                for(int i=0;i<11;i++)
                {
                    float t=i*.258f;
                    b.Note(t,.17f,335+i*53,336+i*53,.18f,Voice.Bell,.009f);
                }
            });
            make("piston",1.44f,b=>{
                b.Air(0,.89f,84,2193,.65f,.14f,.22f,12);
                b.Note(0,.832f,74,119,.21f,Voice.Teeth,.21f,.31f,16);
                b.Air(.739f,.677f,1803,7333,.32f,.048f,.8f);
                b.Note(.799f,.397f,325,161,.31f,Voice.Teeth,.001f);
            });
            make("cables",2.337f,b=>{
                for(int i=0;i<17;i++)
                {
                    float at=i*.111f+b.R(0,.051f);
                    b.Note(at,.34f,b.R(415,496),321,b.R(.089f,.24f),Voice.Teeth,.016f,.91f,5.9f);
                    b.Air(at,.145f,140,2254,b.R(.2f,.77f),.002f);
                }
            },.091f);
            make("engine",5,b=>{
                for(int i=0;i<2;i++)
                {
                    float a=2.5f*i;
                    b.Note(a,5,45,48,.21f,Voice.String,1.28f,.24f,6.6f);
                    b.Note(a,4.99f,121,86,.07f,Voice.Teeth,.94f,.42f,14.4f);
                    b.Air(a,5,43,1339,1.3f,1.1f,.61f,11.46f);
                }
            },.101f);
            make("foundry",8.2f,b=>{
                for(int j=0;j<3;j++)
                {
                    float a=j*2.7f;
                    b.Note(a,6.73f,55+j*.7f,53+j*.78f,.24f,Voice.String,3.35f,.48f);
                    b.Note(a,6.22f,85+j*2,88-j*2.03f,.094f,Voice.Reed,2.73f,.57f,3.43f);
                    b.Air(a,6,36,518,1.86f,2.96f,.32f);
                    b.Air(a+.44f,2.85f,683,3555,.179f,1.3f,.21f);
                }
            },.091f);
            make("pipe",2.872f,b=>{
                for(int i=0;i<6;i++)
                {
                    float a=i*.202f,g=.583f/(1+i);
                    b.Note(a,1.76f,391,388,g,Voice.Bell,.001f);
                    b.Note(a,1.44f,521,517,g*.3f,Voice.String,.002f);
                    b.Air(a,.49f,421,3345,g);
                }
            });
            make("creak",1.85f,b=>{
                b.Note(.011f,1.47f,411,134,.22f,Voice.Teeth,.26f,.39f,16.9f);
                b.Air(.028f,1.52f,447,2197,.84f,.331f,.51f,18);
                b.Note(.31f,1.51f,719,447,.185f,Voice.String,.46f,.48f,11);
                b.Note(1.09f,.65f,224,132,.34f,Voice.Pluck,.01f);
            });
            make("call",2.872f,b=>{
                b.Note(0,2.817f,541,421,.24f,Voice.String,.64f,.45f,2);
                b.Note(.237f,2.61f,634,479,.097f,Voice.Bell,.47f,.48f);
                b.Air(.153f,2.093f,140,1372,.76f,.85f,.49f);
            },.096f);
            make("rubble",1.552f,b=>{
                b.Note(0,1.5f,95,31,.928f,Voice.Animal,.037f);
                b.Air(.012f,1.514f,63,2405,2.26f,.09f,.52f);
                for(int i=0;i<27;i++)
                {
                    float at=b.R(0,1.26f),hz=b.R(74,392);
                    b.Note(at,.248f,hz,hz*.75f,b.R(.16f,.5f),Voice.Teeth,.002f);
                    b.Air(at,.145f,1306,7689,b.R(.125f,.91f),.001f);
                }
            },.166f);
            make("tinnitus",2,b=>{
                b.Note(.071f,1.884f,1866,1791,.124f,Voice.Round,.052f,.62f);
                b.Air(0,1.95f,173,753,.831f,.194f,.45f);
            },.062f);
            make("winder",.659f,b=>{
                for(int i=0;i<6;i++)
                {
                    float t=i*.09f;
                    b.Air(t,.068f,810,6090,.52f);
                    b.Note(t,.18f,818-i*34,425,.22f,Voice.Teeth,.005f);
                }
            });
            make("rattle",.211f,b=>{
                b.Air(0,.198f,762,5114,.68f,.024f);
                b.Note(.006f,.201f,620,330,.121f,Voice.Teeth);
                b.Note(.073f,.106f,1282,740,.104f,Voice.Bell,.006f);
            });
            make("clang",1.04f,b=>{
                b.Air(0,.218f,864,7258,1.03f,.002f);
                foreach(float f in new[]{221,330,602,941,1258})
                    b.Note(0,1.031f,f*1.04f,f,.25f,Voice.Bell,.002f);
            });
            make("chef",.735f,b=>{
                b.Note(.025f,.286f,146,197,.31f,Voice.Animal,.036f,.55f);
                b.Note(.248f,.404f,178,109,.33f,Voice.Reed,.049f,.51f);
                b.Air(.047f,.64f,182,1550,.56f,.034f,.76f);
            });
        }
        static void Foes(MakeEffect make)
        {
            make("skitter",.237f,b=>{
                for(int i=0;i<5;i++)
                {
                    float t=i*.036f;
                    b.Note(t,.07f,b.R(700,1731),400,.36f,Voice.Pluck,.001f);
                    b.Air(t,.064f,1441,7018,.53f,.002f);
                }
            });
            make("squeak",.39f,b=>{
                b.Note(.003f,.187f,864,1653,.33f,Voice.Reed,.022f,.47f);
                b.Note(.185f,.192f,1424,771,.23f,Voice.Teeth,.011f,.65f);
            },.091f);
            make("drum",.402f,b=>{
                b.Note(0,.381f,229,136,.52f,Voice.Round,.002f);
                b.Note(0,.388f,117,85,.42f,Voice.Pluck,.002f);
                b.Air(0,.263f,640,4601,.91f,.003f,.93f,37);
            });
            make("spring",.648f,b=>{
                b.Note(0,.64f,117,755,.317f,Voice.Teeth,.025f,.58f,14);
                b.Note(.041f,.587f,480,127,.32f,Voice.Reed,.037f,.62f,13);
                b.Air(.019f,.509f,550,4283,.44f,.14f,.39f);
            });
            make("chuckle",.961f,b=>{
                for(int i=0;i<4;i++)
                {
                    float at=i*.201f;
                    b.Note(at,.239f,420-i*25,262-i*29,.49f,Voice.Animal,.042f,.57f);
                    b.Air(at,.218f,722,2431,.837f,.05f);
                }
            },.118f);
            make("chomp",.379f,b=>{
                b.Note(0,.375f,224,56,.41f,Voice.Teeth,.009f);
                for(int i=0;i<5;i++)
                {
                    b.Air(i*.035f,.1f,1392,6700,b.R(.5f,.9f),.005f);
                    b.Note(i*.035f,.067f,b.R(440,880),325,.19f,Voice.Pluck,.002f);
                }
            });
            make("growl",1.716f,b=>{
                b.Note(.041f,1.66f,119,52,.51f,Voice.Animal,.27f,.52f,31.25f);
                b.Note(.17f,1.41f,157,81,.32f,Voice.Animal,.175f,.64f,17.4f);
                b.Air(0,1.564f,119,2446,1.273f,.278f,.52f,22);
                b.Air(.14f,1.336f,622,4338,.344f,.422f,.33f,6.1f);
            },.177f);
            make("heartbeat",.614f,b=>{
                b.Note(0,.308f,68,43,.77f,Voice.Pluck,.024f);
                b.Note(.199f,.388f,86,51,.55f,Voice.Pluck,.029f);
                b.Air(.006f,.532f,26,331,1.25f,.141f,.58f);
            },.183f);
            make("chargeRoar",.897f,b=>{
                b.Note(.017f,.875f,54,143,.41f,Voice.Animal,.2f,.17f,16.3f);
                b.Air(.008f,.88f,79,1196,1.74f,.25f,.45f);
            },.151f);
            make("thread",.867f,b=>{
                b.Air(0,.83f,876,6138,.88f,.076f,.64f,52);
                b.Note(.043f,.761f,751,242,.23f,Voice.String,.03f,.42f,36);
            },.12f);
            make("burstFoe",.88f,b=>{
                b.Air(0,.77f,210,5263,.918f,.036f);
                b.Note(.007f,.74f,333,70,.36f,Voice.Animal,.026f,.51f,11);
                for(int i=0;i<6;i++)b.Note(i*.093f,.401f,b.R(615,1567),250,.116f,Voice.Teeth,.003f);
            });
            make("collapse",2.284f,b=>{
                b.Note(0,2.214f,112,29,.61f,Voice.Animal,.202f,.47f,9);
                b.Note(.39f,1.83f,89,44,.34f,Voice.String,.537f,.38f);
                b.Air(.22f,1.972f,83,2473,.81f,.644f,.42f,18);
            },.132f);
            make("march",.329f,b=>{
                b.Note(.007f,.316f,156,121,.36f,Voice.Pluck,.002f);
                b.Air(.001f,.32f,126,1500,.76f,.005f);
                b.Note(.076f,.247f,926,879,.126f,Voice.Teeth,.004f);
            });
        }
        static void Charms(MakeEffect make)
        {
            make("partyHorn",.892f,b=>{
                b.Note(.026f,.631f,549,747,.41f,Voice.Reed,.027f,.18f);
                b.Note(.033f,.569f,1096,1493,.141f,Voice.Teeth,.032f,.28f);
                b.Note(.561f,.316f,752,327,.42f,Voice.Reed,.042f,.68f);
                b.Air(.015f,.838f,1026,6450,.391f,.046f,.39f,27);
            },.098f);
            make("spark",.624f,b=>{
                b.Note(.003f,.617f,639,109,.42f,Voice.Teeth,.009f);
                b.Air(.019f,.587f,633,6600,.94f,.023f,.87f);
                b.Note(.012f,.28f,127,51,.55f,Voice.Pluck,.008f);
            });
            make("torch",.64f,b=>{
                b.Air(.004f,.619f,113,1797,1.64f,.08f,.75f);
                b.Note(.017f,.487f,188,51,.38f,Voice.Animal,.051f,.78f);
                for(int i=0;i<11;i++)b.Air(b.R(0,.472f),.124f,1403,7144,.39f,.007f);
            });
            make("ice",.814f,b=>{
                for(int i=0;i<6;i++)
                {
                    float f=b.R(1100,2861);
                    b.Note(i*.043f,.58f,f,f*1.012f,.163f,Voice.Bell,.002f);
                }
                b.Air(.009f,.741f,1847,6447,.443f,.134f,.61f);
            },.091f);
            make("toxin",.699f,b=>{
                b.Air(.004f,.69f,961,6097,.399f,.072f,.44f);
                for(int i=0;i<16;i++)
                {
                    float f=b.R(110,446);
                    b.Note(b.R(0,.524f),.168f,f,f*b.R(1.7f,3.29f),b.R(.091f,.271f),Voice.Round,.021f);
                }
            });
            make("fury",.607f,b=>{
                b.Note(.011f,.57f,146,69,.434f,Voice.Teeth,.016f,.8f,29);
                b.Air(.031f,.563f,183,4166,.611f,.04f,.6f);
                b.Note(.008f,.487f,246,98,.32f,Voice.Animal,.007f,.72f);
            });
            make("bloom",1.096f,b=>{
                int j=0;
                foreach(float f in new[]{523.25f,659.26f,783.99f,987.77f})
                {
                    b.Note(j*.079f,.83f,f*.986f,f,.24f,Voice.Bell,.051f,.94f);
                    j++;
                }
                b.Air(.045f,.824f,821,3544,.248f,.32f,.54f);
            },.11f);
            make("focus",.478f,b=>{
                b.Note(.009f,.463f,228,827,.17f,Voice.String,.238f,.239f);
                b.Note(.073f,.399f,313,632,.229f,Voice.Reed,.22f,.13f);
                b.Air(.036f,.429f,1489,6309,.415f,.284f,.09f);
            });
            make("halo",1.678f,b=>{
                b.Note(.005f,1.639f,207,259,.172f,Voice.String,.519f,.42f);
                for(int i=0;i<6;i++)
                {
                    float f=261.63f*Pow(2,i/6f);
                    b.Note(.089f*i,.992f,f,f*1.5f,.14f,Voice.Bell,.451f,.56f,4.14f);
                }
                b.Air(.056f,1.607f,571,2238,.221f,.41f,.59f);
            },.108f);
            make("win",1.51f,b=>{
                int i=0;
                foreach(int n in new[]{60,64,67,71,74,79})
                {
                    float hz=Pitch(n);
                    b.Note(i*.096f,1.008f,hz,hz,.274f,Voice.Bell,.007f);
                    b.Note(i*.096f,.536f,hz*.5f,hz*.5f,.132f,Voice.Pluck,.001f);
                    i++;
                }
            });
            make("loss",2.16f,b=>{
                int i=0;
                foreach(int n in new[]{60,58,56,55,48})
                {
                    float hz=Pitch(n);
                    b.Note(i*.243f,1.13f,hz,hz*.98f,.39f,Voice.String,.127f,.48f);
                    b.Note(i*.243f,.891f,hz*.5f,hz*.5f,.39f,Voice.Bell,.024f);
                    i++;
                }
            });
            make("radioClick",.162f,b=>{
                b.Air(.001f,.144f,588,3799,.723f,.005f);
                b.Note(.087f,.072f,1033,1033,.169f,Voice.Round,.004f,.24f);
            },.081f);
        }
    }
}
