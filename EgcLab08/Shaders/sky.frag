#version 330 core

uniform vec2 uResolution;
uniform float uSunHeight;
uniform vec3 uLightColor;

out vec4 FragColor;

float hash21(vec2 p)
{
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

void main()
{
    vec2 uv = clamp(gl_FragCoord.xy / max(uResolution, vec2(1.0)), 0.0, 1.0);

    vec3 dayTop = vec3(0.22, 0.48, 0.85);
    vec3 dayHorizon = vec3(0.68, 0.84, 0.96);

    vec3 sunsetTop = vec3(0.18, 0.20, 0.42);
    vec3 sunsetHorizon = vec3(0.95, 0.45, 0.20);

    vec3 nightTop = vec3(0.02, 0.04, 0.10);
    vec3 nightHorizon = vec3(0.07, 0.12, 0.24);

    float dayT = clamp(uSunHeight * 1.5 + 0.2, 0.0, 1.0);
    float duskFactor = exp(-pow(uSunHeight * 3.2, 2.0));

    vec3 topCol = mix(nightTop, dayTop, dayT);
    vec3 horCol = mix(nightHorizon, dayHorizon, dayT);

    topCol = mix(topCol, sunsetTop, duskFactor * 0.75);
    horCol = mix(horCol, sunsetHorizon, duskFactor * 0.85);

    vec3 sky = mix(horCol, topCol, pow(uv.y, 0.75));

    float nightFactor = clamp(-uSunHeight * 2.5, 0.0, 1.0);
    if (nightFactor > 0.05 && uv.y > 0.25)
    {
        vec2 grid = floor(gl_FragCoord.xy / 3.0);
        float star = hash21(grid);
        if (star > 0.9965)
        {
            float brightness = smoothstep(0.9965, 1.0, star) * nightFactor;
            sky += vec3(0.85, 0.90, 1.0) * brightness * 1.4;
        }
    }

    float d = distance(uv, vec2(0.5));
    sky *= 1.0 - 0.35 * smoothstep(0.45, 0.95, d);

    FragColor = vec4(sky, 1.0);
}