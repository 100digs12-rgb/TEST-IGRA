Shader "Abyss/Workshop CRT"
{
    Properties
    {
        _Dial ("Voice, vowel, pain, laugh", Vector)=(0,0,0,0)
        _Sight ("X, Y, blink, clock", Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Dial, _Sight;
            CBUFFER_END
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Output Vert(Input v)
            {
                Output o;
                o.pos=TransformObjectToHClip(v.vertex.xyz);
                o.fog=ComputeFogFactor(o.pos.z);
                o.uv=v.uv;
                return o;
            }
            float Box(float2 v,float2 span) { return max(abs(v.x)-span.x,abs(v.y)-span.y); }
            float Stroke(float d,float aa) { return 1-smoothstep(-aa,aa,d); }
            half4 Frag(Output i) : SV_Target
            {
                float2 uv=(i.uv-.5)*float2(96,74);
                float aa=max(.38,.47*max(fwidth(uv.x),fwidth(uv.y)));
                float2 grid=floor(uv)+.5;
                float2 p=lerp(grid,uv,saturate(aa-.4));
                float4 e=saturate(_Dial);
                float shut=saturate(_Sight.z);
                float2 gaze=_Sight.xy*float2(3.2,2.4);
                float side=p.x<0?-1:1;
                float2 eye=float2(abs(p.x)-18,p.y-4);
                float2 q=eye-float2(side*gaze.x,gaze.y);
                q.y/=max(.1,1-.94*shut);
                float rim=length(max(abs(q)-float2(2,3),0))-5;
                float pupil=Box(q-float2(-2,1),float2(3.5,5));
                float eyes=lerp(max(rim,-pupil),Box(eye,float2(7,1)),smoothstep(.72,.93,shut));
                float brow=max(abs(eye.y-13-3*e.x-.44*eye.x+.84*max(0,eye.x-3))-1.2,abs(eye.x)-10);
                float2 spark=float2(abs(p.x)-34,p.y+9);
                float cheek=min(Box(spark,float2(4,1)),Box(spark,float2(1,5)));
                float w=18-10*e.y*e.x+3*e.w;
                float u=clamp(p.x/w,-1,1);
                float mid=17-5*u*u+e.z*(6*u*u-2);
                float open=1.36+(6*e.x+4*e.w)*sqrt(max(0,1-u*u));
                float lip=max(abs(p.y+mid)-open,abs(p.x)-w);
                float mouth=max(lip,-max(abs(p.y+mid)-open+2.55,abs(p.x)-w*.76));
                float shape=min(min(eyes,brow),min(cheek,mouth));
                float light=Stroke(shape,aa);
                float scan=lerp(1,.95+.05*cos(uv.y*3.14159),saturate(1.59-aa));
                float3 phosphor=lerp(float3(.041,1.18,1.27),float3(1.25,.425,.148),e.z);
                float3 colour=lerp(float3(.036,.054,.11),float3(.01,.012,.033),saturate(dot(uv,uv)*.00057));
                colour+=phosphor*(light*.91+.23*exp(-.38*max(0,shape)))*scan;
                colour+=float3(.035,.058,.068)*saturate(1-abs(frac(uv.y/89+.171*_Sight.w)-.5)*15);
                colour+=float3(.34,.47,.53)*Stroke(Box(float2(p.x-.41*p.y+46,p.y-24),float2(2,4)),aa);
                colour+=float3(.58,.65,.68)*Stroke(Box(float2(p.x-28,p.y-26),float2(2,2)),aa);
                #ifndef UNITY_COLORSPACE_GAMMA
                colour=SRGBToLinear(colour);
                #endif
                return half4(MixFog(colour,i.fog),1);
            }
            ENDHLSL
        }
    }
}
