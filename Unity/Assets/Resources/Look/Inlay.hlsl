#ifndef ABYSS_INLAY_INCLUDED
#define ABYSS_INLAY_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Painted.hlsl"

TEXTURE2D_ARRAY(_Paint); SAMPLER(sampler_Paint);
#ifndef FIRE_BOWL
TEXTURE2D_ARRAY(_Grain); SAMPLER(sampler_Grain);
#endif

struct StaffVertex
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 pattern : TEXCOORD0;
    half2 relief : TEXCOORD1;
    half4 alloy : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Enamelled
{
    float4 pos : SV_POSITION;
    float3 world : TEXCOORD0;
    half3 normal : TEXCOORD1;
    float4 pattern : TEXCOORD2;
    half3 mask : TEXCOORD3;
    half4 alloy : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
Enamelled Alloy(StaffVertex v)
{
    Enamelled o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v,o);
    VertexPositionInputs pos=GetVertexPositionInputs(v.vertex.xyz);
    o.pos=pos.positionCS;
    o.world=pos.positionWS;
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.pattern=v.pattern;
    o.alloy=v.alloy;
    #ifdef FIRE_BOWL
    o.mask=half3(1,.17h,ComputeFogFactor(o.pos.z));
    #else
    o.mask=half3(v.relief,ComputeFogFactor(o.pos.z));
    #endif
    return o;
}

half4 Inlay(Enamelled i):SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    float4 tile=i.pattern;
    half3 paint=SAMPLE_TEXTURE2D_ARRAY(_Paint,sampler_Paint,tile.xy,max(tile.z,0)).rgb;
    #ifndef FIRE_BOWL
    half3 wood=SAMPLE_TEXTURE2D_ARRAY(_Grain,sampler_Grain,tile.xy,max(-tile.z-1,0)).rgb;
    if(tile.z<-.5)paint=wood;
    // The rolling meniscus must remain legible through two layers of glass.
    if(i.alloy.w>.003h)
    {
        half3 mediumPaint=SAMPLE_TEXTURE2D_ARRAY_LOD(_Paint,sampler_Paint,tile.xy,max(tile.z,0),3.8).rgb;
        paint=lerp(paint,mediumPaint,i.alloy.w);
    }
    #endif
    half3 view=GetWorldSpaceNormalizeViewDir(i.world);
    half3 n=NormalizeNormalPerPixel(i.normal);
    half3 x=SafeNormalize(cross(half3(0,1,0),view));
    half3 y=cross(view,x);
    half metal=i.alloy.x;
    half polish=i.alloy.y;
    half leather=i.alloy.z;
    half cavity=i.mask.x>.02h?saturate(i.mask.x):1;
    half wear=saturate(i.mask.y);
    half plate=smoothstep(.138h,.32h,metal);
    half bronze=smoothstep(.036h,.361h,paint.r-paint.b)*plate;
    // Warm faces, cool steel in the return plane and a very tight white
    // reflection along the turned edge of each ferrule.
    half across=dot(n,x);
    half slope=dot(n,y);
    half grazing=1-saturate(dot(n,view));
    half3 hot=paint*tile.w;
    half key=1.18h+plate*.29h;
    half3 lit=PaintWorkshop(i.world,i.pos,n,view,paint,hot,metal,polish,leather,cavity,wear,key,1.04h+plate*.197h);
    half broad=saturate(.31h-.65h*across+.618h*slope);
    half lobe=pow(saturate(dot(n,SafeNormalize(.96h*view-.223h*x+.349h*y))),57);
    half box=pow(saturate(1-abs(across+.366h-.276h*slope)),18)*saturate(.84h+.69h*slope);
    half lower=pow(saturate(dot(n,SafeNormalize(-y*.756h+view*.58h+x*.247h))),3);
    half3 faint=lerp(half3(.051h,.047h,.071h),half3(.22h,.077h,.015h),bronze);
    half3 reflected=lerp(half3(.52h,.676h,.987h),half3(1.34h,.641h,.126h),bronze);
    half relief=.42h+.57h*cavity;
    half3 band=reflected*(box*(.227h+.214h*polish)+lobe*(.274h+wear*.42h));
    lit+=plate*relief*(band+faint*(.16h+.63h*lower+.22h*broad)+paint*(.046h+.22h*broad));
    lit+=plate*reflected*(wear*.055h+.05h*grazing*grazing)*relief;
    lit.gb*=lerp(half2(1,1),half2(.864h,.602h),bronze);
    lit+=leather*half3(.032h,.016h,.032h)*(.295h+.74h*lower);
    // Painted spiral and foil insets retain their local colour in shadow.
    half opal=smoothstep(.55h,.68h,polish)*(1-plate);
    half3 inner=paint*(grazing*.19h+.54h*lower+.24h*saturate(-across));
    lit+=inner*opal*(.53h+tile.w*.48h);
    lit+=opal*half3(.942h,.891h,.69h)*lobe*lobe*.392h;
    return half4(MixFog(lit,i.mask.z),1);
}
#endif
