#version 330 core

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;
in vec2 vUV;

uniform float uTime;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uSunDir;
uniform vec3 uMoonDir;
uniform vec3 uMoonColor;
uniform float uAmbientFactor;
uniform bool uBlinn;

out vec4 FragColor;

void main()
{
    vec2 p = vWorldPos.xz;
    float w1 = sin(p.x * 2.4 + uTime * 2.2) * cos(p.y * 2.1 + uTime * 1.7);
    float w2 = sin((p.x + p.y) * 4.0 - uTime * 2.8) * 0.5;
    float waveGradX = 2.4 * cos(p.x * 2.4 + uTime * 2.2) * cos(p.y * 2.1 + uTime * 1.7) * 0.045
                    + 4.0 * cos((p.x + p.y) * 4.0 - uTime * 2.8) * 0.025;
    float waveGradZ = -2.1 * sin(p.x * 2.4 + uTime * 2.2) * sin(p.y * 2.1 + uTime * 1.7) * 0.045
                    + 4.0 * cos((p.x + p.y) * 4.0 - uTime * 2.8) * 0.025;

    vec3 N = normalize(normalize(vNormal) + vec3(-waveGradX, 0.0, -waveGradZ));
    vec3 V = normalize(uViewPos - vWorldPos);
    vec3 Lsun = normalize(-uSunDir);
    vec3 Lmoon = normalize(-uMoonDir);

    vec3 deepWater = vec3(0.04, 0.22, 0.44);
    vec3 shallowWater = vec3(0.12, 0.45, 0.62);
    float rippleMix = clamp(0.5 + 0.5 * (w1 + w2), 0.0, 1.0);
    vec3 waterCol = mix(deepWater, shallowWater, rippleMix) * vBase;

    float fresnel = pow(1.0 - max(dot(N, V), 0.0), 3.0);
    vec3 ambient = waterCol * (0.22 * uAmbientFactor);

    float diffSun = max(dot(N, Lsun), 0.0);
    float specSun = 0.0;
    if (diffSun > 0.0)
    {
        if (uBlinn)
        {
            vec3 H = normalize(Lsun + V);
            specSun = pow(max(dot(N, H), 0.0), 4.0 * 96.0);
        }
        else
        {
            vec3 R = reflect(-Lsun, N);
            specSun = pow(max(dot(R, V), 0.0), 96.0);
        }
    }

    float diffMoon = max(dot(N, Lmoon), 0.0);
    float RmoonDotV = max(dot(reflect(-Lmoon, N), V), 0.0);
    float specMoon = diffMoon > 0.0 ? pow(RmoonDotV, 64.0) : 0.0;

    vec3 color = ambient
               + waterCol * diffSun * uLightColor * 0.65
               + uLightColor * specSun * 1.35
               + waterCol * diffMoon * uMoonColor * 0.35
               + uMoonColor * specMoon * 0.70
               + mix(vec3(0.10, 0.16, 0.28), uLightColor * 0.5, fresnel) * fresnel * 0.35;

    float alpha = clamp(0.68 + fresnel * 0.24 + specSun * 0.2, 0.65, 0.94);
    FragColor = vec4(color, alpha);
}