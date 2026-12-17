// Studio/Blockout Grid
//
// Hand-written URP shader for greyboxing. The grid is projected in WORLD space on the three axes (triplanar),
// so it never stretches when a piece is resized and it lines up between neighbouring pieces. One cell is one cell
// size in metres (1 m by default). Lighting: main directional light with shadows plus ambient; additional lights
// are intentionally not evaluated to keep the shader cheap and predictable.
Shader "Studio/Blockout Grid"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.62, 0.62, 0.62, 1)
        _CellSize("Cell size (m)", Float) = 1
        _LineWidth("Line width (m)", Range(0.001, 0.1)) = 0.012
        _MajorEvery("Major line every N cells (0 = off)", Float) = 5
        _LineStrength("Line strength", Range(0, 2)) = 0.7
        _LineAlpha("Line opacity (see-through pieces)", Range(0, 1)) = 0.9

        [HideInInspector] _SrcBlend("__src", Float) = 1
        [HideInInspector] _DstBlend("__dst", Float) = 0
        [HideInInspector] _ZWrite("__zw", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _CellSize;
            float _LineWidth;
            float _MajorEvery;
            float _LineStrength;
            float _LineAlpha;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            // 1 on a grid line, 0 elsewhere. The width is kept at about one pixel at least, and the grid fades out
            // when the cells get smaller than a few pixels, which avoids moire at a distance.
            float GridLines(float2 coord, float width, float cell)
            {
                float2 fw = max(fwidth(coord), 1e-5);
                float2 halfWidth = max(float2(width / cell, width / cell) * 0.5, fw * 0.5);
                float2 distanceToLine = abs(frac(coord + 0.5) - 0.5);
                float2 line2 = 1.0 - smoothstep(halfWidth, halfWidth + fw, distanceToLine);
                float fade = saturate(1.0 - max(fw.x, fw.y) * 2.0);
                return max(line2.x, line2.y) * fade;
            }

            float GridPlane(float2 position)
            {
                float cell = max(_CellSize, 0.001);
                float minor = GridLines(position / cell, _LineWidth, cell);
                float major = 0.0;
                if (_MajorEvery >= 2.0)
                {
                    float majorCell = cell * _MajorEvery;
                    major = GridLines(position / majorCell, _LineWidth * 2.0, majorCell);
                }

                return saturate(max(minor * 0.65, major));
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = half3(normals.normalWS);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);

                // Triplanar weights: each face uses the plane it faces most.
                float3 weights = pow(abs(normalWS), 8.0);
                weights /= max(weights.x + weights.y + weights.z, 1e-5);

                float grid =
                    GridPlane(input.positionWS.zy) * weights.x +
                    GridPlane(input.positionWS.xz) * weights.y +
                    GridPlane(input.positionWS.xy) * weights.z;

                half3 baseColor = _BaseColor.rgb;
                half luminance = dot(baseColor, half3(0.299, 0.587, 0.114));
                half3 darker = baseColor * (1.0 - saturate(_LineStrength * 0.5));
                half3 lighter = lerp(baseColor, half3(1, 1, 1), saturate(_LineStrength * 0.35));
                half3 lineColor = luminance > 0.35 ? darker : lighter;
                half3 albedo = lerp(baseColor, lineColor, grid);
                half alpha = lerp(_BaseColor.a, max(_BaseColor.a, _LineAlpha), grid);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 direct = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * saturate(dot(normalWS, mainLight.direction)));
                half3 ambient = SampleSHPixel(half3(0, 0, 0), normalWS);

                half3 color = albedo * (direct + ambient);
                color = MixFog(color, input.fogFactor);
                return half4(color, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
