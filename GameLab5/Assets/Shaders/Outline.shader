Shader "Custom/Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.85, 0.2, 1)
        _OutlineWidth ("Outline Width (metros)", Range(0, 0.1)) = 0.01
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Geometry+2"
            "DisableBatching"="True"
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }

            Cull Off
            ZWrite Off
            ZTest LEqual
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp NotEqual
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 posWS    = TransformObjectToWorld(v.positionOS.xyz);
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));

                // Expandimos en View Space (plano XY perpendicular a la camara)
                // para evitar que el borde se acerque a la camara (tapando el objeto)
                // o se hunda en la pared/mesa detras de las notas.
                float3 posVS    = TransformWorldToView(posWS);
                float3 centerVS = TransformWorldToView(centerWS);
                float2 dirVS    = posVS.xy - centerVS.xy;

                if (dot(dirVS, dirVS) > 1e-8)
                    posVS.xy += normalize(dirVS) * _OutlineWidth;

                o.positionCS = TransformWViewToHClip(posVS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}