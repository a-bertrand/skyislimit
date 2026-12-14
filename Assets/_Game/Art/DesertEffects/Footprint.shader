Shader "SkyIsLimit/2D/Sand Footprint"
{
    Properties
    {
        _Opacity ("Opacity",Range(0,1))=.8
        [HideInInspector] _Wear ("Wear",Float)=0
        [HideInInspector] _Flow ("Wind",Vector)=(1,0,0,0)
    }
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
                float _Opacity;
                float _Wear;
                float4 _Flow;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS);o.color=input.color;o.uv=input.uv;return o;}
            half4 Frag(Varyings input):SV_Target
            {
                float amount=saturate(_Wear);
                float noise=frac(sin(dot(floor(input.uv*float2(5,9)),float2(12.9898,78.233)))*43758.5453);
                float2 direction=_Flow.xy/max(length(_Flow.xy),.001);
                float along=dot(input.uv-.5,direction)*.707+.5;
                float threshold=lerp(-.35,1.35,amount);
                float edge=smoothstep(threshold-.12,threshold+.12,along+noise*.13);
                if(length(_Flow.xy)<.01)edge=1;
                half4 color=input.color;color.a*=_Opacity*(1-amount)*edge;return color;
            }
            ENDHLSL
        }
    }
}
