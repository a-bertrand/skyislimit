Shader "SkyIsLimit/2D/Water Wind"
{
    Properties
    {
        _MainTex ("Diffuse", 2D) = "white" {}
        _MaskTex ("Light Mask", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        [PerRendererData] _WaterRippleMask ("Water Coverage", 2D) = "black" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _WaterMotion ("Direction, Time, Pressure", Vector) = (0,0,0,0)
        [HideInInspector] _WaterPixelsPerUnit ("Pixel Grid", Float) = 32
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
            float4 _WaterMotion;
            float _WaterPixelsPerUnit;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float2 worldXY : TEXCOORD4;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            TEXTURE2D(_WaterRippleMask);
            SAMPLER(sampler_WaterRippleMask);

            Varyings WaterVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonLitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                output.worldXY = TransformObjectToWorld(input.positionOS).xy;
                return output;
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                // Le TilemapRenderer peut fournir du blanc pour un atlas sans masque.
                // Seule la valeur 128 du masque R8 identifie l'eau de cet atlas.
                half waterTag = SAMPLE_TEXTURE2D(_WaterRippleMask, sampler_WaterRippleMask, input.uv).r;
                if (abs(waterTag - 128.0 / 255.0) < .01 && _WaterMotion.w > 0)
                {
                    float2 pixel = floor(input.worldXY * _WaterPixelsPerUnit) / _WaterPixelsPerUnit;
                    float2 drift = pixel - _WaterMotion.xy * (_WaterMotion.z * .46);
                    float wave = drift.y * 24.0 + drift.x * 2.8 + sin(drift.x * 6.0 + drift.y * 2.5);
                    float crests = smoothstep(.80, .97, sin(wave));
                    float patches = smoothstep(-.35, .65, sin(drift.x * 8.1 - drift.y * 4.6)
                        + .55 * sin(drift.x * 3.7 + drift.y * 9.0));
                    float shade = .52 * crests * patches - .07 * smoothstep(.2, 1.0, -sin(wave));
                    input.color.rgb *= 1.0 + shade * min(_WaterMotion.w, 2.0);
                }
                return CommonLitFragment(input, input.color);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex NormalVertex
            #pragma fragment NormalFragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS float4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            Varyings NormalVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonNormalsVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 NormalFragment(Varyings input) : SV_Target
            {
                SetUpSpriteInstanceProperties();
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
