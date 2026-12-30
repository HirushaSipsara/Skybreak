// The inside of the rift: raw rock lit only by the ribbons that rush through it, with living veins.
Shader "Skybreak/Rift Tunnel"
{
    Properties
    {
        _Rock ("Rock", Color) = (.17,.18,.27,1)
        [HDR] _Lamp ("Ribbon light", Color) = (6.2,4.1,1.9,1)
        [HDR] _Vein ("Veins", Color) = (.38,.10,1.25,1)
        [HDR] _Far ("Distance", Color) = (.05,.018,.11,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Rock, _Lamp, _Vein, _Far; float4 _Head, _Tail;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings Vert(Attributes i) { Varyings o; o.world = TransformObjectToWorld(i.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(i.normal); o.uv = i.uv; return o; }
            float Hash(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(p), Hash(p + float3(1,0,0)), f.x), lerp(Hash(p + float3(0,1,0)), Hash(p + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(p + float3(0,0,1)), Hash(p + float3(1,0,1)), f.x), lerp(Hash(p + float3(0,1,1)), Hash(p + 1), f.x), f.y), f.z);
            }
            float Rough(float3 p) { return Noise(p) * .5 + Noise(p * 2.1) * .27 + Noise(p * 4.3) * .15 + Noise(p * 8.9) * .08; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world), p = i.world * .55; float grain = Rough(p); float2 e = float2(.09, 0);
                float3 slope = float3(Rough(p + e.xyy), Rough(p + e.yxy), Rough(p + e.yyx)) - grain;
                float3 normal = normalize(normalize(i.normal) - slope * 5.5); if (dot(normal, view) < 0) normal = normalize(normal + view * .4);
                float3 rock = _Rock.rgb * (.35 + 1.5 * grain) , colour = 0;
                float3 lamps[2] = { _Head.xyz, _Tail.xyz };
                for (int k = 0; k < 2; k++)
                {
                    float3 to = lamps[k] - i.world; float d2 = dot(to, to); to *= rsqrt(max(d2, 1e-4)); float power = 42 / (9 + d2);
                    colour += rock * _Lamp.rgb * power * (saturate(dot(normal, to)) * 1.6 + .12);
                    colour += _Lamp.rgb * power * .16 * pow(saturate(dot(reflect(-to, normal), view)), 18);
                }
                float rim = pow(1 - saturate(dot(normal, view)), 4); colour += _Vein.rgb * rim * .10 * grain;
                float vein = abs(Noise(p * .8 + 3) + .5 * Noise(p * 1.9) - .75); float3 h = i.world - _Head.xyz; float roused = exp(-dot(h, h) * .0022);
                colour += _Vein.rgb * (1 - smoothstep(0, .013, vein)) * (.22 + 1.1 * roused);
                colour = lerp(_Far.rgb, colour, exp(-distance(_WorldSpaceCameraPos, i.world) * .017));
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
