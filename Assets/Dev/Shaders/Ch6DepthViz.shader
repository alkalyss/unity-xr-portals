Shader "Hidden/Ch6/DepthViz"
{
    // Draws the depth buffer of the camera as linear eye depth: white at the near plane, black at _Ch6DepthParams.w metres and beyond.
    // Cleared pixels hold the far-plane value and therefore come out black.
    Properties
    {
        // Set from Ch6CaptureController; declared here so that the material value reaches the shader
        [HideInInspector] _Ch6DepthParams ("Depth parameters", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Linear Depth"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // x, y: LinearEyeDepth coefficients of the main camera's projection (set from script, reversed-Z aware)
            // z: near plane, w: distance drawn as black
            float4 _Ch6DepthParams;

            half4 Frag(Varyings input) : SV_Target
            {
                // Source and destination have the same size, so the pixel is loaded at the same coordinates
                float raw = LOAD_TEXTURE2D_X(_BlitTexture, uint2(input.positionCS.xy)).r;
                float eyeDepth = 1.0 / (_Ch6DepthParams.x * raw + _Ch6DepthParams.y);
                float shade = 1.0 - saturate((eyeDepth - _Ch6DepthParams.z) / (_Ch6DepthParams.w - _Ch6DepthParams.z));
                return half4(shade, shade, shade, 1.0);
            }
            ENDHLSL
        }
    }
}
