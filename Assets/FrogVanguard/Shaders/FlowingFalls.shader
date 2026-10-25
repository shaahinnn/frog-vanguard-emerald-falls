Shader "FrogVanguard/FlowingFalls"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustrated valley", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlowTime ("Gameplay clock", Float) = 0
        _FlowStrength ("Flow strength", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _FlowTime;
                float _FlowStrength;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv; output.color = input.color * _Color; return output;
            }
            float BoxMask(float2 uv, float4 rect)
            {
                float2 inward = min(uv - rect.xy, rect.zw - uv);
                return smoothstep(0, .008, inward.x) * smoothstep(0, .012, inward.y);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 still = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                // These restrained masks follow the painted waterfalls. Sky, ruins and foliage stay still.
                float region = BoxMask(uv, float4(.625,.275,.743,.702));
                region = max(region, BoxMask(uv, float4(.228,.417,.267,.594)));
                region = max(region, BoxMask(uv, float4(.404,.428,.469,.619)));
                region = max(region, BoxMask(uv, float4(.552,.212,.613,.397)));
                region = max(region, BoxMask(uv, float4(.297,.224,.341,.342)));
                region = max(region, BoxMask(uv, float4(.831,.336,.861,.559)));
                region = max(region, BoxMask(uv, float4(.370,.648,.401,.772)));
                region = max(region, BoxMask(uv, float4(.463,.645,.492,.725)));
                float waterColor = smoothstep(.025,.16, still.b - still.r * .85) * smoothstep(-.05,.08, still.b - still.g * .83);
                float flow = saturate(region * waterColor * _FlowStrength);
                float streak = sin(uv.x * 560 + sin(uv.y * 19) * 3);
                float down = sin(uv.y * 186 + _FlowTime * 16 + streak * 1.8);
                float fine = sin(uv.y * 392 + _FlowTime * 28 + uv.x * 83);
                float2 offset = float2(sin(uv.y * 100 + _FlowTime * 6) * .0014,
                    sin(uv.y * 160 + _FlowTime * 13 + streak) * .0045) * flow;
                half4 moving = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv + offset));
                moving.rgb *= 1 + (down * .075 + fine * .028) * flow;
                moving.rgb += half3(.015,.045,.05) * pow(saturate(down), 7) * flow;
                half4 color = lerp(still, moving, flow);
                // Only the painted lower pool receives horizontally travelling reflection ripples.
                float pool = (1 - smoothstep(.105,.145,uv.y)) * waterColor;
                float ripple = sin(uv.y * 680 + sin(uv.x * 33 + _FlowTime * 1.8) * 3 - _FlowTime * 4);
                color.rgb += half3(.035,.065,.06) * ripple * pool * _FlowStrength;
                return color * input.color;
            }
            ENDHLSL
        }
    }
}
