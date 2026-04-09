Shader "Custom/PerspectiveWarp"
{
    Properties
    {
        _MainTex ("Source Texture", 2D) = "white" {}
    }
    SubShader
    {
        // UI veya post-process cizimlerinde Z-buffer'a ihtiyacimiz yok
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4x4 _InverseH;
            float2 _SrcSize;
            float2 _DstSize;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // OpenCV koordinatlarina gecis (Sol-ust orjinli)
                float dst_x = i.uv.x * _DstSize.x;
                float dst_y = (1.0 - i.uv.y) * _DstSize.y;

                // Ters Homografi matrisi ile pikselin orijinal konumunu bul
                float z = _InverseH[2][0] * dst_x + _InverseH[2][1] * dst_y + _InverseH[2][2];
                float src_x = (_InverseH[0][0] * dst_x + _InverseH[0][1] * dst_y + _InverseH[0][2]) / z;
                float src_y = (_InverseH[1][0] * dst_x + _InverseH[1][1] * dst_y + _InverseH[1][2]) / z;

                // Kameranin gorus alani disina cikan (fazlalik) kisimlari siyah yap
                if (src_x < 0 || src_x >= _SrcSize.x || src_y < 0 || src_y >= _SrcSize.y)
                    return fixed4(0, 0, 0, 0);

                // Unity'nin Sol-alt orjinli UV sistemine geri cevir
                float2 src_uv = float2(src_x / _SrcSize.x, 1.0 - (src_y / _SrcSize.y));
                return tex2D(_MainTex, src_uv);
            }
            ENDCG
        }
    }
}