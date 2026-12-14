Shader "SkyIsLimit/2D/Grass Wind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [Toggle(_GRASS_UNLIT)] _Unlit ("Sans éclairage 2D", Float) = 0
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _WindUVRect ("Sprite UV", Vector) = (0,0,1,1)
        [HideInInspector] _WindMotion ("Wind motion", Vector) = (0,0,0,0)
        [HideInInspector] _WindShape ("Wind shape", Vector) = (0,0,32,32)
        [HideInInspector] _WindDirection ("Wind direction and sprite size", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _WindUVRect;
            float4 _WindMotion;
            float4 _WindShape;
            float4 _WindDirection;
        CBUFFER_END
        float4 _MainTex_TexelSize;

        // Le quad déborde du sprite recadré pour laisser passer les pointes.
        void ExpandGrassQuad(inout float3 positionOS, inout float2 uv)
        {
            if (_WindMotion.z <= 0) return;
            float2 local = (uv - _WindUVRect.xy) / _WindUVRect.zw;
            float2 pixels = max(_WindShape.zw, 1.0);
            float2 padding = max(ceil(abs(_WindMotion.z * _WindDirection.xy) * pixels * 1.6), 6.0) / pixels;
            float2 outward = (local * 2.0 - 1.0) * padding;
            positionOS.xy += outward * _WindDirection.zw;
            uv += outward * _WindUVRect.zw;
        }

        float2 GrassUV(float2 uv)
        {
            float2 local = (uv - _WindUVRect.xy) / _WindUVRect.zw;
            float height = smoothstep(_WindShape.x, 1.0, local.y);
            float time = _WindMotion.x;
            float phase = _WindMotion.y;
            float sway = 0.95 + 0.45 * sin(time * 2.9 + phase);
            float flutter = _WindMotion.w * 0.18 * sin(time * 6.7 + local.x * 8.0 + phase);
            float2 offset = (sway + flutter) * height * _WindMotion.z * _WindDirection.xy;
            float2 pixels = max(_WindShape.zw, 1.0);
            local -= round(offset * pixels) / pixels;
            clip(min(local, 1.0 - local));
            float2 inset = 0.5 * _MainTex_TexelSize.xy;
            return _WindUVRect.xy + clamp(local * _WindUVRect.zw, inset, _WindUVRect.zw - inset);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex GrassVertex
            #pragma fragment GrassFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _GRASS_UNLIT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings GrassVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                ExpandGrassQuad(input.positionOS, input.uv);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 GrassFragment(Varyings input) : SV_Target
            {
                input.uv = GrassUV(input.uv);
                #ifdef _GRASS_UNLIT
                    return input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                #else
                    return CommonLitFragment(input, input.color);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "GrassNormals"
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex GrassNormalsVertex
            #pragma fragment GrassNormalsFragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            Varyings GrassNormalsVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                ExpandGrassQuad(input.positionOS, input.uv);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonNormalsVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 GrassNormalsFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                input.uv = GrassUV(input.uv);
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
