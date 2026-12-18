float eyeDepth(vec2 p) {
    float z=texture(sceneDepth,p).r;
    return lens.z*lens.w/(lens.w-z*(lens.w-lens.z));
}
float obscurance(float z,vec2 offsetUV) {
    float h=z-eyeDepth(st+offsetUV);
    float k=z-eyeDepth(st-offsetUV);
    float range=.092+z*.038;
    float top=max(h,k);
    float slope=h+k;
    return max(0.,1.-abs(top)/range)*smoothstep(.001*max(z,1.),.048,top)*smoothstep(.001*z,.031,slope);
}
void main() {
    vec3 col=texture(sceneColor,st).rgb;
    if (effects.y>.001) {
        float z=eyeDepth(st);
        if(z>.042&&z<23.) {
            vec2 span=vec2(1.,lens.x/lens.y)*.063/(z+.094);
            float shade=obscurance(z,span*vec2(.182,.063))+obscurance(z,span*vec2(-.063,.182))
                       +obscurance(z,span*vec2(.321,.439))+obscurance(z,span*vec2(-.439,.321))
                       +obscurance(z,span*vec2(.974,-.142))+obscurance(z,span*vec2(.142,.974));
            col*=1.-min(.62,shade*.227*effects.y);
        }
    }
    col+=texture(bloomColor,st).rgb*effects.x;
    vec2 uv=st*2.-1.;
    if (effects.w<.5)col*=1.-.142*dot(uv,uv);
    col=max(col*effects.z,vec3(0.));
    vec3 mapped=col*(1.71*col+.158)/(col*(1.618*col+.743)+.205);
    mapped=clamp(mapped,vec3(0.),vec3(1.));
    vec3 srgb=pow(mapped,vec3(.454545));
    float opacity=1.;
    if (effects.w>1.5) opacity=texture(sceneColor,st).a;
    if (abs(effects.w-1.)<.1 && texture(sceneDepth,st).r>.99999) {
        float rho=length((st-vec2(.5,.46))*vec2(1.46,.95));
        vec3 backdrop=mix(vec3(.021,.017,.087),vec3(.385,.074,.647),exp(-rho*rho*5.91));
        float ring=length((st-vec2(.5,.077))*vec2(3.43,18.3));
        backdrop+=vec3(.481,.04,.68)*exp(-abs(ring-.999)*2.5);
        if (ring<1.)backdrop=mix(vec3(.392,.104,.089),vec3(1.,.682,.213),smoothstep(.06,.131,st.y));
        if (abs(ring-1.)<.048)backdrop=vec3(1.,.764,.21);
        srgb+=backdrop;
    }
    outColor=vec4(srgb,opacity);
}
