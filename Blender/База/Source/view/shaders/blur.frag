void main() {
    vec3 v=texture(sceneColor,st).rgb*.19648255;
    v+=(texture(sceneColor,st+delta*1.41176).rgb+texture(sceneColor,st-delta*1.41176).rgb)*.29690696;
    v+=(texture(sceneColor,st+delta*3.29412).rgb+texture(sceneColor,st-delta*3.29412).rgb)*.09447040;
    v+=(texture(sceneColor,st+delta*5.17647).rgb+texture(sceneColor,st-delta*5.17647).rgb)*.01038136;
    outColor=vec4(v,1.);
}
