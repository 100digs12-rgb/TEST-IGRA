vec3 albedo(int tile, vec2 uv) {
    ivec2 origin, extent;
    if (tile >= 128) {
        int idx = tile-128;
        origin = ivec2((idx%24)*64,768+(idx/24)*512);
        extent = ivec2(64,512);
    } else {
        origin = ivec2((tile%16)*96,(tile/16)*96);
        extent = ivec2(96);
    }
    ivec2 px = origin + ivec2(fract(uv)*vec2(extent));
    vec3 c = texelFetch(atlas,px,0).rgb;
    return c*c;
}

vec3 sheen(vec3 P, vec3 ray, vec3 emitter, vec3 color, float rough) {
    vec3 D=emitter-P;
    float l2=dot(D,D);
    float h=max(.0,dot(ray,D)*inversesqrt(l2+.0001));
    float spec=1./(1.+(1.-h)*rough);
    return (spec*spec)*(3.6/(l2+1.3))*color;
}

vec3 gemColor(int idx) {
    if (idx==1) return vec3(.015,.194,1.);
    if (idx==2) return vec3(.014,.962,.146);
    if (idx==3) return vec3(.536,.024,.944);
    if (idx==4) return vec3(1.,.276,.006);
    return vec3(1.,.015,.026);
}

void main() {
    vec3 P=worldP;
    vec3 V=normalize(eyeClock.xyz-P);
    vec3 N=normalize(normalV);
    if (!gl_FrontFacing) N=-N;
    vec3 R=reflect(-V,N);
    float rim=1.-clamp(dot(V,N),0.,1.);
    float power=surface.y*paint.z;
    float metal=surface.x;
    float alpha=surface.z*paint.y;
    float kind=surface.w;
    bool crystal=abs(kind-2.)<.1;
    bool avatar=kind<-.01 || abs(kind-6.)<.1;
    vec3 base=albedo(int(coordV.z+.5),coordV.xy);
    if (kind<-.01) {
        base=teamLight.rgb*kind*kind + vec3(.006,.009,.017);
        power+=.44*(-kind);
    }
    if (paint.w>.5) {
        vec3 g=gemColor(int(paint.w+.5));
        base=g*(.52+.71*max(base.r,max(base.g,base.b)));
    }
    float t=eyeClock.w;
    bool portrait=abs(passData.y-1.)<.1;
    bool hands=passData.y>1.5;
    bool hall=P.z>-.13;
    vec3 probe=(P+N*.143-PROBE_LOW)*PROBE_SCALE;
    vec4 light=texture(fieldA,probe);
    vec4 rays=texture(fieldB,probe);
    vec3 flux=12.*light.rgb*light.rgb;
    vec3 toward=rays.rgb*2.-1.;
    float vis=light.a;
    float fire=1.+rays.a*(.21*sin(t*9.1)+.094*sin(t*21.73)+.071*sin(t*37.64+P.x*.27));
    float facing=dot(N,toward);
    vec3 fill=hall?vec3(.105,.075,.146):vec3(.048,.076,.155);
    float shadow=vis;
    float bodyDistance=dot(P.xy-playerPos.xy,P.xy-playerPos.xy);
    if (P.z<playerPos.z+.15 && P.z>playerPos.z-.43 && bodyDistance<1.)
        shadow*=1.-.61*exp(-bodyDistance*4.65)*smoothstep(-.05,.82,N.z);
    vec3 irradiance=fire*flux*(.763+.626*facing+.17*max(.0,N.z));
    vec3 H=normalize(V+toward+vec3(.00002,.0,.001));
    float spec=pow(max(0.,dot(H,N)),mix(17.,46.,metal))*.77;
    vec3 diffuse=base*(fill+irradiance*1.14)*(.4+.6*shadow);
    vec3 accents=vec3(.0);
    if (portrait) {
        vec3 sun=normalize(vec3(-.5,-.88,1.08));
        vec3 accent=normalize(vec3(.83,.46,.74));
        vec3 studio=vec3(.399,.36,.484)+vec3(1.05,.918,.793)*max(0.,dot(N,sun));
        diffuse=base*studio;
        accents=vec3(.953,.494,.125)*pow(max(0.,dot(N,accent)),1.6)*(.32+.45*rim)
          +vec3(.093,.27,.39)*rim*rim;
        spec=.494*pow(max(0.,dot(N,normalize(sun+V))),28.);
        flux=vec3(.96,.75,.606);
        shadow=1.;
    } else {
        if (avatar || hands) diffuse+=base*(.23+.32*max(.0,dot(N,V)));
        if (metal>.12) {
            float band=max(.0,sin(5.3*R.z+.63*R.x));
            diffuse+=base*(.114+.171*band*band)*metal;
            accents+=metal*(base+vec3(.21))*(rim*rim*.53+.141*band);
        }
        if (N.z>.86 && P.z<.017 && P.z>-.075 && abs(kind-1.)<.1) {
            vec3 amber=vec3(1.,.257,.036);
            vec3 torch=vec3(1.,.15,.016);
            vec3 reflected=vec3(.0);
            float rough=110.+55.*base.g;
            reflected+=sheen(P,R,vec3(-6.48,5.,.97),torch*1.83*fire,37.);
            reflected+=sheen(P,R,vec3(-.99,5.91,2.38),amber,rough);
            reflected+=sheen(P,R,vec3(3.63,5.91,2.38),amber,rough);
            reflected+=sheen(P,R,vec3(-4.59,5.91,2.52),amber,rough);
            reflected+=sheen(P,R,vec3(1.25,8.,2.46),amber,rough);
            reflected+=sheen(P,R,vec3(5.07,5.12,1.69),vec3(.55,.17,.56),64.);
            reflected+=sheen(P,R,vec3(7.13,3.98,1.32),amber,rough);
            reflected+=sheen(P,R,vec3(7.13,-1.62,1.57),vec3(.09,.39,.85),rough);
            for (int j=0;j<4;j++) {
                float y=-4.65+float(j)*3.42;
                reflected+=sheen(P,R,vec3(sign(R.x)*9.1,y,2.47),amber,rough);
                reflected+=sheen(P,R,vec3(-8.62+float(j)*4.73,-5.98,2.47),amber,rough);
            }
            accents+=reflected*shadow*(.26+rim*.724)*(.61+base.r*1.57);
        }
        if (crystal) {
            accents+=vec3(.17,.39,.66)*rim*rim+vec3(.23)*max(.0,sin(10.3*R.z))*.42;
            if (alpha<.9) alpha=min(.92,alpha+.48*rim*rim);
        }
        if (paint.x>.01) {
            float edge=.10+rim*rim*.85;
            accents+=vec3(1.,.719,.21)*edge*(.86+.14*sin(t*6.))*paint.x;
        }
    }
    float gloss=mix(.036,.83,metal);
    if (crystal) gloss=.54;
    if (abs(kind-4.)<.1)gloss=.009;
    vec3 reflection=spec*mix(vec3(1.),base,metal)*gloss*min(flux,vec3(3.));
    vec3 emission=power*base;
    vec3 col=diffuse+reflection+accents+emission;
    if (!portrait && !hands) {
        float d=distance(P,eyeClock.xyz);
        float fog=min(.357,max(0.,d-3.57)*(hall?.012:.017));
        col=mix(col,hall?vec3(.093,.044,.094):vec3(.054,.071,.156),fog);
    }
    outColor=vec4(col,alpha);
}
