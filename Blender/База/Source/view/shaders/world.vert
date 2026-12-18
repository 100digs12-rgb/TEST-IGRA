mat4 deform(int bone) {
    vec4 r0 = texelFetch(poses,ivec2(0,bone),0);
    vec4 r1 = texelFetch(poses,ivec2(1,bone),0);
    vec4 r2 = texelFetch(poses,ivec2(2,bone),0);
    return transpose(mat4(r0,r1,r2,vec4(0.,0.,0.,1.)));
}
void main() {
    vec3 localPos = pointIn;
    int pivot = int((passData.x < -.5 ? coordIn.w : passData.x)+.5);
#ifdef ACTOR
    localPos += blinkIn*passData.z;
    mat4 modelM = deform(int(boneIds.x+.5))*boneWeights.x;
    if (boneWeights.y > 0.) modelM += deform(int(boneIds.y+.5))*boneWeights.y;
    if (boneWeights.z > 0.) modelM += deform(int(boneIds.z+.5))*boneWeights.z;
    if (boneWeights.w > 0.) modelM += deform(int(boneIds.w+.5))*boneWeights.w;
    paint = vec4(0.,1.,1.,0.);
#else
    mat4 modelM = deform(pivot);
    paint = texelFetch(poses,ivec2(3,pivot),0);
#endif
    worldP = (modelM * vec4(localPos,1.)).xyz;
    vec3 nx = modelM[0].xyz;
    vec3 ny = modelM[1].xyz;
    vec3 nz = modelM[2].xyz;
    vec3 sq = vec3(dot(nx,nx),dot(ny,ny),dot(nz,nz));
    normalV = normalize(mat3(modelM)*(normalIn/max(vec3(0.00001),sq)));
    coordV = coordIn.xyz;
    surface = matIn;
    gl_Position = viewProjection * vec4(worldP,1.);
    if (paint.y<.001) gl_Position=vec4(3.,3.,1.,1.);
    if (passData.y > 1.5) gl_Position.z = -.72*gl_Position.w + .24*gl_Position.z;
}
