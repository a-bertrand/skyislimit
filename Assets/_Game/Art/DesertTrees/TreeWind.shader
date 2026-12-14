Shader "SkyIsLimit/2D/Tree Wind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MaskTex ("Light Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _WindUVRect ("Sprite UV", Vector) = (0,0,1,1)
        [HideInInspector] _WindMotion ("Wind motion", Vector) = (0,0,0,0)
        [HideInInspector] _WindShape ("Wind shape", Vector) = (.5,0,128,0)
        [HideInInspector] _WindDirection ("Wind direction in sprite UV", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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

        float2 WindUV(float2 uv, out half inside)
        {
            float2 local = (uv - _WindUVRect.xy) / max(_WindUVRect.zw, .00001);
            float mask = smoothstep(_WindShape.x, 1.0, local.y);
            float t = _WindMotion.x;
            float phase = _WindMotion.y;
            float elastic = 1.0 + .12 * sin(t * 2.7 + phase);
            float flutter = sin(t * 5.7 + local.x * 11.0 + local.y * 17.0 + phase) * _WindMotion.w * .3;
            float2 offset = (elastic + flutter) * mask * _WindMotion.z * _WindDirection.xy;
            offset = round(offset * _WindShape.zw) / max(_WindShape.zw, 1.0);
            local -= offset;
            inside = step(0.0, local.x) * step(local.x, 1.0) * step(0.0, local.y) * step(local.y, 1.0);
            return _WindUVRect.xy + local * _WindUVRect.zw;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex WindVertex
            #pragma fragment WindFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings WindVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }
            half4 WindFragment(Varyings input) : SV_Target
            {
                half inside;
                input.uv = WindUV(input.uv, inside);
                half4 color = CommonLitFragment(input, input.color);
                color.a *= inside;
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "TreeNormals"
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex WindNormalsVertex
            #pragma fragment WindNormalsFragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"
            Varyings WindNormalsVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonNormalsVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }
            half4 WindNormalsFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                half inside;
                input.uv = WindUV(input.uv, inside);
                half4 color = CommonNormalsFragment(input, input.color);
                color.a *= inside;
                return color;
            }
            ENDHLSL
        }
    }
}
