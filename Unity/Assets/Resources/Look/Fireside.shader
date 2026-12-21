Shader "Abyss/Fireside"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hand painted albedo",2D)="white" {}
        [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
        _Metallic ("Metal",Range(0,1))=0
        _Smoothness ("Polish",Range(0,1))=.22
        _Fire ("Fire",Float)=0
        _Soot ("Carbon",Range(0,1))=0
        _Wax ("Wax",Range(0,1))=0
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
            Name "Mantel"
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
                half _Metallic, _Smoothness, _Nap, _Key, _Edge, _Vivid, _Fire, _Soot, _Wax;
            CBUFFER_END
            float4 _Fireside;
            float _Clock;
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
                half3 n=NormalizeNormalPerPixel(i.normal);
                half rim=1-saturate(dot(n,eye));
                float3 rel=i.world-_Fireside.xyz;
                float2 alcove=float2(abs(rel.x)-1.592,rel.z+.35);
                float3 wick=float3(alcove.x,rel.y-2.728,alcove.y);
                half taper=saturate(1-dot(wick,wick)*2.12h);
                taper*=(.73h+.27h*saturate(dot(n,-SafeNormalize(wick))))/
                    (.047h+dot(wick,wick));
                half3 gold=half3(1,.336h,.023h);
                half3 scarlet=half3(1,.174h,.014h);
                // The front planes of the ashlar stay cool. Only faces
                // turned towards the fuel catch the bright orange reflection.
                float3 fromFire=float3(rel.x,rel.y-.849,rel.z+.267);
                half flame=_Fireside.w;
                half2 across=float2(fromFire.x,fromFire.y);
                half volume=saturate(1-(dot(across,across)*.4h+fromFire.z*fromFire.z*.944h));
                half eddy=.945h+.055h*sin(14*rel.z+17*rel.x+rel.y*8.15h+_Clock*7.42h);
                half direct=saturate(dot(n,-SafeNormalize(fromFire))*.93h+.12h);
                half nearEdge=saturate(.524h-(rel.z+.545h)*2.36h);
                half hot=volume*direct*(1+nearEdge*.823h)*eddy*flame;
                half up=saturate(n.y*.825h+.234h);
                half3 warm=gold*(.056h+paint*1.103h)*taper*lerp(.64h,.184h,_Wax);
                half3 fill=scarlet*(.036h+.98h*paint)*volume*flame;
                half3 flare=(half3(.623h,.126h,.008h)+paint*gold*5.3h)*hot;
                half3 colour=lit*lerp(half3(.732h,.746h,.927h),half3(.866h,.834h,.936h),up);
                colour+=(warm+fill+flare)*(.431h+.569h*shade);
                half3 coal=lit*half3(.358h,.332h,.452h)+warm*.053h+flare*.092h;
                coal+=flame*volume*eddy*(paint*half3(1.7h,.342h,.023h)+half3(.071h,.005h,.002h))*(.25h+rim*rim);
                colour=lerp(colour,coal,_Soot);
                half velvet=_Nap;
                // Worn flanks of the rolls catch the low fire across the nap.
                half rail=saturate(1-(rel.y-.78h)*(rel.y-.78h)*1.103h);
                half catchLight=pow(saturate(up*.71h+rim*.59h),3);
                half fold=saturate(dot(n,half3(-.413h,.747h,-.551h)));
                half fuzz=(.77h*pow(fold,4.14h)+.492h*catchLight+.449h*up*rim)*(.646h+.376h*rail);
                colour+=velvet*shade*flame*(half3(.089h,.019h,.013h)+paint*half3(1.33h,.631h,.145h))*fuzz;
                // Fire sheets and coals are self-luminous. Avoid a white
                // rectangle when several transparent layers overlap.
                colour=lerp(colour,(fire+.012h*paint)*(.86h+.15h*flame)*eddy,_Fire);
                return half4(MixFog(colour,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
