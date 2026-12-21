Shader "Abyss/Hotel"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hand painted albedo",2D)="white" {}
        [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
        _Metallic ("Metal",Range(0,1))=0
        _Smoothness ("Polish",Range(0,1))=.22
        _Gold ("Brass",Float)=0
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
            Name "Gilding"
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
                half _Metallic, _Smoothness, _Nap, _Key, _Edge, _Vivid, _Gold;
            CBUFFER_END
            float4 _HotelBeam;
            struct Vertex
            {
                float4 vertex : POSITION;
                float3 n : NORMAL;
                float2 uv : TEXCOORD0;
                float2 dye : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Data
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                half fog : TEXCOORD3;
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
                // The six shades are part of the cabin geometry, not independent
                // point lights. Inset velvet and metal catch their nearest sconce.
                half3 n=NormalizeNormalPerPixel(i.normal);
                half3 side=SafeNormalize(cross(half3(0,1,0),eye));
                half3 up=cross(eye,side);
                half slope=dot(n,up);
                half across=dot(n,side);
                half rim=1-saturate(dot(eye,n));
                half power=saturate(_HotelBeam.w);
                float3 p=i.world-_HotelBeam.xyz;
                float3 nearSide=float3(abs(p.x)-1.627,p.y-2.139,abs(p.z-2.1)-1.117);
                float3 rear=float3(abs(p.x)-1.176,p.y-2.139,p.z-3.807);
                half d=min(dot(rear,rear),dot(nearSide,nearSide));
                half hot=power*saturate(1-.659h*d)/(.103h+d);
                half3 gold=half3(1,.391h,.061h);
                lit+=hot*gold*(paint*.327h+.009h)*shade;
                lit*=lerp(1,half3(.81h,.694h,.773h),_Nap);
                half3 stripe=lerp(half3(.282h,.295h,.513h),half3(1.71h,.712h,.102h),_Gold);
                half k=abs(across+.277h-.413h*slope);
                half lobe=pow(saturate(1-k),16)*saturate(.67h+slope);
                half bright=pow(saturate(dot(n,SafeNormalize(.61h*eye-.23h*side+.47h*up))),32);
                half lower=pow(saturate(dot(n,SafeNormalize(.44h*eye+.23h*side-.64h*up))),6);
                half metal=saturate(_Metallic*2.35h);
                half3 coat=lit*lerp(half3(.61h,.673h,.863h),half3(1.07h,.84h,.53h),_Gold);
                coat*=.616h+.38h*saturate(.52h+slope-across*.64h);
                coat+=stripe*(.47h*lobe+.74h*bright+.163h*lower+.086h*rim*rim)*(.26h+.74h*shade);
                coat+=bright*half3(.49h,.53h,.471h);
                lit=lerp(lit,coat,metal);
                lit*=lerp(half3(.166h,.165h,.241h),1,power);
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
