#ifndef ABYSS_PAINTED_INCLUDED
#define ABYSS_PAINTED_INCLUDED

#include "SurfaceDetail.hlsl"

// Broad values first. Local lamps describe the room. A soft cool edge picks the silhouette
// out of the dark, and a narrow warm gloss belongs only to vitreous paint or metal.
half3 WorkshopLamp(Light l,half3 n,half3 eye,half3 pigment,half smoothness,half metal,half lint,half specGain)
{
    half3 h=SafeNormalize(eye+l.direction);
    half tilt=dot(n,l.direction);
    half light=ShadeSteps(saturate((tilt+.14h)*.878h));
    half gloss=pow(saturate(dot(h,n)),lerp(11.h,95.h,smoothness));
    half3 spec=lerp(half3(.048h,.046h,.049h),pigment+.12h,metal);
    half3 attenuation=l.color*(LightFalloff(min(4.0h,l.distanceAttenuation))*ShadeSteps(l.shadowAttenuation));
    return attenuation*(pigment*light*(1-.46h*metal)+
        gloss*spec*specGain*saturate(tilt*7+.02h)*(.69h+smoothness)*(1-.66h*lint));
}

half3 PaintWorkshop(float3 p,float4 clip,half3 n,half3 view,half3 paint,half3 fire,
    half metal,half polish,half plush,half cavity,half wear,half key,half piping)
{
    // Keep fine scratches out of the relief gradient on close-up props.
    half grainHeight=InkHeight(paint);
    paint=WornPaint(p,n,paint,.68h);
    n=PaintNormal(p,NormalizeNormalPerPixel(n),grainHeight);
    half3 up=half3(0,1,0);
    half3 side=SafeNormalize(cross(up,view));
    half3 ceiling=SafeNormalize(cross(view,side));
    half ndv=saturate(dot(n,view));
    half across=dot(n,side);
    half slope=dot(n,ceiling);
    half height=saturate(n.y*.47h+.54h);
    half sheen=1-ndv;
    half rim=sheen*sheen;
    // Break up camera-facing highlights with painted wear. Keep the metal trim distinct.
    half alloy=saturate(metal*2.35h);
    half dry=_AbyssMatte*(1-alloy);
    half specGain=lerp(1,lerp(.13h+.17h*wear,.83h,alloy),_AbyssMatte);
    half finish=FinishGain(grainHeight,alloy);
    specGain*=finish;
    polish*=min(1.h,finish)*(1-.62h*dry);
    half broad=saturate(dot(n,SafeNormalize(view*.65h+ceiling*.69h+side*.36h)));
    half3 dyed=paint*lerp(half3(.97h,.946h,1.04h),half3(1.09h,1.035h,.976h),height);
    half3 tone=lerp(half3(.116h,.092h,.154h),half3(.289h,.284h,.362h),height);
    tone+=SampleSH(n)*.33h;
    tone+=broad*broad*half3(.541h,.418h,.318h)*key;
    half3 reflected=dyed*tone;
    half3 direct=0;
    float4 shadowCoord=TransformWorldToShadowCoord(p);
    Light sun=GetMainLight(shadowCoord);
    direct+=WorkshopLamp(sun,n,view,dyed,polish,metal,plush,specGain);
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData=(InputData)0;
        inputData.positionWS=p;
        inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(clip);
        uint count=GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(count)
            Light lamp=GetAdditionalLight(lightIndex,p,half4(1,1,1,1));
            direct+=WorkshopLamp(lamp,n,view,dyed,polish,metal,plush,specGain);
        LIGHT_LOOP_END
    #endif
    // Keep detail under a lamp even when several lights overlap the same triangle.
    reflected+=direct/(1+direct*.305h);
    half3 tangent=lerp(half3(.235h,.141h,.435h),half3(.052h,.476h,.92h),across*.5h+.5h);
    half accent=pow(saturate(.89h*abs(across)+slope*.696h+.13h),2);
    half upper=saturate(slope*.83h+.65h);
    half3 aura=tangent*(.45h+paint*1.04h)*accent*upper;
    half keyband=pow(saturate(dot(n,SafeNormalize(view*.72h+ceiling*.645h+side*.31h))),34);
    half blueband=pow(saturate(dot(n,SafeNormalize(view*.30h+ceiling*.62h-side*.75h))),14);
    half cut=lerp(.044h,.14h,plush);
    half3 bright=keyband*half3(1,.796h,.544h)+blueband*half3(.414h,.59h,1);
    bright*=(.018h+.53h*metal+.066h*polish+wear*.106h);
    half3 flank=aura*(rim*(.285h+cut)+rim*rim*.625h)*piping;
    half3 fuzz=dyed*sheen*(.16h+.49h*upper)*plush;
    // The cloth has a warm upper bevel, a cool cut edge on the opposite
    // side and light-catching fibres above the terminator.
    half edgeKey=pow(saturate(dot(n,SafeNormalize(ceiling*.781h+side*.54h-view*.084h))),5.4h);
    half edgeFill=pow(saturate(dot(n,SafeNormalize(ceiling*.418h-side*.907h+view*.073h))),7.6h);
    half3 gilded=edgeKey*half3(1.47h,.584h,.204h);
    half3 aqua=edgeFill*half3(.163h,.393h,.991h);
    half band=(.088h+.243h*plush+.24h*metal+wear*.142h);
    half3 trim=flank*.923h+(gilded+aqua)*(band+rim*.591h)*piping;
    half3 colour=reflected+trim*(1-.46h*dry)+bright*specGain+fuzz;
    colour+=edgeKey*dyed*half3(.98h,.834h,.616h)*key;
    colour*=lerp(half3(.324h,.224h,.341h),half3(1.03h,1.017h,1.015h),cavity);
    // Emission is independent of the local value gradient and the wear mask.
    return colour+fire;
}
#endif
