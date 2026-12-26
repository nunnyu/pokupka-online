Shader "Pokupka/Eye"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0, 0, 0, 1)
        _PixelSize ("Size (pixels)", Float) = 1
        _DepthBias ("Depth Bias", Float) = 0.05
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest+10" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "Eye"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _PixelSize;
                float _DepthBias;
            CBUFFER_END

            // Set globally by WorldLook.
            half4 _FogColor;
            float4 _FogRange;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fog : TEXCOORD0;
            };

            // Every vertex sits at the object's origin, the uv (0-1) says which corner of the dot it is.
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float3 toCamera = normalize(GetCameraPositionWS() - centerWS);
                float4 centerCS = TransformWorldToHClip(centerWS + toCamera * _DepthBias);

                // Snap to whole pixels so the dot is always exactly _PixelSize pixels across.
                float2 resolution = _ScaledScreenParams.xy;
                float2 pixel = (centerCS.xy / centerCS.w * 0.5 + 0.5) * resolution;
                float2 corner = round(pixel - _PixelSize * 0.5) + input.uv * _PixelSize;
                float2 ndc = corner / resolution * 2 - 1;
                output.positionCS = float4(ndc * centerCS.w, centerCS.z, centerCS.w);

                float distanceToCamera = distance(centerWS, GetCameraPositionWS());
                float fogLength = _FogRange.y - _FogRange.x;
                output.fog = fogLength > 0 ? saturate((distanceToCamera - _FogRange.x) / fogLength) : 0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return half4(lerp(_BaseColor.rgb, _FogColor.rgb, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
