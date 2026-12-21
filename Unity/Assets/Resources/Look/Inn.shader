Shader "Abyss/Inn"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hand painted albedo",2D)="white" {}
        [MainColor] _BaseColor ("Tint",Color)=(1,1,1,1)
        _Metallic ("Metal",Range(0,1))=0
        _Smoothness ("Polish",Range(0,1))=.22
        _Parquet ("Worn polished surface",Float)=0
        _Slate ("Grey blue stone",Float)=0
        _Keystone ("Facing stone",Float)=0
        _Glass ("Amber glass",Float)=0
        _Wool ("Rug",Float)=0
        _Neighbours ("Nearest four lanterns",3D)="" {}
        _Footprints ("Contact shadows",2D)="black" {}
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
            Name "By candlelight"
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
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE3D(_Neighbours); SAMPLER(sampler_Neighbours);
            TEXTURE2D(_Footprints); SAMPLER(sampler_Footprints);
            float4 _InnFlames[32];
            float4 _InnFinish;
            #include "SurfaceDetail.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _EmissionColor;
                half _Metallic, _Smoothness, _Parquet, _Slate, _Keystone, _Glass, _Wool;
            CBUFFER_END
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
                float3 p=i.world;
                half3 n=NormalizeNormalPerPixel(i.normal);
                half3 view=GetWorldSpaceNormalizeViewDir(p);
                half3 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb*_BaseColor.rgb;
                paint=WornPaint(p,n,paint,1-_Glass);
                half grainHeight=InkHeight(paint);
                n=PaintNormal(p,n,grainHeight*(1-_Glass));
                half cavity=lerp(.29h,1,saturate(i.uv.z));
                half grazing=1-saturate(dot(n,view));
                half upward=saturate(n.y);
                half tread=saturate((n.y-.93h)*17);
                half floorLevel=saturate(1-min(abs(p.y),abs(p.y+4.4f))*7)*tread;
                half wet=floorLevel*_Parquet;
                half2 shade=SAMPLE_TEXTURE2D(_Footprints,sampler_Footprints,(p.xz+float2(10,7))/float2(20,25)).rg;
                half contact=lerp(shade.r,shade.g,step(p.y,-2.h))*floorLevel;
                half chiselled=1-smoothstep(.964h,.999h,max(abs(n.x),max(abs(n.z),abs(n.y))));
                half edge=saturate(i.uv.w*1.1h+.12h)*chiselled;
                half fleck=saturate(dot(paint,half3(2.83h,1.3h,.88h)));
                half metal=saturate(_Metallic*2.35h);
                half dry=_AbyssMatte*(1-metal);
                half3 tint=lerp(half3(.361h,.452h,.765h),half3(.422h,.457h,.617h),_Slate);
                half3 body=paint*tint*(.62h+.38h*upward);
                body+=_Slate*half3(.0068h,.0051h,.0118h)*(.62h+.38h*upward);
                body+=_Slate*grazing*grazing*half3(.012h,.025h,.064h)*(1-.61h*dry);
                body+=_Wool*paint*.27h;
                half3 bevel=half3(.047h,.018h,.019h);
                bevel+=_Slate*half3(-.037h,.019h,.073h);
                body+=edge*(.47h+fleck)*bevel*(.56h+.6h*upward);
                // Nickel-blue returns on the inward face of the slate arch.
                half cold=saturate((p.x+.9h)*.59h)*saturate((n.y-n.x)*.83h+.29h);
                body+=_Keystone*half3(.014h,.226h,.411h)*cold*(edge+.164h*grazing);
                body+=metal*half3(.207h,.092h,.031h)*grazing*grazing*(.26h+upward);

                half3 shine=0;
                half3 reflected=2*dot(n,view)*n-view;
                float3 local=(p+float3(11,5,7))/float3(22,10,26);
                int4 ids=(int4)round(SAMPLE_TEXTURE3D_LOD(_Neighbours,sampler_Neighbours,local,0)*255);
                half2 track=normalize(reflected.xz+half2(.0001h,0));
                half breakup=saturate(.38h+(fleck-.45h)*2.65h);
                // Only the lighter, worn grain picks up a faint reflection.
                half finish=FinishGain(grainHeight,metal);
                half specGain=lerp(1,.08h+.21h*breakup,dry)*finish;
                half flux=0;
                [unroll] for(int j=0;j<4;j++)
                {
                    float4 source=_InnFlames[clamp(ids[j],0,31)];
                    float3 delta=source.xyz-p;
                    float dist2=max(.001f,dot(delta,delta));
                    half3 axis=delta*rsqrt(dist2);
                    half fade=saturate(1-dist2*.067h);
                    half spill=source.w*fade*fade/(.199h+dist2);
                    half incidence=saturate(.139h+.864h*dot(n,axis));
                    flux+=spill*(.181h+.89h*incidence);
                    half glint=pow(saturate(dot(axis,reflected)),lerp(6.h,19.h,min(finish,1)));
                    half lineUp=saturate(dot(track,normalize(axis.xz+half2(0,.0001h))));
                    half streak=pow(lineUp,56.h)*pow(saturate(dot(axis,reflected)*.77h+.23h),4.3h);
                    half catchLight=(glint*.49h+streak*.702h)*wet*(.183h+breakup*1.23h)*_InnFinish.y;
                    half falloff=saturate(1-dist2*.032h);
                    shine+=half3(1,.201h,.012h)*(source.w*falloff*falloff*incidence)*
                        (catchLight*(1.027h+grazing)+metal*glint*.69h+edge*glint*.156h);
                }
                half3 amber=half3(1,.249h,.028h);
                half3 pigment=lerp(paint,paint.rrr,.45h*_Slate);
                half3 pool=amber*LightFalloff(flux)*_InnFinish.x*(pigment*1.364h+.061h+fleck*.058h+edge*.226h);
                body+=edge*_Slate*half3(.047h,.083h,.16h)*cold;
                body+=pool/(1+.38h*pool);

                Light moon=GetMainLight(TransformWorldToShadowCoord(p));
                body+=moon.color*paint*(.137h+.61h*ShadeSteps(saturate(dot(n,moon.direction))))*ShadeSteps(moon.shadowAttenuation);
                InputData inputData=(InputData)0;
                inputData.positionWS=p;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                half3 direct=0;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint count=GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l=GetAdditionalLight(lightIndex,p,half4(1,1,1,1));
                        half3 h=SafeNormalize(view+l.direction);
                        half tilting=ShadeSteps(saturate(dot(n,l.direction)+.079h));
                        half gloss=pow(saturate(dot(h,n)),lerp(9.h,lerp(33.h,79.h,metal),min(finish,1)));
                        half3 light=l.color*(LightFalloff(min(4.8h,l.distanceAttenuation))*ShadeSteps(l.shadowAttenuation));
                        half3 edgePaint=(paint+half3(.282h,.126h,.067h))*edge*.396h;
                        half3 lacquer=(paint*.19h+.031h)*(wet*breakup+metal*1.95h+edge*.38h);
                        direct+=light*tilting*(pigment*(.93h+.34h*_Wool)+edgePaint+gloss*lacquer*specGain);
                    LIGHT_LOOP_END
                #endif
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    body*=ao.indirectAmbientOcclusion;
                    direct*=ao.directAmbientOcclusion;
                #endif
                half3 lit=body+direct/(1+.633h*direct)+shine*specGain;
                lit*=cavity*(1-.89h*contact);
                if(_Glass>.5h)
                {
                    float f=_InnFlames[clamp(ids[0],0,31)].w;
                    float2 uv=i.uv.xy;
                    uv.x+=sin(uv.y*4.83+_Time.y*4.56+p.x)*(uv.y*.079);
                    uv.y+=sin(_Time.y*5.25+p.z*2.1)*.063*uv.y;
                    half3 core=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,clamp(uv,.012,.988)).rgb;
                    lit=core*half3(5.42h,2.832h,.686h)*f*(1-.54h*grazing*grazing);
                }
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
