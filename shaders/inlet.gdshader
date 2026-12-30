shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform sampler2D waves : source_color, repeat_enable, filter_nearest;
varying vec2 world;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX,1.0)).xz;
    VERTEX.y += 0.038*sin(world.x*2.0+world.y*3.0+TIME*1.4);
}

float hull(vec2 p, vec2 center) {
    return length((p-center)*vec2(0.31,1.0))-0.56;
}

void fragment() {
    vec2 p = floor(world*32.0)/32.0;
    float t = TIME*1.3;
    float d = sin(p.y*13.0+t+sin(p.x*3.0+t)*0.8);
    float glint = sin(p.x*3.0+p.y*41.0-t)*0.5 + d*0.5;
    float dock = length(max(abs(p-vec2(9.5,6.5))-vec2(1.52,3.45),vec2(0.0)));
    float boats = min(hull(p,vec2(5.0,7.0)),hull(p,vec2(14.0,8.7)));
    float pilings = length(vec2(abs(p.x-9.5)-1.64,p.y-clamp(round((p.y-3.4)/2.1),0.0,3.0)*2.1-3.4))-0.19;
    float edge = min(min(boats,pilings),min(dock,abs(p.y-3.23)));
    float foam = 1.0-smoothstep(0.015,0.105,abs(edge-0.15-0.1*d));
    vec3 sea = mix(vec3(0.065,0.22,0.32),vec3(0.12,0.49,0.52),exp(-abs(edge)*0.85));
    sea *= 0.82 + d*0.09+glint*0.13;
    sea *= mix(0.44,1.0,smoothstep(-0.18,0.24,min(boats,dock)));
    sea += vec3(0.39,0.52,0.46)*foam*(0.67+0.33*glint);
    vec2 uv = p/10.0 + vec2(0.012*t + d*0.008,0.004*sin(t+0.8*p.x));
    vec3 ripples = texture(waves,uv).rgb;
    vec3 color = OUTPUT_IS_SRGB ? sea : pow(sea, vec3(2.2));
    ALBEDO = mix(color, ripples, 0.66 - 0.32*foam);
    ALPHA = smoothstep(0.6,3.7,p.y)*0.82;
}
