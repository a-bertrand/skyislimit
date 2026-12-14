Shader "SkyIsLimit/2D/Drifting Sand"
{
    Properties { _Color ("Tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS);o.color=input.color*_Color;o.uv=input.uv;return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                float2 p=input.uv;
                float across=saturate(1-abs(p.x*2-1));
                float ends=smoothstep(0,.2,p.y)*(1-smoothstep(.65,1,p.y));
                float grains=lerp(.45,1,frac(sin(dot(floor(p*float2(3,12)),float2(12.9898,78.233)))*43758.5453));
                half4 color=input.color;color.a*=across*ends*grains;return color;
            }
            ENDHLSL
        }
    }
}
