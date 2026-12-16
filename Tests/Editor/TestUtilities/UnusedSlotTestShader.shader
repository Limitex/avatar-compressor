// Test-only shader with a few texture slots. UnusedSlotPruner tests use it to build materials with
// real bindings, so they go through the actual Material.GetTexture and SetTexture calls. It also
// declares the lilToon AudioLink properties (_UseAudioLink, _AudioLinkUVMode, _AudioLinkMask) that
// the AudioLink mask guard reads. No built-in shader declares those, which is why the tests need a
// custom shader. The pruner gets the unused decision from an injected optimizer.
Shader "Hidden/LAC/Tests/UnusedSlot"
{
    Properties
    {
        _MainTex ("Main", 2D) = "white" {}
        _EmissionMap ("Emission", 2D) = "black" {}
        _BumpMap ("Bump", 2D) = "bump" {}
        _UseAudioLink ("Use AudioLink", Float) = 0
        _AudioLinkUVMode ("AudioLink UV Mode", Float) = 0
        _AudioLinkMask ("AudioLink Mask", 2D) = "black" {}
    }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return fixed4(0, 0, 0, 1);
            }
            ENDCG
        }
    }
}
