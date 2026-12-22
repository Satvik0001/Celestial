Shader "Celestial/SkyTone"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sky", 2D) = "white" {}
        _Zenith ("Zenith", Color) = (0,.05,.1,1)
        _Horizon ("Horizon", Color) = (.2,.3,.4,1)
        _Glow ("Starlight", Color) = (.7,.9,1,1)
        _Strength ("Tint", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Zenith, _Horizon, _Glow;
            half _Strength;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            V vert(appdata_full v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.tint=v.color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 source=tex2D(_MainTex,i.uv).rgb;
                half value=dot(source,half3(.25,.52,.23));
                half3 ink=lerp(_Zenith.rgb*.32,_Horizon.rgb,saturate(value*5.1));
                half3 sky=lerp(ink,_Glow.rgb,saturate((value-.196)*1.7));
                sky+=saturate((value-.6)*1.9);
                return half4(lerp(source,sky,_Strength),1)*i.tint;
            }
            ENDCG
        }
    }
}
