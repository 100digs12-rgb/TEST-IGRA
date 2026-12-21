Shader "Abyss/Lint"
{
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Lint"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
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
            };
            Data Draw(Brush input)
            {
                Data o;
                o.pos=TransformObjectToHClip(input.vertex.xyz);
                o.color=input.color;
                o.uv=input.uv;
                return o;
            }
            float stray(float2 p)
            {
                float3 d=frac(float3(p.xyx)*float3(.1183,.11351,.1816));
                d+=dot(d,d.yzx+17.7187);
                return frac((d.x+d.y)*d.z);
            }
            float tuft(float2 p)
            {
                float2 b=floor(p);
                float2 t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(stray(b),stray(b+float2(1,0)),t.x),
                    lerp(stray(b+float2(0,1)),stray(b+1),t.x),t.y);
            }
            half4 Ink(Data i) : SV_Target
            {
                float2 st=float2(frac(i.uv.x)*2-1,i.uv.y);
                // Each drifting cluster has a different torn outline. Small
                // stepped changes in density keep the same fibres as the toys.
                float2 p=floor(st*29+.5)/29;
                float2 xy=p+floor(i.uv.x)*float2(3.21,6.17);
                float cloud=tuft(xy*3.1)+.57*tuft(xy*8.46)+.34*tuft(xy*17.64);
                float d=dot(st,st)+(.88-cloud)*.45;
                float density=saturate(1.0-d);
                float opacity=(1-smoothstep(.22,1.08,d))*(.54+.34*cloud)*i.color.a;
                float outer=pow(saturate(1.0-abs(d-.53)*2.12),3);
                half3 lit=i.color.rgb*(.54+.24*cloud+.41*outer+.25*st.y);
                return half4(lit*opacity,opacity);
            }
            ENDHLSL
        }
    }
}
