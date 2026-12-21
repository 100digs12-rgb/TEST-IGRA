Shader "Abyss/Enamel"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hand painted albedo",2D)="white" {}
        [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
        _Metallic ("Metal",Range(0,1))=0
        _Smoothness ("Polish",Range(0,1))=.22
        _Damp ("Damp floor",Range(0,1))=0
        _Piping ("Metal trim",Range(0,1))=0
        _Glass ("Warm glass",Range(0,1))=0
        _Backing ("Original plaster",2D)="white" {}
        [Toggle(FADED_INK)] _Fresco ("Printed on wall",Float)=0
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
            Name "Workshop"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ FADED_INK
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "SurfaceDetail.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_Backing); SAMPLER(sampler_Backing);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _EmissionColor;
                half _Metallic, _Smoothness, _Damp, _Piping, _Glass;
            CBUFFER_END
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
                o.fog=ComputeFogFactor(o.pos.z);
                o.heat=(relief && any(v.heat!=v.uv) && any(v.heat!=v.dye))?v.heat:float2(0,0);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb;
                half3 fire=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv.xy).rgb*_EmissionColor.rgb;
                half3 eye=GetWorldSpaceNormalizeViewDir(i.world);
                half3 n=NormalizeNormalPerPixel(i.normal);
                paint=WornPaint(i.world,n,paint,1-_Glass);
                half grainHeight=InkHeight(paint);
                n=PaintNormal(i.world,n,grainHeight*(1-_Glass));
                half height=saturate(n.y*.48h+.52h);
                half rim=1-saturate(dot(n,eye));
                half3 dye=paint*_BaseColor.rgb;
                #if defined(FADED_INK)
                // World-lock the print to the plaster tile. Old ink breaks
                // where brick is exposed underneath and catches on the edge.
                half3 normalAxis=abs(n.x)>abs(n.z)?half3(sign(n.x),0,0):half3(0,0,sign(n.z));
                float2 wallUV=float2(dot(i.world,cross(half3(0,1,0),normalAxis)),i.world.y)*(72./384.);
                half3 backing=SAMPLE_TEXTURE2D(_Backing,sampler_Backing,wallUV).rgb;
                half3 cracks=SAMPLE_TEXTURE2D(_Backing,sampler_Backing,wallUV*2.67+.218).rgb;
                half exposed=smoothstep(.005h,.162h,backing.r-backing.g);
                half flake=smoothstep(.015h,.147h,cracks.r-cracks.g);
                half worn=saturate(exposed*.79h+flake*.36h);
                half wash=lerp(.706h,1.25h,saturate(backing.g*4.119h));
                dye=lerp(dye*wash,backing,.116h+worn*.86h);
                #endif
                // Worn enamel has broad diffuse reflections and cooler glancing edges.
                // Only the upturned plates keep a broken, elongated wet highlight.
                half damp=_Damp*saturate(n.y*1.1h);
                half fleck=saturate((paint.r-.026h)*9.7h);
                half phase=saturate(dot(dye,half3(.24h,.68h,.08h))*4.3h);
                half patina=lerp(.39h,1.56h,phase);
                half3 bounce=lerp(half3(.097h,.065h,.13h),half3(.291h,.273h,.426h),height);
                half folded=step(.02h,i.uv.z);
                half occlusion=lerp(1,lerp(.42h,1.04h,saturate(i.uv.z)),folded);
                #if defined(FADED_INK)
                    occlusion=1;
                #endif
                half rolled=saturate(i.uv.w)*folded*_Piping;
                // The wet floor, chipped paint and exposed steel have different finishes.
                half dry=_AbyssMatte*(1-_Glass);
                half steel=saturate(_Metallic*1.6h+rolled);
                half specGain=lerp(1,lerp(.12h+.16h*phase,.79h,steel),dry);
                half finish=FinishGain(grainHeight,steel);
                specGain*=finish;
                half wetGain=(1-.80h*dry)*finish;
                half sky=saturate(.31h*n.x+.62h*n.y-.19h*n.z+.34h);
                half3 cool=half3(.033h,.069h,.128h);
                half wear=saturate(.31h+phase*1.13h);
                // Wet, irregular patches reflect the roof in long streaks.
                half broken=saturate((paint.r+.61h*paint.b-.092h)*5.26h);
                half foot=lerp(.52h,1,smoothstep(.02h,.8h,i.world.y));
                half3 body=dye*bounce*lerp(foot,.92h,damp);
                body+=rim*rim*_Piping*half3(.033h,.083h,.163h)*patina*(.6h+height*.4h)*specGain;
                body+=cool*sky*sky*wear*(.043h+.55h*_Piping+.47h*rolled+.178h*damp*broken*wetGain);
                // The convex flange is worn to a warmer undercoat. Only the
                // bevels in a metal mesh carry the line and a moving glint.
                half3 side=SafeNormalize(cross(half3(0,1,0),eye));
                half3 high=SafeNormalize(.43h*eye-.58h*side+half3(0,.71h,0));
                body+=rolled*(dye+.115h)*(.135h+.665h*saturate(n.y))*half3(.90h,.47h,.23h);
                body+=rolled*pow(saturate(dot(n,high)),33.h)*half3(.174h,.232h,.264h);
                body+=damp*rim*rim*broken*half3(.036h,.047h,.083h)*wetGain;
                body*=occlusion;
                half3 direct=0;
                Light moon=GetMainLight(TransformWorldToShadowCoord(i.world));
                body+=moon.color*dye*(ShadeSteps(saturate(dot(n,moon.direction)+.16h))*ShadeSteps(moon.shadowAttenuation)*.83h);
                InputData inputData=(InputData)0;
                inputData.positionWS=i.world;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                #if defined(_ADDITIONAL_LIGHTS)
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
                        half incidence=dot(n,l.direction);
                        half diffuse=ShadeSteps(saturate(.17h+.84h*incidence));
                        half3 h=SafeNormalize(eye+l.direction);
                        half spot=saturate(dot(h,n));
                        half sheen=pow(spot,lerp(7.h,lerp(18.h,66.h,_Smoothness),min(1,finish)));
                        half streak=pow(spot,15.2h)*max(fleck,broken*.64h);
                        half3 reflected=2*dot(n,eye)*n-eye;
                        half alignment=dot(normalize(reflected.xz+half2(.0001h,0)),normalize(l.direction.xz+half2(0,.0001h)));
                        half scratch=pow(saturate(alignment),46.h)*pow(spot,3.8h)*broken;
                        half polished=saturate(.21h+_Metallic*1.26h);
                        half3 tint=lerp(half3(.087h,.083h,.092h),dye*1.27h+.14h,polished);
                        half3 gloss=tint*sheen*patina*(.31h+polished)*specGain;
                        gloss+=damp*half3(.68h,.52h,.46h)*(streak+.51h*scratch)*(.48h+rim*rim)*wetGain;
                        gloss+=rolled*(.058h+.087h*rim)*wear;
                        half3 light=l.color*(LightFalloff(min(4.5h,l.distanceAttenuation))*ShadeSteps(l.shadowAttenuation));
                        // Dark paint still catches a short warm bounce below the lip of a lamp.
                        direct+=light*(dye*(1.35h*diffuse+.115h)+gloss*saturate(incidence*6+.03h));
                    LIGHT_LOOP_END
                #endif
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    body*=ao.indirectAmbientOcclusion;
                    direct*=ao.directAmbientOcclusion;
                #endif
                half3 lit=body+direct/(1+.49h*direct)*lerp(.54h,1,occlusion);
                half facing=saturate(dot(n,eye));
                fire*=lerp(1,lerp(.56h,1.27h,facing),_Glass);
                fire+=_Glass*pow(facing,4)*paint*half3(1.48h,1.27h,.97h);
                half2 task=saturate(-i.heat);
                lit+=(task.x*half3(1.34h,.542h,.136h)+task.y*half3(.85h,.327h,.081h))*(dye+.115h)*occlusion;
                lit+=fire;
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
