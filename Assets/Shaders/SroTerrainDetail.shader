Shader "Elsaidy/SroTerrainDetail"
{
    Properties
    {
        _MainTex ("Base (RGB) Alpha (A)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff (0 = opaque)", Range(0,1)) = 0
        _LightmapTex ("Region Baked Lightmap (RGB)", 2D) = "white" {}
        _LightmapRect ("Lightmap World Rect (x0,z0,invW,invH)", Vector) = (9504,1440,0.00347222,0.00347222)
        _UseLightmap ("Use Lightmap (0/1)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150
        Cull Off

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed _Cutoff;
            sampler2D _LightmapTex;
            float4 _LightmapRect;
            fixed _UseLightmap;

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
                float3 worldNormal : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                float3 worldPos : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                if (_Cutoff > 0.001)
                {
                    clip(col.a - _Cutoff);
                }

                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float ndotl = saturate(dot(n, l));
                float wrap = ndotl * 0.72 + 0.28;
                fixed3 lit = col.rgb * (UNITY_LIGHTMODEL_AMBIENT.rgb + _LightColor0.rgb * wrap);

                if (_UseLightmap > 0.5)
                {
                    float2 lmUv = (i.worldPos.xz - _LightmapRect.xy) * _LightmapRect.zw;
                    if (lmUv.x >= 0.0 && lmUv.x <= 1.0 && lmUv.y >= 0.0 && lmUv.y <= 1.0)
                    {
                        fixed3 lm = tex2D(_LightmapTex, lmUv).rgb;
                        lit *= lm;
                    }
                }

                fixed4 outCol = fixed4(lit, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Mobile/Diffuse"
}
