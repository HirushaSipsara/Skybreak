// Pure light, added to the picture. Mode 0: a ribbon with a hot core and running sparks. Mode 1: a swirling opening. Mode 2: a thin ring.
Shader "Skybreak/Rift Light"
{
    Properties
    {
        [HDR] _Core ("Core", Color) = (4.2,3.1,1.9,1)
        [HDR] _Halo ("Halo", Color) = (1.1,.42,1.5,1)
        _Mode ("Mode", Float) = 0
        _Strength ("Strength", Range(0,2)) = 1
        _Now ("Time", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Core, _Halo; float _Mode, _Strength, _Now;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i) { Varyings o; o.clip = TransformObjectToHClip(i.position.xyz); o.colour = i.colour; o.uv = i.uv; return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 x) { float2 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(p), Hash(p + float2(1,0)), f.x), lerp(Hash(p + float2(0,1)), Hash(p + 1), f.x), f.y); }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 light = 0;
                if (_Mode < .5)
                {
                    float across = abs(i.uv.y * 2 - 1); float run = Noise(float2(i.uv.x * 34 - _Now * 9, i.uv.y * 2));
                    light = _Core.rgb * exp(-across * across * 26) * (.55 + .8 * run) + _Halo.rgb * pow(saturate(1 - across), 2.2) * .34;
                }
                else if (_Mode < 1.5)
                {
                    float2 p = i.uv * 2 - 1; float r = length(p), a = atan2(p.y, p.x); float swirl = a * 3 / 6.28318 + _Now * .55 + 1.5 * log(max(r, .02));
                    float arms = pow(.5 + .5 * cos(swirl * 6.28318), 3), fog = Noise(float2(cos(a) * 2.5 + _Now, sin(a) * 2.5 + r * 6 - _Now * 3));
                    light = _Halo.rgb * (arms * .8 + fog * .5) * smoothstep(1, .55, r) + _Core.rgb * (exp(-r * r * 11) * .9 + exp(-pow((r - .86) * 22, 2)) * (.35 + .65 * fog)); light *= smoothstep(1, .93, r);
                }
                else
                {
                    float2 p = i.uv * 2 - 1; float r = length(p), a = atan2(p.y, p.x);
                    float band = exp(-pow((r - .93) * 70, 2)) + .35 * exp(-pow((r - .86) * 160, 2)) * step(.35, frac(a * 24 / 6.28318 + _Now * .05));
                    light = _Core.rgb * band + _Halo.rgb * exp(-pow((r - .93) * 13, 2)) * .35; light *= smoothstep(1, .985, r);
                }
                return half4(light * i.colour.rgb * i.colour.a * _Strength, 0);
            }
            ENDHLSL
        }
    }
}
