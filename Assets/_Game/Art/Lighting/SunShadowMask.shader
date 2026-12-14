Shader "SkyIsLimit/2D/Sun Shadow Mask"
{
    Properties { _MainTex ("Silhouette", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One
        BlendOp Max
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float2 worldXY:TEXCOORD1; half coverage:COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4x4 _SunWorldToClip;
            float4 _SunClipPlane;
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = mul(_SunWorldToClip, float4(world, 1));
                output.worldXY = world.xy;
                output.uv = input.uv;
                output.coverage = input.color.a;
                return output;
            }
            half4 Frag(Varyings input):SV_Target
            {
                if (_SunClipPlane.w > .5) clip(_SunClipPlane.z - dot(input.worldXY, _SunClipPlane.xy));
                half coverage = input.coverage * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return half4(coverage, coverage, coverage, coverage);
            }
            ENDHLSL
        }
    }
}
