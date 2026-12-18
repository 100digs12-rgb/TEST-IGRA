void main() {
    vec3 p=center+billX.xyz*dimension.x+billY.xyz*dimension.y;
    gl_Position=matrixVP * vec4(p,1.);
    localC=stroke;
    param=ink;
    if (stroke.z>7.5)gl_Position.z=-.785*gl_Position.w+.19*gl_Position.z;
}
