Shader "Hidden/Flyboyz/SpeedEffect"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "SpeedEffect"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float3 SpeedScene(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
            }

            #include "SpeedEffect.hlsl"

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Leaves the sharp areas untouched, which also saves the blur there.
                float2 ray = (input.texcoord * 2.0 - 1.0) * _SpeedViewSize.xy;
                clip(Openness(ray) * _SpeedTravel.w - 0.002);
                return SpeedEffect(input.texcoord, input.positionCS.xy);
            }
            ENDHLSL
        }
    }
}
