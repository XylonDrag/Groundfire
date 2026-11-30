// Groundfire — bubble shader (2026-11-30, Jesse: bubbles like Deep Odyssey).
// Port of Deep's assets/native/presentation/bubble.gdshader (see
// OceanBubbles.cs for the source notes). One deliberate change:
// Deep renders with fog_disabled (its fog is long-range volumetric);
// Groundfire's underwater fog is 0-55 m, so this shader takes scene
// fog (multi_compile_fog) or the bubbles would glow through it.
Shader "Groundfire/Bubble"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float r = length(p);
                float width = max(0.085, fwidth(r) * 0.65);
                float rim = exp(-pow((r - 0.76) / width, 2.0)) * 0.085 / width;
                float glint = exp(-dot(p - float2(-0.32, -0.42), p - float2(-0.32, -0.42)) * 65.0);
                float mist = pow(max(0.0, 1.0 - r), 2.0);
                float3 albedo = input.color.rgb * lerp(float3(0.55, 0.73, 0.8), float3(0.92, 1.0, 1.0), clamp(rim + glint, 0.0, 1.0));
                float alpha = (rim * 0.7 + glint * 0.8 + mist * 0.09) * input.color.a * (1.0 - smoothstep(0.92, 1.0, r));
                float4 col = float4(albedo, alpha);
                col.rgb = MixFog(col.rgb, input.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
}
