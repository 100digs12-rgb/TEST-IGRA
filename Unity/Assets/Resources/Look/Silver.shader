Shader "Abyss/Silver"
{
    Properties
    {
        _Cabin ("Reflection", 2D) = "black" {}
        _Clarity ("Visible", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Cabin);
            SAMPLER(sampler_Cabin);
            CBUFFER_START(UnityPerMaterial)
                half _Clarity;
            CBUFFER_END
            float4 _HotelBeam;
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 ray:TEXCOORD1; };
            float mottling(float2 p)
            {
                float3 f=frac(float3(p.x,p.y,p.x)*.1031);
                f+=dot(f,f.yzx+33.33);
                return frac((f.x+f.y)*f.z);
            }
            Varyings Vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.uv=uv;
                o.ray=GetWorldSpaceViewDir(TransformObjectToWorld(p));
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 col=SAMPLE_TEXTURE2D(_Cabin,sampler_Cabin,i.uv).rgb;
                float2 edge=min(i.uv,1-i.uv)*float2(1,1.64);
                half2 ray=normalize(i.ray).xy;
                half2 uv=i.uv;
                half d=min(edge.x,edge.y);
                half fine=mottling(floor(uv*half2(197,311)));
                half spots=mottling(floor(uv*half2(47,76)));
                half age=1-smoothstep(0,.039h,d);
                half frost=step(d,(fine*.71h+spots*.29h)*.019h);
                half sheen=uv.x+uv.y*.78h+ray.x*.73h-ray.y*.2h;
                half line1=smoothstep(.911h,1.h,1-abs(sheen-.54h));
                half line2=smoothstep(.86h,1.h,1-abs(sheen-1.42h));
                half glow=pow(saturate(1-abs(sheen-.974h)),4);
                half3 dusk=lerp(half3(.029h,.018h,.051h),half3(.107h,.048h,.041h),uv.y);
                dusk+=half3(.139h,.077h,.044h)*glow+half3(.059h,.062h,.105h)*(line1+line2);
                half3 am=lerp(dusk,col*half3(.957h,.985h,1),_Clarity);
                am*=1-.393h*age;
                am+=half3(.006h,.006h,.010h)*(1+line1+.61h*line2);
                am+=half3(.111h,.129h,.183h)*(.69h*frost+age*fine*.46h);
                return half4(am*lerp(.232h,1,saturate(_HotelBeam.w)),1);
            }
            ENDHLSL
        }
    }
}
