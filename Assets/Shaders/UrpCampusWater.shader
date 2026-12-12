Shader "FicctModulo236/URP Campus Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.12, 0.36, 0.38, 0.82)
        _DeepColor ("Deep Color", Color) = (0.04, 0.14, 0.17, 0.94)
        _SpecularColor ("Specular Color", Color) = (0.85, 0.95, 1.0, 1.0)
        _WaveSpeed ("Wave Speed", Range(0.1, 3.0)) = 0.85
        _WaveScale ("Wave Scale", Range(0.1, 5.0)) = 1.6
        _WaveHeight ("Wave Height", Range(0.0, 0.15)) = 0.025
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.2
        _Smoothness ("Smoothness", Range(0.1, 1.0)) = 0.88
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _SpecularColor;
                half _WaveSpeed;
                half _WaveScale;
                half _WaveHeight;
                half _FresnelPower;
                half _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float wave1 = sin(posWS.x * _WaveScale + t) * cos(posWS.z * _WaveScale * 0.8 + t * 0.9);
                float wave2 = sin((posWS.x + posWS.z) * _WaveScale * 1.7 - t * 1.3);
                posWS.y += (wave1 + wave2 * 0.5) * _WaveHeight;

                OUT.positionWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogCoord = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = IN.positionWS.xz * _WaveScale;
                float nx = cos(p.x + t) * 0.08 + cos((p.x + p.y) * 1.7 - t * 1.3) * 0.05;
                float nz = sin(p.y * 0.8 + t * 0.9) * 0.08 + sin((p.x - p.y) * 1.4 + t * 1.1) * 0.05;
                float3 N = normalize(IN.normalWS + float3(nx, 0.0, nz));

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, fresnel * 0.85 + 0.15);

                half ndotl = saturate(dot(N, L)) * 0.5 + 0.5;
                half spec = pow(saturate(dot(N, H)), _Smoothness * 128.0) * _Smoothness;
                half3 color = baseCol * (mainLight.color * ndotl + 0.25) + _SpecularColor.rgb * spec * mainLight.color;

                color = MixFog(color, IN.fogCoord);
                half alpha = lerp(_DeepColor.a, _ShallowColor.a, 1.0 - fresnel * 0.5);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
