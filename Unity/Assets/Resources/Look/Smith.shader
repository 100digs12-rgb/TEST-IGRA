Shader "Abyss/Smith"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hand painted albedo",2D)="white" {}
        [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
        _Metallic ("Metal",Range(0,1))=0
        _Smoothness ("Polish",Range(0,1))=.22
        _Turquoise ("Blue wood",Float)=0
        _Gold ("Brass",Float)=0
        _Plasma ("Core",Float)=0
        _Nap ("Worn fabric",Range(0,1))=0
        _Key ("Upper fill",Range(0,2))=1
        _Edge ("Edge",Range(0,2))=1
        _Vivid ("Colour grouping",Range(0,1))=0
        _EmissionMap ("Emissive pattern",2D)="white" {}
        [HDR] _EmissionColor ("Light",Color)=(0,0,0,1)
        [HideInInspector] _Cutoff ("Threshold",Float)=.5
        [HideInInspector] _Cull ("Cull",Float)=2
        [HideInInspector] _ZWrite ("Depth",Float)=1
        [HideInInspector] _Surface ("Surface",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Ironwork"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Painted.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _EmissionColor;
                half _Metallic, _Smoothness, _Nap, _Key, _Edge, _Vivid, _Gold, _Plasma, _Turquoise;
            CBUFFER_END
            float4 _Locker;
            TEXTURE2D(_Imprints); SAMPLER(sampler_Imprints);
            float4 _PressBed, _ForgeBed, _ForgeAxis, _BenchShade, _Mallet, _Payout;
            half2 Impression(float2 relative,float index)
            {
                float2 t=relative*float2(.3125,.78125)+.5;
                float2 where=float2(index-4*floor(index*.25),floor(index*.25));
                return SAMPLE_TEXTURE2D(_Imprints,sampler_Imprints,(saturate(t)+where)*float2(.25,.16666667)).rg;
            }
            half Occluded(float3 at,half3 n)
            {
                float3 d=at-_PressBed.xyz;
                half contact=0;
                if(abs(d.y)<.004 && _PressBed.w>=0)
                    contact=.915h*Impression(float2(d.z,-d.x),_PressBed.w).r;
                float3 f=at-_ForgeBed.xyz;
                if(abs(f.y)<.004 && _ForgeBed.w>=0)
                {
                    float2 xy=float2(dot(f.xz,_ForgeAxis.xy),dot(f.xz,_ForgeAxis.zw));
                    contact=max(contact,.956h*Impression(xy,_ForgeBed.w).g*_BenchShade.y);
                }
                if(abs(at.y-_BenchShade.z)<.004)
                {
                    float2 arm=_Mallet.zw-_Mallet.xy;
                    float2 delta=at.xz-_Mallet.xy;
                    float u=clamp(dot(delta,arm)/max(.0001,dot(arm,arm)),0,1.34);
                    float2 hd=delta-u*arm;
                    half body=.51h/(1+215*dot(hd,hd));
                    half hammer=.62h/(1+73*dot(delta,delta));
                    contact=max(contact,saturate(body+hammer)*_BenchShade.w);
                }
                float3 pay=at-_Payout.xyz;
                if(abs(pay.y+.0575)<.004)
                {
                    float2 tray=float2((pay.x-.123)*7.5,pay.z*2.7);
                    contact=max(contact,.73h*saturate(1.7-dot(tray,tray))*_Payout.w);
                }
                return saturate(contact*_BenchShade.x*saturate(n.y*3-1.6));
            }
            struct Vertex
            {
                float4 vertex : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
                float2 dye : TEXCOORD1;
                float2 heat : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half2 heat : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            Data Vert(Vertex v)
            {
                Data o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v,o);
                VertexPositionInputs pos=GetVertexPositionInputs(v.vertex.xyz);
                o.pos=pos.positionCS;
                o.world=pos.positionWS;
                o.normal=TransformObjectToWorldNormal(v.n);
                // Unity can route UV0 to absent TEXCOORD bindings. An unpainted
                // mesh must not acquire emission from its tiled coordinates.
                bool relief=any(v.dye!=v.uv) && v.dye.x>.012 && all(v.dye<=1.001) && v.dye.y>=0;
                o.uv=float4(TRANSFORM_TEX(v.uv,_BaseMap),relief?v.dye:float2(1,0));
                o.heat=(relief && any(v.heat!=v.uv) && any(v.heat!=v.dye))?v.heat:float2(0,0);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb;
                half3 fire=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv.xy).rgb*_EmissionColor.rgb;
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half shade=i.uv.z>.024h?saturate(i.uv.z):1;
                // Soften the highest frequencies without filtering away the hand-painted pixels.
                if(_Vivid>.001h)
                {
                    half3 baseTone=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,i.uv.xy,3.8).rgb;
                    paint=lerp(paint,baseTone,_Vivid);
                }
                half3 lit=PaintWorkshop(i.world,i.pos,i.normal,eye,paint*_BaseColor.rgb,fire,
                    _Metallic,_Smoothness,_Nap,shade,saturate(i.uv.w),_Key,_Edge);
                half3 n=NormalizeNormalPerPixel(i.normal);
                half face=saturate(-.836h*n.z+.237h*n.y+.255h);
                lit+=_Turquoise*paint*half3(.318h,.548h,.617h)*(.393h+.653h*face)*shade;
                half rim=1-saturate(dot(n,eye));
                half glint=saturate(dot(n,half3(-.351h,.869h,-.346h)));
                half facing=saturate(.64h+.31h*n.y+.14h*n.x);
                half3 shine=reflect(-eye,n);
                half moon=saturate(.842h*shine.y-.453h*shine.x+.29h*shine.z);
                half rolling=pow(saturate(1-abs(shine.y-.25h)*.853h),9.2h);
                half3 reflected=.245h*rolling*half3(.852h,.373h,.128h)
                    +half3(1,.933h,.717h)*(.939h*pow(glint,26)+.763h*pow(moon,29));
                half3 metal=lit*lerp(half3(.631h,.584h,.717h),half3(.903h,.916h,.953h),facing);
                metal+=reflected*lerp(half3(.83h,.82h,.897h),half3(1,.77h,.322h),_Gold)*(.225h+.775h*shade);
                metal+=_Gold*(half3(.19h,.073h,.004h)*paint+pow(rim,2)*half3(.388h,.097h,.012h))*shade;
                lit=lerp(lit,metal,saturate(_Metallic*1.65h));
                float3 d=i.world-_Locker.xyz;
                // Reflected core light falls off above the long rectangular opening.
                float3 arc=float3(sign(d.x)*max(0,abs(d.x)-1.106),d.y,d.z);
                half diffuse=saturate(dot(n,-SafeNormalize(arc))*.783h+.23h);
                half mask=saturate(1-dot(arc,arc)*.519h)*saturate(4*(.724h-abs(d.z))+.22h);
                half pulse=.872h+.089h*sin(_Time.y*4.4h+d.x*6.6h)+.039h*sin(_Time.y*11.5h+d.x*3.1h);
                half shineThrough=diffuse*mask*pulse*_Locker.w;
                lit+=shineThrough*half3( .007h,.368h,.687h)*(.64h+paint*1.791h+.08h*_Metallic);
                half weight=saturate(.89h-.386h*d.x*d.x-.788h*d.z*d.z);
                half3 surge=(fire*1.042h+half3(.043h,.654h,1.139h))*pulse;
                surge+=half3(.217h,1.389h,1.861h)*weight*weight;
                lit=lerp(lit,surge*_Locker.w,
                    _Plasma*saturate(1-dot(d,d)*.093h));
                lit*=1-Occluded(i.world,n)*half3(.968h,.952h,.843h);
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
