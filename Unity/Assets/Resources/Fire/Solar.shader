Shader "Abyss/Solar"
{
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Phoenix"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On Cull Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Carry
            #pragma fragment Kindle
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float4x4 _Joints[168];
            float _Age;
            struct V
            {
                float4 vertex : POSITION;
                half4 color : COLOR0;
                float3 joint : TEXCOORD0;
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float3 bodyWS : TEXCOORD0;
                half3 tint : COLOR0;
                half2 heat : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Data Carry(V v)
            {
                Data o;
                float3 p=mul(_Joints[(uint)v.joint.x],v.vertex).xyz;
                float3 q=mul(_Joints[(uint)v.joint.y],v.vertex).xyz;
                float3 vertex=lerp(p,q,v.joint.z);
                o.bodyWS=TransformObjectToWorld(vertex);
                o.pos=TransformWorldToHClip(o.bodyWS);
                half3 tone=v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                tone=SRGBToLinear(tone);
                #endif
                float distanceFromHeart=length(v.vertex.xyz);
                float ripple=sin(_Age*.974-distanceFromHeart*9.41+abs(v.vertex.x)*4.114);
                half glare=saturate(1-abs(_Age-55)*.155);
                o.tint=tone;
                o.heat=half2(ripple,glare);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Kindle(Data i) : SV_Target
            {
                float3 n=SafeNormalize(cross(ddx(i.bodyWS),ddy(i.bodyWS)));
                float3 camera=GetWorldSpaceNormalizeViewDir(i.bodyWS);
                float cameraDepth=rcp(max(.0001,i.pos.w));
                clip(cameraDepth-.112);
                half axis=abs(dot(n,camera));
                half grazing=pow(saturate(1-axis),2.42);
                half sweep=abs(dot(n,half3(.631,.716,-.267)));
                half3 tone=i.tint;
                half glow=saturate(tone.g*1.41h);
                half shine=.81h+.27h*sweep+.127h*i.heat.x;
                half3 hot=tone*(shine+tone*(.316h+.25h*glow));
                hot+=half3(.26,.061,.003)*grazing*tone.r;
                hot+=half3(.658,.371,.176)*glow*grazing;
                hot+=half3(.76,.393,.092)*i.heat.y*(.21+glow*.91);
                hot+=half3(.096,.028,.004)*saturate(.6h+i.heat.x)*tone.r;
                return half4(MixFog(hot,i.fog),1);
            }
            ENDHLSL
        }
    }
}
