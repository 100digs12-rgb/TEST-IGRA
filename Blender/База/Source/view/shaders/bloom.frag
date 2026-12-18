vec3 bright(vec2 p) {
    vec3 c=texture(sceneColor,p).rgb;
    float peak=max(max(c.x,c.y),c.z);
    return c*clamp((peak-.77)/max(.001,peak),0.,1.);
}
void main() {
    vec2 h=.25/sourceSize;
    vec3 v=bright(st+vec2(h.x,h.y))+bright(st+vec2(h.x,-h.y))
          +bright(st+vec2(-h.x,h.y))+bright(st-h);
    outColor=vec4(v*.25,1.);
}
