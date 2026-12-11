#version 330 core

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;
in vec2 vUV;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;
uniform bool uBlinn;

uniform vec3 uSunDir;
uniform vec3 uMoonDir;
uniform vec3 uMoonColor;
uniform float uAmbientFactor;
uniform float uWaterLevel;

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;
uniform float uSnowLevel;

out vec4 FragColor;

void main()
{
    vec3 N = normalize(vNormal);
    vec3 V = normalize(uViewPos - vWorldPos);

    vec3 Lsun = normalize(-uSunDir);
    vec3 Lmoon = normalize(-uMoonDir);
    vec3 Lpoint = normalize(uLightPos - vWorldPos);

    float h = vWorldPos.y;
    float slope = clamp(N.y, 0.0, 1.0);

    vec3 deepBedColor = vec3(0.06, 0.18, 0.34);
    vec3 wetSandColor = vec3(0.46, 0.40, 0.26);
    vec3 sandColor    = vec3(0.78, 0.72, 0.52);
    vec3 grassColor   = vec3(0.20, 0.54, 0.17);
    vec3 rockColor    = vec3(0.43, 0.41, 0.39);
    vec3 snowColor    = vec3(0.96, 0.98, 1.00);

    vec3 surfaceColor;
    float localKs = uKs;
    float localShininess = uShininess;

    if (h < uWaterLevel - 0.12)
    {
        surfaceColor = deepBedColor;
    }
    else if (h < uWaterLevel + 0.05)
    {
        float wetT = smoothstep(uWaterLevel - 0.12, uWaterLevel + 0.05, h);
        surfaceColor = mix(deepBedColor, wetSandColor, wetT);
        localKs = max(uKs, 0.85);
        localShininess = 64.0;
    }
    else
    {
        float beachBlend = smoothstep(uWaterLevel + 0.05, uWaterLevel + 0.24, h);
        vec3 lowLand = mix(sandColor, grassColor, beachBlend);

        float rockBlend = 1.0 - smoothstep(0.60, 0.84, slope);
        vec3 midLand = mix(lowLand, rockColor, rockBlend);

        float snowBlend = smoothstep(uSnowLevel - 0.15, uSnowLevel + 0.15, h) * smoothstep(0.55, 0.82, slope);
        surfaceColor = mix(midLand, snowColor, snowBlend);
    }

    surfaceColor *= vBase;

    float valleyAO = clamp(0.62 + 0.38 * smoothstep(-0.6, 1.4, h), 0.42, 1.0);
    vec3 ambient = (uKa * uAmbientFactor * valleyAO) * surfaceColor;

    float diffSun = max(dot(N, Lsun), 0.0);
    float specSun = 0.0;
    if (diffSun > 0.0)
    {
        if (uBlinn)
        {
            vec3 H = normalize(Lsun + V);
            specSun = pow(max(dot(N, H), 0.0), 4.0 * localShininess);
        }
        else
        {
            vec3 R = reflect(-Lsun, N);
            specSun = pow(max(dot(R, V), 0.0), localShininess);
        }
    }
    vec3 sunContrib = uKd * diffSun * surfaceColor * uLightColor + localKs * specSun * uLightColor;

    float diffMoon = max(dot(N, Lmoon), 0.0);
    float specMoon = 0.0;
    if (diffMoon > 0.0)
    {
        vec3 Rmoon = reflect(-Lmoon, N);
        specMoon = pow(max(dot(Rmoon, V), 0.0), localShininess);
    }
    vec3 moonContrib = 0.45 * uKd * diffMoon * surfaceColor * uMoonColor + 0.45 * localKs * specMoon * uMoonColor;

    float d = length(uLightPos - vWorldPos);
    float denom = uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d;
    float att = denom > 0.0 ? 1.0 / denom : 1.0;

    float diffPoint = max(dot(N, Lpoint), 0.0);
    float specPoint = 0.0;
    if (diffPoint > 0.0)
    {
        vec3 Rpoint = reflect(-Lpoint, N);
        specPoint = pow(max(dot(Rpoint, V), 0.0), localShininess);
    }
    vec3 pointContrib = att * (0.20 * uKd * diffPoint * surfaceColor * uLightColor + 0.20 * localKs * specPoint * uLightColor);

    vec3 color = ambient + sunContrib + moonContrib + pointContrib;
    FragColor = vec4(color, 1.0);
}