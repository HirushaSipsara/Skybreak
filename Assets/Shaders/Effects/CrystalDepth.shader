// Draws nothing but depth, just before the crystal itself, so overlapping petals are shaded once per pixel instead of many times.
Shader "Skybreak/Crystal Depth"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-61" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Unused;
            CBUFFER_END
            float4 Vert(float4 position : POSITION) : SV_POSITION { return TransformWorldToHClip(TransformObjectToWorld(position.xyz)); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
