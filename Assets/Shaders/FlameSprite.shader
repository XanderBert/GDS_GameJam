// Unlit sprite shader that bends the texture sideways per pixel.
// the bend grows toward the tip.
Shader "Custom/FlameSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _WaveAmount ("Wave Amount", Float) = 0.006
        _WaveFrequency ("Wave Frequency", Float) = 1.2
        _WaveSpeed ("Wave Speed", Float) = 3
        _FlameHeight ("Flame Max Height", Float) = 5
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "DisableBatching" = "True" // Keep object space intact so the base of each flame is known.
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float height : TEXCOORD1;
                float phase : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _WaveAmount;
                float _WaveFrequency;
                float _WaveSpeed;
                float _FlameHeight;
                float4 _Tint;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color * _Tint;
                output.uv = input.uv;
                output.height = saturate(input.positionOS.y / _FlameHeight);
                output.phase = TransformObjectToWorld(float3(0, 0, 0)).x * 3.7; // World x offsets the wave so stacked flames don't move in sync.
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float h = input.height;
                float t = _Time.y * _WaveSpeed + input.phase;
                float wave = sin(t + h * _WaveFrequency * 6.2832)
                           + 0.5 * sin(t * 1.7 + h * _WaveFrequency * 13.0);

                float2 uv = input.uv;
                uv.x += wave * _WaveAmount * h * h;

                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * input.color;
            }
            ENDHLSL
        }
    }
}
