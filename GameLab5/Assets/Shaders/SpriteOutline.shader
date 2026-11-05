Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        [Toggle] _OutlineEnabled ("Enable Outline", Float) = 0
        _OutlineColor ("Outline Color", Color) = (1, 0.54, 0.2, 1)
        _OutlineWidth ("Outline Width", Range(0, 10)) = 2.0
        _AlphaThreshold ("Alpha Threshold", Range(0.01, 0.99)) = 0.1
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "SpriteOutline"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            half4 _Color;
            float _OutlineEnabled;
            half4 _OutlineColor;
            float _OutlineWidth;
            half _AlphaThreshold;

            half SampleSpriteAlpha(float2 uv)
            {
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return 0.0h;
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                float2 uv = TRANSFORM_TEX(input.uv, _MainTex);
                float3 posOS = input.positionOS.xyz;

                if (_OutlineEnabled >= 0.5 && _OutlineWidth > 0.0)
                {
                    float resFactor = max(1.0, max(_MainTex_TexelSize.z, _MainTex_TexelSize.w) / 200.0);
                    float2 outlineUV = _MainTex_TexelSize.xy * (_OutlineWidth * resFactor);

                    // Affine expansion keeps the sprite texels in the exact same world position while adding outer margin
                    posOS.xy *= (1.0 + outlineUV * 2.0);
                    uv = (uv - 0.5) * (1.0 + outlineUV * 2.0) + 0.5;
                }

                output.positionCS = TransformObjectToHClip(posOS);
                output.uv = uv;
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                bool inBounds = (input.uv.x >= 0.0 && input.uv.x <= 1.0 && input.uv.y >= 0.0 && input.uv.y <= 1.0);
                half4 texColor = inBounds ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) : half4(0, 0, 0, 0);

                // If outline is disabled, return the original sprite untouched
                if (_OutlineEnabled < 0.5 || _OutlineWidth <= 0.0)
                {
                    return texColor * input.color;
                }

                // Interior of the sprite silhouette renders 100% normally without extra brightness, emission, or tint
                if (texColor.a > _AlphaThreshold)
                {
                    return texColor * input.color;
                }

                // Transparent pixel: sample 8 neighboring directions around the opaque silhouette
                float resFactor = max(1.0, max(_MainTex_TexelSize.z, _MainTex_TexelSize.w) / 200.0);
                float2 offset = _MainTex_TexelSize.xy * (_OutlineWidth * resFactor);
                float2 halfOffset = offset * 0.5;

                static const float2 dirs[8] =
                {
                    float2( 1.0,  0.0),
                    float2(-1.0,  0.0),
                    float2( 0.0,  1.0),
                    float2( 0.0, -1.0),
                    float2( 0.70710678,  0.70710678),
                    float2(-0.70710678,  0.70710678),
                    float2( 0.70710678, -0.70710678),
                    float2(-0.70710678, -0.70710678)
                };

                half maxNeighborAlpha = 0.0h;

                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    maxNeighborAlpha = max(maxNeighborAlpha, SampleSpriteAlpha(input.uv + dirs[i] * offset));
                    maxNeighborAlpha = max(maxNeighborAlpha, SampleSpriteAlpha(input.uv + dirs[i] * halfOffset));
                }

                if (maxNeighborAlpha > _AlphaThreshold)
                {
                    return half4(_OutlineColor.rgb, _OutlineColor.a);
                }

                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
