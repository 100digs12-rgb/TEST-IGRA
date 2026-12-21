Shader "Abyss/Grasp"
{
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Twisted thread"
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 vertex : POSITION; float4 data : TEXCOORD0; };
            struct Output { float4 vertex : SV_POSITION; float4 data : TEXCOORD0; float depth : TEXCOORD1; };
            Output Vert(Input v)
            {
                Output o;
                o.vertex=TransformObjectToHClip(v.vertex.xyz);
                o.depth=o.vertex.w;
                o.data=v.data;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float edge=abs(i.data.x);
                float hue=i.data.w;
                float gold=smoothstep(.70,1.0,hue);
                float wave=frac(i.data.y*2.7+i.data.z*1.6);
                float knot=pow(max(0,1.0-abs(2.0*wave-1.0)),7.0);
                float width=.17+gold*.19+.16*knot;
                float core=1-smoothstep(.018,width+.16,edge);
                float fog=pow(saturate(1-edge),2);
                half3 tint=lerp(half3(.024,.68,.99),half3(.25,1.02,.72),saturate(hue*1.5));
                tint=lerp(tint,half3(1.34,.73,.11),gold);
                half3 rgb=tint*(core*(.65+.32*knot)+.52*fog)+half3(.08,.082,.036)*core;
                float alpha=core*.68+fog*.16;
                float fade=smoothstep(.095,.157,i.depth);
                return half4(rgb*fade,alpha*fade);
            }
            ENDHLSL
        }
    }
}
