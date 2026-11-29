// Kezor/Fx (URP): partículas, rastros, raios e marcas no chão das skills. Sem textura: a forma sai da própria UV
// (_Mode). Mistura pré-multiplicada (One, OneMinusSrcAlpha): os brilhos saem com alfa 0 e somam na cena (o Bloom do
// Volume pega acima de 1); a fumaça (_Mode 7) sai com alfa e cobre o que está atrás.
//   0 brilho macio · 1 rastro/feixe (UV.y atravessa) · 2 anel · 3 estrela de 4 pontas · 4 lasca
//   5 rachadura/choque · 6 círculo mágico · 7 fumaça
Shader "Kezor/Fx"
{
    Properties
    {
        _Mode ("Forma", Float) = 0
        _Intensity ("Intensidade (HDR)", Float) = 3
        [HDR] _Color ("Cor (multiplica a do vértice)", Color) = (1,1,1,1)
        _Spin ("Giro do desenho (graus)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "KezorFx"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Mode;
                half _Intensity;
                half4 _Color;
                half _Spin;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half RingAt(float r, float at, float k) { half d = saturate(1.0 - abs(r - at) * k); return d * d + pow(d, 8) * 1.5; }

            half Shape(float2 uv)
            {
                float2 p = uv * 2.0 - 1.0;
                float s = radians(_Spin), cs = cos(s), sn = sin(s);
                p = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
                float r = length(p);
                half g = saturate(1.0 - r);
                if (_Mode < 0.5) return g * g * 0.8 + pow(g, 6) * 1.8;                                    // brilho com miolo quente
                if (_Mode < 1.5)
                {                                                                                          // rastro/feixe: some nas bordas (a cauda some pela cor)
                    half a = saturate(1.0 - abs(uv.y * 2.0 - 1.0));
                    return a * a * 0.7 + pow(a, 10) * 1.8;
                }
                if (_Mode < 2.5) return RingAt(r, 0.82, 7.0) * step(r, 1.0) + g * 0.10;                   // anel
                float ang = atan2(p.y, p.x);
                if (_Mode < 3.5)
                {                                                                                          // estrela de 4 pontas
                    half rays = saturate(1.0 - abs(p.x) * 9.0) + saturate(1.0 - abs(p.y) * 9.0);
                    return pow(g, 3) * 1.4 + rays * pow(g, 1.6) * 1.1;
                }
                if (_Mode < 4.5) return saturate(1.0 - (abs(p.x) * 2.6 + abs(p.y))) * 1.6;                // lasca (losango fino)
                if (_Mode < 5.5)
                {                                                                                          // rachadura / choque no chão
                    half cr = pow(abs(cos(ang * 3.0)), 24) + pow(abs(cos(ang * 5.0 + 1.3)), 40) * 0.8 + pow(abs(cos(ang * 7.0 + 0.4)), 60) * 0.6;
                    return cr * pow(g, 0.7) * 1.6 + pow(g, 5) * 0.9;
                }
                if (_Mode < 6.5)
                {                                                                                          // círculo mágico: dois anéis e um hexagrama
                    half hex = 0;
                    [unroll] for (int k = 0; k < 3; k++)
                    {
                        float a = k * 1.0471976;                                                           // 60°
                        float2 dir = float2(cos(a), sin(a));
                        float dl = abs(dot(p, float2(-dir.y, dir.x)) - 0.31);
                        float dl2 = abs(dot(p, float2(-dir.y, dir.x)) + 0.31);
                        hex += saturate(1.0 - dl * 26.0) + saturate(1.0 - dl2 * 26.0);
                    }
                    hex *= step(r, 0.64);
                    half ticks = pow(abs(cos(ang * 12.0)), 30) * step(0.68, r) * step(r, 0.8);
                    return (RingAt(r, 0.92, 22.0) + RingAt(r, 0.66, 26.0) * 0.8 + hex * 0.7 + ticks * 0.8) * step(r, 1.0) + g * 0.08;
                }
                return g * g * (3.0 - 2.0 * g);                                                            // fumaça
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half m = Shape(i.uv);
                half4 c = i.color * _Color;
                if (_Mode > 6.5)
                {   // fumaça: cor sem HDR, com alfa (pré-multiplicada)
                    half a = saturate(m * c.a);
                    return half4(c.rgb * a, a);
                }
                return half4(c.rgb * (c.a * m * _Intensity), 0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
