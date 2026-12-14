Shader "SkyIsLimit/2D/Sun Shadow"
{
    Properties { [PerRendererData] _MainTex ("Sprite silhouette", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend DstColor Zero, Zero One
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                half4 color = input.color;
                half coverage = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).r;
                // A shadow only removes light; it never adds violet to a dark surface.
                return half4(lerp(half3(1, 1, 1), saturate(color.rgb), coverage), 1);
            }
            ENDHLSL
        }
    }
}
