// FILE: ARShadowReceiver.shader
Shader "Custom/ARShadowReceiver"
{
    Properties
    {
        _ShadowColor ("Warna Bayangan", Color) = (0.1, 0.1, 0.1, 0.55)
    }
    SubShader
    {
        // Antrean Render Transparan agar video kamera di bawahnya tetap terlihat
        Tags { "Queue"="AlphaTest" "RenderType"="Transparent" "IgnoreProjector"="True" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                LIGHTING_COORDS(0,1)
            };

            fixed4 _ShadowColor;

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Menghitung atenuasi cahaya (bayangan yang jatuh dari Directional Light)
                float attenuation = LIGHT_ATTENUATION(i);

                // Jika lantai terkena bayangan (attenuation < 1), buat piksel gelap transparan
                fixed4 col = _ShadowColor;
                col.a = (1.0 - attenuation) * _ShadowColor.a;
                return col;
            }
            ENDCG
        }
    }
    Fallback "Transparent/Cutout/VertexLit"
}
