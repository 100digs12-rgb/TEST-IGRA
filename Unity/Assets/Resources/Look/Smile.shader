Shader "Abyss/Ink Smile"
{
    Properties { _Roundness ("Vowel", Float)=0
        _Expression ("Speech, pain, laugh, yawn", Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Geometry+30" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            // The stroke shares every triangle with the skin, including at the edges.
            ZWrite Off ZTest LEqual Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Expression;
                float _Roundness;
            CBUFFER_END
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD1; };
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Output Vert(Input v)
            {
                Output o;
                o.pos=TransformObjectToHClip(v.vertex.xyz);
                o.fog=ComputeFogFactor(o.pos.z);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                float4 e=saturate(_Expression);
                float open=max(e.x,max(e.z,e.w));
                float halfWidth=14.1+2.55*e.z-6.73*e.w-2*e.y-4.3*e.x*_Roundness*(1-e.w);
                float u=(i.uv.x-1.42*(1-e.w))/halfWidth;
                float x=clamp(u,-1,1);
                float shape=1-x*x;
                float bend=lerp(3.41+1.24*e.z-7.7*e.y,0,e.w);
                float mid=123.65-1.45*e.y+.71*max(e.z,e.w)-bend*x*x-.91*x*(1-e.w);
                float dy=i.uv.y-mid;
                // The closed grin follows the curve of the cheek. Speech separates the
                // teeth and the low vowel shortens the corners instead of scaling a decal.
                float grin=(1-saturate(e.y+e.w))*(1-saturate(_Roundness*e.x));
                float clench=grin*sqrt(max(0,shape))*saturate(.9+.42*x);
                float radius=.59+.51*shape+1.59*clench+(2.32*open+1.89*e.w)*sqrt(max(0,shape));
                dy+=.66*clench*x;
                float edge=length(float2((u-x)*halfWidth,dy))-radius;
                float aa=max(.12,.6*fwidth(edge));
                float coverage=1-smoothstep(-aa,aa,edge);
                clip(coverage-.002);
                half3 ink=half3(.09,.036,.086);
                float accent=dy-.22*radius-6.9*(x+.1)*(x+.1);
                float touch=smoothstep(.18,.58,open)*smoothstep(-aa,aa,accent)*
                    (1-smoothstep(-1.1,-.28,edge));
                half3 color=lerp(ink,half3(.96,.32,.34),touch);
                float gap=abs(frac((i.uv.x+.14*dy+1.4)/6.7)-.5)*6.7;
                float split=smoothstep(.13-aa*.6,.37+aa*.6,gap);
                float inner=1-smoothstep(-aa,aa,edge+.69);
                float teeth=inner*grin*split*(1-smoothstep(-aa,aa,dy-radius+.59+open*4.27));
                color=lerp(color,lerp(half3(.86,.71,.52),half3(.998,.943,.782),saturate(.66-.38*dy)),teeth);
                #ifndef UNITY_COLORSPACE_GAMMA
                color=SRGBToLinear(color);
                #endif
                return half4(MixFog(color,i.fog),coverage);
            }
            ENDHLSL
        }
    }
}
