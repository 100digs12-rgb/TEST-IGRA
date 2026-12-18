void main() {
    st=uvIn;
    ink=tintIn;
    op=styleIn;
    gl_Position=vec4((posIn.x*2./screenSize.x)-1.,1.-(posIn.y*2./screenSize.y),0.,1.);
}
