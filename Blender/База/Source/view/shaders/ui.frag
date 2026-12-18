vec3 encoded(vec3 rgb) {
    return max(1.055*pow(max(rgb,vec3(.0)),vec3(1./2.4))-.055,vec3(0.));
}
vec2 uvAtlas(vec2 coords) { return vec2(coords.x,1.-coords.y); }
vec3 templatePixel(vec2 p) {
    return encoded(texture(frameMap,uvAtlas(p/vec2(1000.,562.5))).rgb);
}
bool inBox(vec2 p,float a,float b,float c,float d) {
    return p.x>=a && p.x<c && p.y>=b && p.y<d;
}
vec4 background(vec2 coords,bool chest) {
    vec2 p=coords*vec2(1000.,562.5);
    vec2 q=p;
    float gain=1.;
    if (chest) {
        if (inBox(p,84.,269.,586.,418.)) {
            q.x=227.+mod(p.x-81.,353.);
            q.y=443.+mod(p.y-269.,48.);
        }
        if (inBox(p,611.,219.,919.,448.)) {
            float u=length((p-vec2(764.,338.))/vec2(179.,118.));
            return vec4(mix(vec3(.015,.044,.094),vec3(.02,.233,.372),exp(-2.*u*u)),1.);
        }
        if (inBox(p,562.,190.,635.,212.)) q.x=475.+(p.x-562.)*.74;
        if (inBox(p,85.,134.,925.,194.)) {
            float row=p.x<289.?0.:(p.x<493.?1.:(p.x<704.?2.:3.));
            gain=abs(row-selection.x)<.1?1.19:.742;
        }
    } else {
        if (inBox(p,108.,229.,242.,388.)) {
            q.x=p.x+183.;
        }
        if (inBox(p,578.,189.,907.,447.)) {
            float u=length((p-vec2(740.,336.))/vec2(178.,139.));
            return vec4(mix(vec3(.022,.017,.087),vec3(.287,.046,.403),exp(-2.*u*u)),1.);
        }
        if (inBox(p,766.,168.,832.,191.))q.x=331.+p.x-766.;
        if (inBox(p,94.,115.,914.,171.)) {
            float row=p.x<298.?0.:(p.x<490.?1.:(p.x<691.?2.:3.));
            gain=abs(row-selection.x)<.1?1.17:.738;
        }
    }
    vec3 c=templatePixel(q);
    float edge=min(min(p.x,1000.-p.x),min(p.y,562.5-p.y));
    return vec4(c*gain,smoothstep(0.,7.,edge));
}
void main() {
    int style=int(op+.5);
    vec4 c=ink;
    if (style==1) {
        vec4 icon=texture(iconMap,uvAtlas(st));
        c*=vec4(encoded(icon.rgb),icon.a);
    } else if (style==2) {
        vec3 gem=encoded(texture(gemMap,uvAtlas(st)).rgb);
        float b=max(gem.r,max(gem.g,gem.b));
        c*=vec4(gem,smoothstep(.147,.399,b));
    } else if (style==3||style==4) {
        c*=background(st,style==4);
    } else if (style==5) {
        vec3 src=encoded(texture(skinMap,uvAtlas(st)).rgb);
        float opacity=1.-smoothstep(.76,.815,min(src.r,min(src.g,src.b)));
        c*=vec4(.023,.011,.036,opacity);
    } else if (style==6) {
        vec2 puv=floor(st*vec2(240.,140.));
        float a=sin(puv.y*.621+sin(puv.x*.02)*1.6)+.54*cos(puv.y*.96+puv.x*.078);
        c.rgb*=.978+.056*a;
    } else if (style==7) {
        float a=max(0.,1.-length(st*2.-1.));
        c.a*=a*a;
    } else if (style==8) {
        vec2 p=(st-.5)*110.;
        float radius=length(p);
        float edge=abs(radius-48.5);
        float rim=1.-smoothstep(.59,1.43,abs(edge-3.5));
        float band=1.-smoothstep(2.18,2.77,edge);
        float angle=fract((atan(p.y,p.x)-2.3687609)/6.2831853+1.);
        float full=step(.99999,ink.a);
        float lit=max(full,1.-step(ink.a,angle));
        vec3 ring=mix(vec3(.094,.055,.129),vec3(1.,.612,.039),lit);
        ring=mix(ring,vec3(1.,.93,.412),full*(1.-smoothstep(.61,1.32,edge))*(.86+.103*sin(8.33*selection.y)));
        c=vec4(mix(ring,vec3(.784,.718,.522),rim),max(.77*rim,band*mix(.373,1.,lit)));
    }
    outColor=c;
}
