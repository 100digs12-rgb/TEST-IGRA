Shader "Abyss/Brush"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Swoop"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Draw
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Brush
            {
                float4 vertex : POSITION;
                half4 color : COLOR0;
                float2 uv : TEXCOORD0;
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR0;
                half eye : TEXCOORD1;
            };
            Data Draw(Brush input)
            {
                Data o;
                o.pos=TransformObjectToHClip(input.vertex.xyz);
                o.color=input.color;
                o.eye=smoothstep(.12,.87,o.pos.w);
                o.uv=input.uv;
                return o;
            }
            half4 Ink(Data i) : SV_Target
            {
                float side=abs(i.uv.y);
                // Hard centre, stepped edge, one hairline inside the outer contour.
                float core=saturate(1.0-side*4.6);
                float body=max(0,1.0-side);
                float edge=saturate(1.0-abs(i.uv.y-.64)*13);
                float drag=smoothstep(.04,.44,i.uv.x);
                float clipEye=i.eye;
                half3 col=i.color.rgb*(.18*body+.32*body*body+.58*core+.28*edge*drag);
                return half4(col*(i.color.a*clipEye),0);
            }
            ENDHLSL
        }
    }
}
