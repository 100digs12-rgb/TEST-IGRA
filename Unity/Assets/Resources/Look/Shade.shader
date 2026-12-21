Shader "Abyss/Shade"
{
    Properties { _Fade ("Shadow density",Float)=1 }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Wall shadow"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend DstColor Zero
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Draw
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Fade;
            CBUFFER_END
            struct Data { float4 position:SV_POSITION; float3 world:TEXCOORD0; };
            Data Draw(float4 vertex:POSITION)
            {
                Data o;
                o.position=TransformObjectToHClip(vertex.xyz);
                o.world=TransformObjectToWorld(vertex.xyz);
                return o;
            }
            half4 Ink(Data i):SV_Target
            {
                float2 p=floor(float2(i.world.x+i.world.z,i.world.y)*63.);
                float grain=frac(37.027*frac(dot(p,float2(.11123,.03308))));
                float base=smoothstep(.35,.52,i.world.y);
                half shade=saturate(_Fade*base*(.944h+.055h*grain));
                return half4(lerp(half3(1,1,1),half3(.048h,.074h,.125h),shade),1);
            }
            ENDHLSL
        }
    }
}
