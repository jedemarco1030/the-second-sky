shader_type canvas_item;

void fragment() {
    vec2 p = UV;
    float sea = smoothstep(0.38, 0.54, p.y);
    float band = floor(p.y * 430.0);
    float wave = sin(band * 2.3 + TIME * 1.7 + p.x * 24.0);
    p.x += sea * (wave * 0.004 + sin(band * 0.25 + TIME) * 0.004);
    p.y += sea * sin(TIME + p.x * 40.0 + band * 0.15) * 0.002;
    COLOR = texture(TEXTURE, p);
    COLOR.rgb += sea * smoothstep(0.94, 1.0, wave) * 0.035;
}
