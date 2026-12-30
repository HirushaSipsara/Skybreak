// Cut crystal: bends the room behind it, mirrors the lights, shows bright cut edges, wakes along its length and cracks.
// Mesh data comes from CrystalShape. With _Facets = 1 it also works on an ordinary skinned mesh.
Shader "Skybreak/Crystal Bloom"
{
    Properties
    {
        [HDR] _Deep ("Base colour", Color) = (.16,.04,.42,1)
        [HDR] _Tip ("Tip colour", Color) = (.35,.75,1,1)
        [HDR] _Glow ("Glow when awake", Color) = (1.7,1.05,.42,1)
        [HDR] _Edge ("Cut edges", Color) = (.9,.95,1.2,1)
        _Wake ("Awake", Range(0,1)) = .1
        _Crack ("Cracked", Range(0,1)) = 0
        _Bend ("Refraction", Range(0,.2)) = .07
        _Clear ("Clearness", Range(0,1)) = .55
        [Toggle] _Facets ("Facets from screen space", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Tip, _Glow, _Edge; float _Wake, _Crack, _Bend, _Clear, _Facets;
            CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 data : TEXCOORD2; float3 local : TEXCOORD3; float fog : TEXCOORD4; };
            Varyings Vert(Attributes i)
            {
                Varyings o; o.world = TransformObjectToWorld(i.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(i.normal);
                o.data = float4(i.uv, i.uv2); o.local = i.position.xyz; o.fog = ComputeFogFactor(o.clip.z); return o;
            }
            float Hash(float3 p) { p = frac(p * .3183 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 p = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(p), Hash(p + float3(1,0,0)), f.x), lerp(Hash(p + float3(0,1,0)), Hash(p + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(p + float3(0,0,1)), Hash(p + float3(1,0,1)), f.x), lerp(Hash(p + float3(0,1,1)), Hash(p + 1), f.x), f.y), f.z);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world), normal = normalize(i.normal);
                float along = i.data.x, rim = i.data.y, order = i.data.z, chance = i.data.w;
                if (_Facets > .5)
                {
                    float3 flatNormal = normalize(cross(ddy(i.world), ddx(i.world))); if (dot(flatNormal, view) < 0) flatNormal = -flatNormal;
                    normal = normalize(lerp(normal, flatNormal, .75)); along = saturate(Noise(i.local * 1.7) * 1.4 - .2); rim = 1; order = 0; chance = .5;
                }
                float facing = saturate(dot(normal, view)), graze = pow(1 - facing, 3);
                float awake = smoothstep(order * .82, order * .82 + .18, _Wake);
                float4 screen = float4(i.clip.xy / _ScaledScreenParams.xy, 0, 0);

                // The room through the crystal, split a little into colours.
                float2 bend = TransformWorldToViewDir(normal).xy * _Bend * (1.2 - facing);
                float3 behind = float3(SampleSceneColor(saturate(screen.xy + bend * 1.10)).r, SampleSceneColor(saturate(screen.xy + bend)).g, SampleSceneColor(saturate(screen.xy + bend * .88)).b);
                float3 tint = lerp(_Deep.rgb, _Tip.rgb, smoothstep(.05, .95, along));

                // Inner planes: light that has bounced around inside the cut.
                float3 inside = refract(-view, normal, .66); float planes = 0;
                float3 walk = i.local * 1.5 + inside * 1.6 + chance * 9; walk += 1.1 * Noise(i.local * 1.9 + chance * 5);
                planes += pow(abs(sin(dot(walk, float3(2.1, 3.7, 1.3)))), 9); planes += .7 * pow(abs(sin(dot(walk, float3(-3.2, 1.9, 2.6)) + 1.3)), 13);
                float milk = Noise(i.local * 3.1 + chance * 20 + inside * .8);

                float3 colour = lerp(tint * (.10 + .22 * milk), behind * (tint * 1.35 + .12), _Clear * (1 - graze));
                colour += tint * planes * (.20 + .55 * awake);

                // Lights and the room mirrored in the faces.
                float3 mirror = reflect(-view, normal);
                colour += GlossyEnvironmentReflection(half3(mirror), i.world, half(.06), half(1), screen.xy) * (.10 + .9 * graze);
                InputData inputData = (InputData)0; inputData.positionWS = i.world; inputData.normalizedScreenSpaceUV = screen.xy;
                Light sun = GetMainLight(); colour += sun.color * pow(saturate(dot(mirror, sun.direction)), 60) * 1.2;
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light light = GetAdditionalLight(lightIndex, i.world, half4(1,1,1,1));
                    float3 arriving = light.color * light.distanceAttenuation;
                    colour += arriving * (pow(saturate(dot(mirror, light.direction)), 45) * .9 + tint * .10 * saturate(dot(normal, light.direction) * .6 + .4));
                LIGHT_LOOP_END
                #endif

                // Cut edges catch the light even in the dark.
                float edge = 1 - smoothstep(0, max(.012, fwidth(rim) * 1.4), rim);
                colour += _Edge.rgb * edge * (.18 + .55 * awake + .5 * graze) + _Edge.rgb * graze * (.10 + .15 * awake);

                // Awake: warm light rises from the heart to the tip.
                float breath = .85 + .15 * sin(_Time.y * 2.2 + order * 9 + chance * 4);
                colour += _Glow.rgb * awake * breath * (.03 + .62 * pow(1 - along, 3) + .22 * planes) * (.35 + .65 * facing);

                if (_Crack > .001)
                {
                    float3 q = i.local * 2.4 + chance * 11; float vein = abs(Noise(q) + .5 * Noise(q * 2.3) - .75);
                    float line_ = 1 - smoothstep(0, .012 + .05 * _Crack, vein); float reached = smoothstep(0, .25, _Crack * 1.3 - Noise(q * .7 + 4));
                    colour += float3(3.4, 2.5, 1.5) * line_ * reached + _Glow.rgb * reached * _Crack * .16;
                }
                return half4(MixFog(colour, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
