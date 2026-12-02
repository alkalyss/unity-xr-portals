Shader "Hidden/Ch6/StencilViz"
{
    // Draws the stencil buffer of the camera as flat colours.
    // Each pass is a full-screen triangle that passes the stencil test only where the stencil value equals its reference,
    // so the colour of every pixel identifies the stencil value stored there. Palette: Okabe-Ito (colour-blind safe).
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
        };

        Varyings Vert(uint vertexID : SV_VertexID)
        {
            Varyings output;
            output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Stencil 0"
            Stencil { Ref 0 Comp Equal }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // #D9D9D9 light grey: base scene
            half4 Frag(Varyings input) : SV_Target { return half4(0.851, 0.851, 0.851, 1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "Stencil 1"
            Stencil { Ref 1 Comp Equal }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // #E69F00 orange: portalId 1
            half4 Frag(Varyings input) : SV_Target { return half4(0.902, 0.624, 0.0, 1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "Stencil 2"
            Stencil { Ref 2 Comp Equal }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // #56B4E9 sky blue: portalId 2
            half4 Frag(Varyings input) : SV_Target { return half4(0.337, 0.706, 0.914, 1.0); }
            ENDHLSL
        }

        Pass
        {
            Name "Stencil greater than 2"
            // Comp Less passes where the reference (2) is less than the stored value
            Stencil { Ref 2 Comp Less }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // #FF00FF magenta: any other value, not expected in the capture scene
            half4 Frag(Varyings input) : SV_Target { return half4(1.0, 0.0, 1.0, 1.0); }
            ENDHLSL
        }
    }
}
