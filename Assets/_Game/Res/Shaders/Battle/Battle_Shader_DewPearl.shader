Shader "S/Battle/Dew Pearl"
{
    Properties
    {
        _Color ("Mint", Color) = (0.52, 0.94, 0.80, 1)
        _Shade ("Sea green", Color) = (0.34, 0.69, 0.59, 1)
        _Light ("Pale celadon", Color) = (0.90, 0.98, 0.84, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color, _Shade, _Light;
            float _ArenaNightBlend;
            struct Vertex { float4 pos : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Interpolator { float4 pos : SV_POSITION; float3 normalVS : TEXCOORD0; };

            Interpolator vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                // Low-order stretch and a travelling side ripple keep one continuous water surface.
                float phase = _Time.y * 3.14 + UNITY_MATRIX_M._m03 * 0.83 + UNITY_MATRIX_M._m23 * 1.37;
                float stretch = 1.0 + 0.047 * sin(phase);
                float radial = rsqrt(stretch);
                float ripple = sin(2.0 * phase + 0.8);
                float h = v.pos.y / 0.147;
                float3 p = v.pos.xyz * float3(radial, stretch, radial);
                p.x += 0.009 * (h * h - 0.3) * ripple;
                // Inverse-transpose of the deformation also moves the edges of the light bands.
                float3 n = v.normal / float3(radial, stretch, radial);
                n.y -= n.x * (0.018 / 0.147) * h * ripple / stretch;
                Interpolator o;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.normalVS = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(n));
                return o;
            }
            fixed4 frag(Interpolator i) : SV_Target
            {
                float light = dot(normalize(i.normalVS), normalize(float3(-0.64, 0.70, 0.33)));
                float aa = max(fwidth(light), 0.001);
                fixed3 color = lerp(_Shade.rgb, _Color.rgb, smoothstep(0.10-aa, 0.10+aa, light));
                color = lerp(color, _Light.rgb, smoothstep(0.76-aa, 0.76+aa, light));
                color *= lerp(float3(1,1,1), float3(0.84,0.90,0.98), saturate(_ArenaNightBlend));
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
