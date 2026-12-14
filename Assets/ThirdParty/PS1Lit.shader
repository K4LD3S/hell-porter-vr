Shader "VRGame/PS1Lit"
{
    Properties
    {
        _BaseMap ("Textura", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _SnapSize ("Tremolor de vertexs (metres)", Range(0, 0.05)) = 0.01
        _Affine ("Deformacio de textura", Range(0, 1)) = 0.5
        _ColorLevels ("Nivells de color", Range(4, 64)) = 32
        _Dither ("Dithering", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseMap_TexelSize;
                half4 _BaseColor;
                float _SnapSize;
                float _Affine;
                float _ColorLevels;
                float _Dither;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 affineUV : TEXCOORD1; // xy = uv * w, z = w
                float3 positionWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 4);
                float fogFactor : TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                // Snapping en espai mon: igual per als dos ulls
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                if (_SnapSize > 0.0001)
                    positionWS = round(positionWS / _SnapSize) * _SnapSize;

                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.affineUV = float3(o.uv * o.positionCS.w, o.positionCS.w);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);

                OUTPUT_LIGHTMAP_UV(v.lightmapUV, unity_LightmapST, o.lightmapUV);
                OUTPUT_SH(o.normalWS, o.vertexSH);
                return o;
            }

            float Bayer4(float2 p)
            {
                const float m[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };
                int2 i = int2(fmod(abs(p), 4.0));
                return (m[i.y * 4 + i.x] + 0.5) / 16.0;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 affine = i.affineUV.xy / i.affineUV.z;
                float2 uv = lerp(i.uv, affine, _Affine);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;

                float3 n = normalize(i.normalWS);

                #if defined(LIGHTMAP_ON)
                    half3 light = SampleLightmap(i.lightmapUV, n);
                #else
                    half3 light = SampleSH(n);
                    Light mainLight = GetMainLight();
                    light += mainLight.color * saturate(dot(n, mainLight.direction));
                #endif

                // Llanterna i altres llums dinamiques (Rendering Path = Forward)
                uint count = GetAdditionalLightsCount();
                for (uint l = 0u; l < count; l++)
                {
                    Light add = GetAdditionalLight(l, i.positionWS);
                    light += add.color * add.distanceAttenuation * saturate(dot(n, add.direction));
                }

                half3 color = albedo.rgb * light;
                color = MixFog(color, i.fogFactor);

                // Reduccio de color amb dithering lligat als texels (estable en VR)
                float threshold = lerp(0.5, Bayer4(floor(uv * _BaseMap_TexelSize.zw)), _Dither);
                float3 srgb = LinearToSRGB(saturate(color));
                srgb = floor(srgb * (_ColorLevels - 1) + threshold) / (_ColorLevels - 1);

                return half4(SRGBToLinear(srgb), 1);
            }
            ENDHLSL
        }
    }
}
