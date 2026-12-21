Shader "Abyss/Relic"
{
    SubShader
    {
        Tags { "Queue"="Geometry+15" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Cameo"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZWrite On ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shape
            #pragma fragment Shine
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct In
            {
                float4 vertex : POSITION;
                half4 color : COLOR0;
                float3 pulse : TEXCOORD0;
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float3 view : TEXCOORD0;
                half4 color : COLOR0;
                float3 pulse : TEXCOORD1;
            };
            Data Shape(In input)
            {
                Data o;
                float3 world=TransformObjectToWorld(input.vertex.xyz);
                o.pos=TransformWorldToHClip(world);
                o.view=GetWorldSpaceViewDir(world);
                o.pulse=input.pulse;
                o.color=input.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                    o.color.rgb=SRGBToLinear(o.color.rgb);
                #endif
                return o;
            }
            half4 Shine(Data i) : SV_Target
            {
                float3 camera=SafeNormalize(i.view);
                float3 n=SafeNormalize(cross(ddx(i.view),ddy(i.view)));
                n*=dot(n,camera)<0?-1:1;
                float band=saturate(dot(n,float3(-.442,.799,-.409))*.5+.5);
                float rim=1-saturate(dot(n,camera));
                float plane=dot(n,normalize(camera+float3(-.401,.876,-.207)));
                float gem=i.color.a;
                float3 pigment=i.color.rgb*(.43+.58*band+gem*gem*(.26+.85*i.pulse.x));
                float glint=pow(saturate(plane),24)*.73+.61*rim*rim*rim;
                pigment+=glint*(.015+.086*gem+.42*i.color.rgb);
                // The cutting edge runs right through the burst, fading in place.
                float strip=saturate(1-abs(i.pulse.y-.43*i.pulse.x)*16);
                pigment+=strip*(.064+.65*gem)*i.color.rgb;
                float h=i.pulse.y;
                float index=i.pulse.z;
                float ice=1-step(1.5,index);
                float life=step(4.5,index)*(1-step(5.5,index));
                float acid=1-step(.49,abs(index-2));
                float glass=saturate(ice+life+acid);
                // A dark heart, broken internal planes and a light re-cut
                // edge. The palette stays on the form as it opens and tilts.
                float ridge=floor(h*32+.5)/32;
                float sheet=frac(.31+ridge*2.35+dot(n,float3(.461,.887,.651)));
                float split=saturate(1-abs(sheet-.45)*22);
                float stain=.51+.68*smoothstep(.22,.96,h)+.13*step(.482,sheet);
                float needle=pow(saturate(dot(n,normalize(camera+float3(.319,.371,.833)))),42);
                float3 glassColor=pigment*stain;
                glassColor+=i.color.rgb*(.43*split+.42*step(.916,ridge)+.36*(1-h)*(1-h));
                float3 flashColor=lerp(float3(1,.92,.51),float3(.48,.93,1),ice);
                glassColor+=flashColor*(.42*needle+.069*split+.084*rim*rim+.038*pow(saturate(1-h),4));
                pigment=lerp(pigment,glassColor,glass);
                float petal=1-step(.48,abs(index-3));
                pigment+=float3(.162,.091,.224)*petal*pow(rim,2.1);
                return half4(pigment,1);
            }
            ENDHLSL
        }
    }
}
