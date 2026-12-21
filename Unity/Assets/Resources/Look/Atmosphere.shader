Shader "Abyss/Atmosphere"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        float3 BoundHDR(float3 c)
        {
            // Compress the peak with one factor so that orange fire keeps its hue.
            c=clamp(c,0,160);
            float peak=max(c.x,max(c.y,c.z));
            float hot=max(0,peak-.67);
            return c*((min(peak,.67)+hot/(1+.53*hot))/max(.000001,peak));
        }

        half4 SafeLight(Varyings i) : SV_Target
        {
            float4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
            return half4(BoundHDR(color.rgb),color.a);
        }
        int _Spills;
        float4 _SpillSites[3],_SpillColors[3];
        float3 SpellReflection(float3 p,float3 surface)
        {
            float3 color=0;
            if(_Spills==0)return surface;
            float3 dx=ddx(p);
            float3 dy=ddy(p);
            float3 n=SafeNormalize(cross(dx,dy));
            float3 view=SafeNormalize(_WorldSpaceCameraPos-p);
            n*=dot(n,view)<0?-1:1;
            float3 r=reflect(-view,n);
            float luma=dot(surface,float3(.21,.72,.07));
            float speck=saturate((luma-.014)*9.14);
            [loop] for(int k=0;k<_Spills;k++)
            {
                float4 source=_SpillSites[k];
                float4 tint=_SpillColors[k];
                float3 d=source.xyz-p;
                float sqr=max(dot(d,d),.00001);
                float3 direction=d*rsqrt(sqr);
                float attenuation=saturate(1-sqr*source.w);
                attenuation*=attenuation;
                float facing=saturate(.31+.69*dot(n,direction));
                float shoulder=saturate(dot(r,direction));
                float glitter=pow(shoulder,12)*(.21+.55*speck);
                float base=.26+.82*saturate(luma*3);
                float3 diffuse=base*(.146+.54*surface+speck*.128)*(.38+.621*facing);
                float hot=saturate(1-sqr*source.w*6.4);
                color+=tint.rgb*tint.w*attenuation*(diffuse+glitter+.144*hot*facing);
            }
            return surface+color/(1+color*.87);
        }
        int _Tufts;
        float4 _ContactRay;
        float _HeightFog;

        // March 18 cm toward the main light. Reject silhouettes across large depth gaps.
        float TraceContact(float3 p)
        {
            float4 from=TransformWorldToHClip(p);
            float4 stepCS=mul(UNITY_MATRIX_VP,float4(_ContactRay.xyz*.03,0));
            float shadow=0;
            [unroll] for(int j=1;j<=6;j++)
            {
                float4 pointCS=from+stepCS*j;
                float2 uv=ComputeScreenPos(pointCS).xy/max(pointCS.w,.001);
                float depth=LinearEyeDepth(SampleSceneDepth(saturate(uv)),_ZBufferParams);
                float gap=pointCS.w-depth;
                float hit=smoothstep(.011,.026,gap)*(1-smoothstep(.058,.112,gap));
                if(all(uv>0) && all(uv<1))shadow=max(shadow,hit*(1-.105*j));
            }
            return shadow;
        }
        float ContactLight(float3 p,float distanceToEye)
        {
            float shadow=0;
            [branch] if(_ContactRay.w>0 && distanceToEye<14)shadow=TraceContact(p);
            return 1-.39*shadow*(1-smoothstep(7,14,distanceToEye));
        }
        float4 _GlowStart[3],_GlowEnd[3];
        float Lantern(float3 origin,float3 direction,float depth,float4 source,float4 aim);
        half4 Hearth(Varyings i) : SV_Target
        {
            float4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
            float z=SampleSceneDepth(i.texcoord);
            #if !UNITY_REVERSED_Z
            z=lerp(UNITY_NEAR_CLIP_VALUE,1,z);
            #endif
            float3 p=ComputeWorldSpacePosition(i.texcoord,z,UNITY_MATRIX_I_VP);
            float3 ray=p-_WorldSpaceCameraPos;
            float dist=max(.001,length(ray));
            color.rgb*=ContactLight(p,dist);
            float air=0;
            [loop] for(int k=0;k<_Tufts;k++)
                air+=Lantern(_WorldSpaceCameraPos,ray/dist,dist,_GlowStart[k],_GlowEnd[k]);
            return half4(BoundHDR(SpellReflection(p,color.rgb)+air*float3(1,.51,.21)),color.a);
        }
        float Lantern(float3 origin,float3 direction,float depth,float4 source,float4 aim)
        {
            float3 relative=source.xyz-origin;
            float ray=dot(direction,relative);
            if(source.w<.0002 || ray>depth+4.8 || ray< -4.8)return 0;
            // Dust covers the volume of the cone, and stops at the wall, floor or pawn.
            float3 nearest=relative-direction*clamp(ray,0,depth);
            float focus=dot(nearest,nearest);
            if(focus>36)return 0;
            // Integrate light around the point where the camera ray passes
            // closest to the cone axis. Fixed metre steps would cut concentric
            // dark bands through thin beams as the viewer moved.
            float projection=dot(direction,aim.xyz);
            float slope=max(.03,1-projection*projection);
            float along=(projection*ray-dot(aim.xyz,relative))/slope;
            float beamHeight=clamp(along,.02,aim.w);
            float at=ray+beamHeight*projection;
            float width=.11+.39*beamHeight;
            float3 offset=relative+aim.xyz*beamHeight-direction*at;
            float side=dot(offset,offset);
            float mask=exp2(-2.2*side/(width*width));
            float extent=width*rsqrt(slope);
            float clipFront=smoothstep(at-extent,at+extent,min(at+extent,depth))*saturate(at);
            float cone=mask*clipFront*smoothstep(-.05,.42,along)*
                saturate((aim.w+.48-along)*.62)/(1+.54*beamHeight+.13*beamHeight*beamHeight);
            float halo=(exp2(-focus*9.5)+.19*exp2(-focus*1.52))*
                smoothstep(ray-.41,ray+.154,depth)*saturate(ray);
            return (cone*1.18+halo*1.92)*source.w;
        }

        half4 Steam(Varyings i) : SV_Target
        {
            float2 uv=i.texcoord;
            float4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
            float z=SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            z=lerp(UNITY_NEAR_CLIP_VALUE,1,z);
            #endif
            float3 p=ComputeWorldSpacePosition(uv,z,UNITY_MATRIX_I_VP);
            float3 ray=p-_WorldSpaceCameraPos;
            float dist=length(ray);
            color.rgb*=ContactLight(p,dist);
            // Long, slow sheets of cool haze along the floor, fixed in world space.
            float t=_Time.y*.17;
            float wave=sin(p.x*.92+p.z*.47+t)+.38*sin(p.z*1.35-p.x*1.51-.69*t);
            float shelf=saturate(1.0-.76*p.y+.23*wave);
            float mist=smoothstep(1.1,10.5,dist)*(.034+_HeightFog*.342*shelf*shelf);
            float farHaze=smoothstep(5,28,dist)*.45;
            float3 haze=lerp(float3(.019,.039,.065),float3(.013,.019,.042),saturate(p.y*.487));
            float3 c=BoundHDR(SpellReflection(p,color.rgb));
            float luma=dot(c,float3(.21,.72,.07));
            float low=1-smoothstep(.02,.49,luma);
            float amber=smoothstep(.001,.043,c.r-c.b);
            float3 shadows=lerp(luma.xxx,c,.88)*float3(.88,.93,1.02);
            c=lerp(c,shadows,(1-amber)*low*smoothstep(.32,2.4,dist));
            c=lerp(c,haze,(mist+farHaze)*(.31+.69*low));
            // Preserve a faint indigo bounce in the unlit portions between pools.
            c+=float3(.002,.00345,.0062)*low*smoothstep(.15,2.4,dist);
            float air=0;
            float3 unitRay=ray/max(.001,dist);
            [loop] for(int k=0;k<_Tufts;k++)
                air+=Lantern(_WorldSpaceCameraPos,unitRay,dist,_GlowStart[k],_GlowEnd[k]);
            c+=air*float3(1,.436,.148)*(.27+.73*low);
            return half4(c,color.a);
        }
        float4 _Print, _Optics;
        float4x4 _LastVP;
        float _Shutter;
        float Noise(float2 p)
        {
            float3 h=frac(p.xyx*float3(.1031,.103,.0973));
            h+=dot(h,h.yzx+33.33);
            return frac((h.x+h.y)*h.z);
        }
        float3 ViewColor(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture,sampler_LinearClamp,uv,0).rgb;
        }
        float2 Motion(float2 uv)
        {
            float z=SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            z=lerp(UNITY_NEAR_CLIP_VALUE,1,z);
            #endif
            float3 p=ComputeWorldSpacePosition(uv,z,UNITY_MATRIX_I_VP);
            float4 last=mul(_LastVP,float4(p,1));
            if(last.w<=.001)return 0;
            float2 prev=last.xy/last.w;
            #if UNITY_UV_STARTS_AT_TOP
            prev.y=-prev.y;
            #endif
            float2 offset=(prev*.5+.5-uv)*_Shutter;
            return offset*min(1,.028/max(.00001,length(offset)));
        }
        half4 CameraPrint(Varyings i) : SV_Target
        {
            float2 uv=i.texcoord;
            float2 sq=uv*2-1;
            float radius=dot(sq,sq);
            // Barrel distortion stays within the source image, including corners.
            uv-=sq*(radius*.044*_Optics.y);
            float drift=0;
            if(_Optics.z>0)
            {
                // Narrow tracking bands displace samples, never flash the entire frame.
                float t=_Time.y;
                float band=frac(uv.y*.8+t*.27);
                drift=(1-smoothstep(.017,.077,abs(band-.5)))*_Optics.z;
                uv.x+=drift*(.014+.019*(Noise(float2(floor(uv.y*95),floor(t*13)))-.5));
            }
            float2 size=_BlitTexture_TexelSize.zw;
            float2 cell=floor(uv*size);
            if(_Print.x>0)
            {
                float rows=_Print.x==1?540.:_Print.x==2?270.:150.;
                float block=max(2,round(size.y/rows));
                cell=floor(uv*size/block);
                // Partial snapping keeps thin details visible even with two-pixel blocks.
                float snap=_Print.x==1?.45:_Print.x==2?.78:1.;
                uv=lerp(uv,(cell+.5)*block/size,snap);
            }
            float3 c=ViewColor(uv);
            [branch] if(_Shutter>0)
            {
                float2 v=Motion(uv);
                c=(c+ViewColor(uv+v*.25)+ViewColor(uv+v*.5)+ViewColor(uv+v*.75)+ViewColor(uv+v))*.2;
            }
            [branch] if(_Optics.x>0)
            {
                float2 delta=sq*radius*.0027;
                c.r=lerp(c.r,ViewColor(uv+delta).r,.8);
                c.b=lerp(c.b,ViewColor(uv-delta).b,.8);
            }
            c*=1-.24*drift;
            if(any(_Print.yzw>0))
            {
                // Quantise in a perceptual space to preserve the darkest steps.
                float3 ink=sqrt(max(c,0));
                if(_Print.z>0 || _Print.w>0)
                {
                    static const float bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
                    uint2 pixel=(uint2)cell & 3u;
                    float d=((bayer[pixel.x+4*pixel.y]+.5)/16-.5)*_Print.z;
                    float count=_Print.w>0?14:32;
                    float3 quantized=floor(ink*count+.5+d)/count;
                    ink=lerp(ink,quantized,_Print.w>0?.81:.72);
                }
                if(_Print.y>0)
                    ink+=(Noise(cell+floor(_Time.y*24))-.5)*.021*_Print.y;
                ink=max(0,ink);
                c=ink*ink;
            }
            return half4(min(c,2.6),1);
        }
        ENDHLSL
        Pass
        {
            Name "Comfort"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SafeLight
            ENDHLSL
        }
        Pass
        {
            Name "Workshop"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Steam
            ENDHLSL
        }
        Pass
        {
            Name "Spill"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Hearth
            ENDHLSL
        }
        Pass
        {
            Name "CameraPrint"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment CameraPrint
            ENDHLSL
        }
    }
}
