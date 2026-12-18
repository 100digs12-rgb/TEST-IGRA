void main() {
    int shape=int(localC.z+.5)%8;
    vec2 p=localC.xy;
    float r=dot(p,p);
    float v=max(0.,1.-r);
    float opacity=1.;
    if (shape==0)opacity=v*v*v;
    if (shape==1)opacity=smoothstep(.0,.24,v);
    if (shape==2)opacity=1.-smoothstep(.77,1.,sqrt(abs(p.x))+sqrt(abs(p.y)));
    if (shape==3)opacity=max(0.,1.-(abs(p.x)*1.24+abs(p.y)*.781));
    if (shape==4)opacity=1.-smoothstep(.66,.8,abs(p.x)+abs(p.y)*.29+.17*p.y);
    if (shape==5)opacity=smoothstep(.34,.611,r)*(1.-smoothstep(.677,.89,r));
    if (shape==6)opacity=max(0.,1.-abs(p.x)-pow(p.y,4.));
    outColor=vec4(param.rgb,param.a*opacity);
}
