Shader "Game/SceneFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Coverage ("Coverage", Float) = 0
        _Style ("Style", Float) = 0
        _Softness ("Softness", Float) = 0
        _Divisions ("Divisions", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(float4 vertex : POSITION, half4 color : COLOR)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.screen = ComputeScreenPos(output.position);
                output.color = color;
                return output;
            }

            float _Coverage, _Style, _Softness, _Divisions;

            // 画面上の各点が覆われる順番を 0..1 で返す。
            float threshold(float2 uv)
            {
                if (_Style == 1) return uv.x;
                if (_Style == 2) return 1 - uv.x;
                if (_Style == 3) return 1 - uv.y;
                if (_Style == 4) return uv.y;
                float2 centered = abs(uv * 2 - 1);
                if (_Style == 5) return 1 - centered.x;
                if (_Style == 6) return 1 - centered.y;
                if (_Style == 7)
                    return 1 - length(centered * _ScreenParams.xy) / length(_ScreenParams.xy);
                if (_Style == 8) return (uv.x + 0.4 * (1 - uv.y)) / 1.4;
                if (_Style == 9) return frac((1 - uv.y) * _Divisions);

                float2 grid = float2(max(1, round(_Divisions * _ScreenParams.x / _ScreenParams.y)), _Divisions);
                float2 cell = floor(uv * grid);
                float random = frac(52.982 * frac(dot(cell, float2(0.06711, 0.00584))));
                return 0.6 * random + 0.4 * (cell.x + cell.y) / (grid.x + grid.y);
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = input.color;
                if (_Coverage <= 0) return 0;
                if (_Coverage >= 1 || _Style == 0) return color;
                float2 uv = saturate(input.screen.xy / input.screen.w);
                float edge = max(_Softness, 1.0 / min(_ScreenParams.x, _ScreenParams.y));
                float progress = lerp(-edge, 1 + edge, _Coverage);
                color.a *= 1 - smoothstep(progress - edge, progress + edge, threshold(uv));
                return color;
            }
            ENDCG
        }
    }
}
