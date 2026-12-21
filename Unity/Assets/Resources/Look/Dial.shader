Shader "Abyss/Station"
{
    Properties { _Fill ("Arrival",Range(0,1))=0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fill;
            CBUFFER_END
            struct Varyings { float4 position:SV_POSITION; float2 radial:TEXCOORD0; };
            Varyings Vert(float3 p:POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(p);
                o.radial=p.xy/.496;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float2 p=i.radial;
                half2 t=floor(p*49.0);
                half paint=frac(dot(t,half2(.2623h,.4817h))*.729h);
                half edge=smoothstep(.885h,1.h,length(p));
                half light=saturate(1-p.y);
                half glint=pow(light,5);
                half3 teal=lerp(half3(.002h,.249h,.262h),half3(.003h,.867h,.769h),light);
                teal+=glint*half3(.015h,.371h,.471h);
                float2 axis=float2(cos(_Fill*PI),sin(_Fill*PI));
                half gap=saturate(abs(p.x*axis.y-p.y*axis.x)*9);
                teal*=lerp(.42h,1.h,gap);
                teal*=lerp(.91h,1.082h,paint)*(1-edge*.67h);
                return half4(teal,1);
            }
            ENDHLSL
        }
    }
}
