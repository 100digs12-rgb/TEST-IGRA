void main() {
    // POST_PIXEL in 5.3 targets an sRGB framebuffer. The capture buffer is
    // display-referred RGBA8, so it must enter Blender as linear colour.
    vec3 srgb=texture(sceneColor,st).rgb;
    vec3 linearRGB=mix(pow((srgb+.055)/1.055,vec3(2.4)),srgb/12.92,lessThanEqual(srgb,vec3(.04045)));
    outColor=vec4(linearRGB,1.);
}
