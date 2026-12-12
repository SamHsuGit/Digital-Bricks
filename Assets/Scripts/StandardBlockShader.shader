Shader "Minecraft/Blocks" {

	Properties {
		_MainTex ("Block Texture Atlas", 2D) = "white" {}
	}

	SubShader {
		
		Tags {"RenderType"="Opaque"}
		LOD 100
		Lighting Off

		Pass {
			CGPROGRAM
				#pragma vertex vertFunction
				#pragma fragment fragFunction
				#pragma target 2.0
				#include "UnityCG.cginc"
				struct appdata {
					float4 vertex : POSITION;
					float2 uv : TEXCOORD0;
					float4 color : COLOR;
				};
				struct v2f {
					float4 vertex : SV_POSITION;
					float2 uv : TEXCOORD0;
					float4 color : COLOR;
				};
				sampler2D _MainTex;
				float GlobalLightLevel;
				float minGlobalLightLevel;
				float maxGlobalLightLevel;

				v2f vertFunction (appdata v) {
					v2f o;
					o.vertex = UnityObjectToClipPos(v.vertex);
					o.uv = v.uv;
					o.color = v.color;
					return o;
				}
				fixed4 fragFunction (v2f i) : SV_Target {
					fixed4 col = tex2D (_MainTex, i.uv);
					float shade = (maxGlobalLightLevel - minGlobalLightLevel) * GlobalLightLevel + minGlobalLightLevel;
					shade *= i.color.a;
					shade = clamp (1 - shade, minGlobalLightLevel, maxGlobalLightLevel);
					clip(col.a - 1);
					col = lerp(col, float4(0, 0, 0, 1), shade); // shade is the amount the texture gets tinted for block lighting
					return col;
				}

				// does nothing, copied from urp lit
				// #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_ON
            	// #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_ON
            	// #pragma shader_feature_local_fragment _SCREENSPACEREFLECTIONS_ON
				ENDCG
		}
	}
}