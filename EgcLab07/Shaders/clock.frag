#version 330 core

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;

uniform float uHourAngle;
uniform float uMinuteAngle;
uniform float uSecondAngle;
uniform vec3 uFaceColor;
uniform vec3 uRimColor;
uniform vec3 uMarkColor;
uniform vec3 uSecondColor;
uniform float uRimWidth;
uniform float uTickLength;
uniform bool uNightMode;

out vec4 FragColor;

float sdSegment(vec2 p, vec2 a, vec2 b)
{
    vec2 pa = p - a;
    vec2 ba = b - a;
    float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
    return length(pa - ba * h);
}

vec2 clockDir(float angle)
{
    return vec2(sin(angle), cos(angle));
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = (vUV - 0.5) * 2.0;
    float r = length(p);
    float aa = fwidth(r);

    float clockMask = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);
    if (clockMask <= 0.001)
    {
        FragColor = vec4(0.0);
        return;
    }

    vec3 face = uFaceColor * (1.0 - 0.06 * r * r);
    vec3 color = face;

    float rimInner = 1.0 - uRimWidth;
    float rimMask = smoothstep(rimInner - aa, rimInner + aa, r);
    color = mix(color, uRimColor, rimMask);

    float bezelOuter = rimInner - 0.016;
    float bezelInner = bezelOuter - 0.020;
    float bezelMask = smoothstep(bezelInner - aa, bezelInner + aa, r) * (1.0 - smoothstep(bezelOuter - aa, bezelOuter + aa, r));
    color = mix(color, uMarkColor, bezelMask);

    float angle = atan(p.x, p.y);
    float sector = fract(angle / 6.2831853) * 60.0;
    float idx = mod(floor(sector + 0.5), 60.0);
    bool isHour = mod(idx, 5.0) < 0.5;

    float dAngle = abs(fract(sector + 0.5) - 0.5) / 60.0 * 6.2831853 * r;
    float tickOuter = bezelInner - 0.032;
    float tickLen = isHour ? uTickLength * 2.15 : uTickLength;
    float tickHalfW = isHour ? 0.0155 : 0.0055;

    float inTickR = smoothstep(tickOuter - tickLen - aa, tickOuter - tickLen + aa, r) * (1.0 - smoothstep(tickOuter - aa, tickOuter + aa, r));
    float inTickA = 1.0 - smoothstep(tickHalfW - aa, tickHalfW + aa, dAngle);
    color = mix(color, uMarkColor, inTickR * inTickA);

    vec2 dirH = clockDir(uHourAngle);
    vec2 dirM = clockDir(uMinuteAngle);
    vec2 dirS = clockDir(uSecondAngle);

    float dHour = sdSegment(p, -0.11 * dirH, 0.47 * dirH);
    float hourMask = 1.0 - smoothstep(0.025 - aa, 0.025 + aa, dHour);
    color = mix(color, uMarkColor, hourMask);

    float dMin = sdSegment(p, -0.14 * dirM, 0.72 * dirM);
    float minMask = 1.0 - smoothstep(0.016 - aa, 0.016 + aa, dMin);
    color = mix(color, uMarkColor, minMask);

    float dSec = sdSegment(p, -0.22 * dirS, 0.80 * dirS);
    float secMask = 1.0 - smoothstep(0.006 - aa, 0.006 + aa, dSec);
    color = mix(color, uSecondColor, secMask);

    float centerPin = 1.0 - smoothstep(0.038 - aa, 0.038 + aa, r);
    color = mix(color, uSecondColor, centerPin);

    FragColor = vec4(color * vColor, clockMask);
}