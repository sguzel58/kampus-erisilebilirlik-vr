// Bina önü zemini: fotoğraftan düzeltilmiş gerçek parke dokusu, dünya koordinatında döşenir;
// uzaklaştıkça ufuk rengine karışır (tek fotoğrafın kapsamadığı yönlerde sert kenar oluşmasın).
Shader "Campus/GroundUnlit"
{
    Properties { _MainTex ("Parke", 2D) = "gray" {} _Tile ("Döşeme (m)", Float) = 1 _Fade ("Ufuk", Color) = (0.66,0.74,0.82,1)
                 _Near ("Kaybolma başı", Float) = 9 _Far ("Kaybolma sonu", Float) = 32 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Tile, _Near, _Far; fixed4 _Fade;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert (appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); o.world = mul(unity_ObjectToWorld, v.vertex).xyz; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 c = tex2D(_MainTex, i.world.xz / _Tile).rgb;
                float d = distance(i.world.xz, _WorldSpaceCameraPos.xz);
                return fixed4(lerp(c, _Fade.rgb, smoothstep(_Near, _Far, d)), 1);
            }
            ENDCG
        }
    }
}
