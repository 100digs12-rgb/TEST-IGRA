using System;

namespace Abyss.Core
{
    // Temporary, replaceable workshop Foley. Isolated one-shots at the emitter.
    public static partial class WorkSounds
    {
        static void Factories(MakeEffect make)
        {
            make("pawl",.343f,b=>{
                for(int i=0;i<3;i++)
                {
                    float t=i*(.054f+i*.006f);
                    b.Air(t,.092f,615,5472,.93f,.002f);
                    b.Note(t,.156f,1033-111*i,682-61*i,.289f,Voice.Teeth,.002f);
                    b.Note(t,.101f,192,109,.317f,Voice.Pluck,.003f);
                }
            },.098f);
            make("relief",1.206f,b=>{
                b.Air(.001f,.826f,611,7323,.88f,.055f,.57f,5.25f);
                b.Air(.012f,1.139f,502,3308,1.23f,.112f,.62f);
                b.Air(.073f,.976f,112,978,1.37f,.081f,.8f);
                b.Note(.018f,.28f,688,871,.049f,Voice.Reed,.048f,.671f);
                b.Note(.084f,.653f,412,279,.062f,Voice.String,.165f,.517f);
            },.109f);
            make("dieStrike",1.269f,b=>{
                b.Note(0,.387f,131,47,.781f,Voice.Pluck,.0027f);
                b.Note(.009f,.666f,69,41,.359f,Voice.Round,.019f);
                b.Air(.001f,.253f,200,3717,1.811f,.001f);
                for(int i=0;i<5;i++)
                {
                    float f=214*new[]{1f,2.4f,3.98f,6.48f,11.3f}[i];
                    b.Note(.003f,.984f-.077f*i,f,f-.619f,.138f/(1+i*.686f),Voice.Bell,.002f);
                }
                b.Air(.214f,.98f,128,1388,1.27f,.247f,.78f,15);
                b.Note(.308f,.883f,105,159,.091f,Voice.Teeth,.138f,.349f,9);
            },.119f);
            make("shuttle",.159f,b=>{
                b.Note(0,.111f,623,429,.34f,Voice.Teeth,.001f);
                b.Air(.001f,.063f,871,6652,.79f,.0024f);
                b.Note(.021f,.118f,135,97,.16f,Voice.Pluck,.002f);
                b.Air(.052f,.097f,437,3211,.88f,.016f);
            },.093f);
            make("beltJam",.849f,b=>{
                b.Air(0,.728f,175,1686,1.1f,.046f,.46f,11.08f);
                b.Note(.001f,.221f,192,91,.196f,Voice.Teeth,.076f);
                b.Note(.116f,.184f,313,78,.129f,Voice.Animal,.027f);
                b.Note(.162f,.553f,821,663,.062f,Voice.Bell,.003f);
                b.Note(.149f,.278f,198,98,.312f,Voice.Pluck,.003f);
                b.Air(.151f,.089f,544,4683,.784f,.002f);
            },.102f);
        }
    }
}
