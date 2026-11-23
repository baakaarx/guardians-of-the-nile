Shader "Nile/Flowing Blue Nile"
{
    Properties
    {
        _DeepColor ("Deep Nile", Color) = (0.012, 0.105, 0.145, 0.96)
        _ShallowColor ("Shallow Water", Color) = (0.035, 0.31, 0.34, 0.88)
        _SunGlint ("Sun Glint", Color) = (0.83, 0.9, 0.72, 1)
        _FoamColor ("Bank Foam", Color) = (0.62, 0.78, 0.69, 0.8)
        _FlowSpeed ("Flow Speed", Range(0.1, 4)) = 1.1
        _WaveScale ("Ripple Scale", Range(1, 18)) = 8
        _WaveStrength ("Wave Height", Range(0, 0.12)) = 0.035
        _FresnelPower ("Fresnel", Range(1, 8)) = 3.2
        _Glossiness ("Glossiness", Range(0, 1)) = 0.88
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _DeepColor, _ShallowColor, _SunGlint, _FoamColor;
            float _FlowSpeed, _WaveScale, _WaveStrength, _FresnelPower, _Glossiness;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float wave : TEXCOORD2;
            };

            float WaveField(float2 uv, float time)
            {
                float s = _WaveScale;
                float a = sin(uv.y * s - time * _FlowSpeed + sin(uv.x * 7.0 + time * 0.19) * 0.72);
                float b = sin(uv.y * s * 1.91 + uv.x * 3.1 - time * _FlowSpeed * 1.37);
                float c = sin(uv.y * s * 0.51 - uv.x * 5.4 - time * _FlowSpeed * 0.63);
                return a * 0.52 + b * 0.29 + c * 0.19;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float t = _Time.y;
                float wave = WaveField(v.uv, t);
                v.vertex.y += wave * _WaveStrength;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                o.wave = wave;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                float wave = WaveField(uv, t);
                float edge = abs(uv.x * 2.0 - 1.0);
                float crest = saturate(wave * 0.5 + 0.48);
                float shallow = saturate(edge * 0.62 + crest * 0.2);
                float3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, shallow);

                // Long diagonal ripples and small broken glints travel downstream.
                float streak = sin((uv.y * 34.0 - uv.x * 4.7) - t * _FlowSpeed * 4.2 + sin(uv.x * 17.0 + uv.y * 5.0) * 1.3);
                float glint = pow(saturate(streak * 0.5 + 0.5), 18.0) * (0.08 + crest * 0.22);
                float3 normal = normalize(float3(
                    cos(uv.x * 12.0 + uv.y * 3.2 - t * _FlowSpeed) * 0.105,
                    1.0,
                    cos(uv.y * _WaveScale - t * _FlowSpeed) * 0.16));
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 lightDir = normalize(UnityWorldSpaceLightDir(i.worldPos));
                float3 halfDir = normalize(viewDir + lightDir);
                float specular = pow(saturate(dot(normal, halfDir)), lerp(24.0, 112.0, _Glossiness));
                float fresnel = pow(1.0 - saturate(dot(normal, viewDir)), _FresnelPower);

                float bankFoam = smoothstep(0.78, 0.99, edge) * (0.42 + crest * 0.58);
                float rippleFoam = smoothstep(0.84, 0.99, crest) * 0.14;
                color = lerp(color, _FoamColor.rgb, saturate(bankFoam * 0.68 + rippleFoam));
                color += _SunGlint.rgb * (glint * 0.44 + specular * 0.68 + fresnel * 0.06);

                float alpha = lerp(_DeepColor.a, _ShallowColor.a, shallow);
                alpha = saturate(alpha + fresnel * 0.04 + bankFoam * 0.08);
                return fixed4(color, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
