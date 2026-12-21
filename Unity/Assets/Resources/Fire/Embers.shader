Shader "Abyss/Embers"
{
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Embers"
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input { float4 vertex : POSITION; half4 color : COLOR; };
            struct Output { float4 pos : SV_POSITION; half3 color : TEXCOORD0; half fog : TEXCOORD1; float3 world : TEXCOORD2; };
            Output Vert(Input v)
            {
                Output o;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                half3 tint=v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tint=SRGBToLinear(tint);
                #endif
                o.color=tint*(half3(1.122h,.637h,.357h)+half3(.66h,.837h,.564h)*tint);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                // Very close sparks must never cover the view, even on a point-blank impact.
                clip(1.0/max(.0001,i.pos.w)-.115);
                half3 face=normalize(cross(ddy(i.world),ddx(i.world))+float3(0,0,.000000001));
                half3 shade=i.color*(.78+.22*abs(dot(face,half3(.33,.9,.28))));
                return half4(MixFog(shade,i.fog),1);
            }
            ENDHLSL
        }
    }
}
