Shader "PSX Framework/Water/Ripple"
{
    Properties
    {
        [HDR] _RippleColor("Ripple Tint", Color) = (0.83,0.98,1,1)
        [HideInInspector] _PSXRippleLocalBounds("Surface Local Bounds XZ", Vector) = (-5,-5,5,5)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "Ripple"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _RippleColor;
                float4 _PSXRippleLocalBounds;
                float4x4 _PSXRippleWorldToLocal;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionLS : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionLS = mul(_PSXRippleWorldToLocal, float4(output.positionWS, 1.0)).xyz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.color = input.color * _RippleColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Clip the triangles against the exact XZ footprint of the liquid.
                // Vertex alpha alone can leave interpolated slivers outside the water plane.
                float2 p = input.positionLS.xz;
                clip(p.x - _PSXRippleLocalBounds.x);
                clip(_PSXRippleLocalBounds.z - p.x);
                clip(p.y - _PSXRippleLocalBounds.y);
                clip(_PSXRippleLocalBounds.w - p.y);

                return half4(input.color.rgb, saturate(input.color.a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
