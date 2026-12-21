Shader "Abyss/Glassblower"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,.2)
        _BaseMap ("Handpaint", 2D) = "white" {}
        _Gleam ("Painted glints", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Blown glass"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Gleam;
            CBUFFER_END
            struct Vertex { float3 vertex:POSITION; half3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct Data { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1;
                          float2 uv:TEXCOORD2; half fog:TEXCOORD3; };
            Data Vert(Vertex v)
            {
                Data o;
                o.world=TransformObjectToWorld(v.vertex);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.n);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                half3 ink=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                half3 view=GetWorldSpaceNormalizeViewDir(i.world);
                half3 n=SafeNormalize(i.normal);
                half3 side=SafeNormalize(cross(half3(0,1,0),view));
                half3 up=cross(view,side);
                half x=dot(n,side), y=dot(n,up);
                half eye=saturate(dot(view,n));
                half sweep=pow(1-eye,2.1h);
                // The bright window and the small kick across it form a complementary pair.
                // Keep the middle transparent so the liquid and bubbles remain visible.
                half window=pow(saturate(dot(n,SafeNormalize(up*.53h+side*.61h+view*.67h))),31);
                half cut=pow(saturate(dot(n,SafeNormalize(up*.27h-side*.75h+view*.603h))),46);
                half clear=saturate(.04h+.13h*_BaseColor.a+sweep*.82h+window*.375h+cut*.32h+_Gleam*.59h);
                half3 edge=lerp(half3(.09h,.56h,.82h),half3(.71h,1.03h,.576h),saturate(x*.56h+.5h));
                half3 tint=ink*lerp(half3(.125h,.325h,.248h),half3(.442h,.642h,.761h),saturate(.5h+y*.53h));
                half3 colour=lerp(tint,edge,saturate(sweep*2.7h));
                colour+=half3(.739h,.924h,1.15h)*window+half3(.973h,.865h,.491h)*cut;
                colour+=half3(.69h,.891h,.66h)*_Gleam;
                return half4(MixFog(colour,i.fog)*clear,clear);
            }
            ENDHLSL
        }
    }
}
