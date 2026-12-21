#ifndef ABYSS_SURFACE_DETAIL
#define ABYSS_SURFACE_DETAIL
half _AbyssMatte;
half4 _SurfaceDetail; // roughness, relief, stepped lighting, detail maps
TEXTURE2D(_AbyssWear);
SAMPLER(sampler_AbyssWear);

// Object-space projection follows moving props and does not rely on an atlas UV scale.
half3 SampleWear(float3 p,half3 n,half3 paint)
{
    float3 q=TransformWorldToObject(p)*1.42;
    half3 w=abs(TransformWorldToObjectNormal(n));
    w*=w; w*=w;
    w/=max(.001h,w.x+w.y+w.z);
    half3 wear=SAMPLE_TEXTURE2D(_AbyssWear,sampler_AbyssWear,q.yz).rgb*w.x
              +SAMPLE_TEXTURE2D(_AbyssWear,sampler_AbyssWear,q.xz).rgb*w.y
              +SAMPLE_TEXTURE2D(_AbyssWear,sampler_AbyssWear,q.xy).rgb*w.z;
    half grain=(wear.r-.5h)*.59h;
    return paint*(1+grain-.39h*wear.g)+(.026h+.43h*paint)*wear.b;
}
half3 WornPaint(float3 p,half3 n,half3 paint,half strength)
{
    half3 result=paint;
    [branch] if(_SurfaceDetail.w>.5)result=lerp(paint,SampleWear(p,n,paint),strength);
    return result;
}

// Use the original painted values as height and wear maps, including texture arrays.
// Screen derivatives follow the actual object surface without requiring FBX tangents.
half InkHeight(half3 pigment)
{
    return sqrt(max(0,dot(pigment,half3(.28h,.61h,.11h))));
}
half3 PaintNormal(float3 p,half3 normal,half height)
{
    float3 dx=ddx(p),dy=ddy(p);
    float3 a=cross(dy,normal),b=cross(normal,dx);
    float det=dot(dx,a);
    float3 slope=(ddx(height)*a+ddy(height)*b)*sign(det)/max(1e-8,abs(det));
    // 8 mm of relief at full contrast, limited on grazing faces and UV seams.
    slope*=.012*_SurfaceDetail.y;
    slope*=rsqrt(1+dot(slope,slope)*5);
    return SafeNormalize(normal-slope);
}
half FinishGain(half height,half metal)
{
    half polished=smoothstep(.15h,.54h,height+metal*.11h);
    return lerp(1,lerp(.08h,1.65h,polished),_SurfaceDetail.x);
}
// Quantize the falloff in addition to the incidence angle. This keeps light
// bands visible on broad flat floors even at constant surface orientation.
half LightFalloff(half intensity)
{
    half value=sqrt(max(0,intensity))*4;
    half band=floor(value)+smoothstep(.425h,.575h,frac(value));
    return lerp(intensity,band*band*.0625h,.8h*_SurfaceDetail.z);
}
half ShadeSteps(half value)
{
    half band=value*4;
    half stepped=(floor(band)+smoothstep(.42h,.58h,frac(band)))*.25h;
    return lerp(value,stepped,.86h*_SurfaceDetail.z);
}
#endif
