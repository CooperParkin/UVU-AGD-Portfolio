// A cheap animated jet flame. One quad, no textures, no script.
//
// The flame starts at the object's position and shoots along its blue (Z)
// arrow. The quad turns around that direction by itself to face the camera,
// so it looks right from any side view.
//
// It uses game time, so it freezes on pause and follows slow motion.
Shader "Custom/JetFlame"
{
    Properties
    {
        [Header(Size)]
        _Length ("Length", Range(0.1, 10)) = 2
        _Width ("Width", Range(0.05, 5)) = 0.6

        [Header(Color)]
        _CoreColor ("Core Color", Color) = (0.93, 0.98, 1, 1)
        _FlameColor ("Flame Color", Color) = (0.36, 0.78, 1, 1)
        _TailColor ("Tail Color", Color) = (0.08, 0.36, 0.95, 1)
        _Brightness ("Brightness", Range(0, 4)) = 1.2
        _Glow ("Glow (0 = solid, 1 = pure light)", Range(0, 1)) = 0.6

        [Header(Motion)]
        _Speed ("Speed", Range(0, 4)) = 1
        _Flicker ("Length Flicker", Range(0, 0.5)) = 0.14
        _Wobble ("Wobble", Range(0, 0.5)) = 0.06
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }

        Pass
        {
            Name "JetFlame"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Length;
                float _Width;
                half4 _CoreColor;
                half4 _FlameColor;
                half4 _TailColor;
                half _Brightness;
                half _Glow;
                float _Speed;
                float _Flicker;
                float _Wobble;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 flame : TEXCOORD0; // x: along, y: across, z: wave phase, w: pulse
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float along = input.uv.x;
                float across = input.uv.y * 2.0 - 1.0;

                float3x3 toWorld = (float3x3)GetObjectToWorldMatrix();
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float3 direction = mul(toWorld, float3(0, 0, 1)) * _Length;
                float halfWidth = length(mul(toWorld, float3(1, 0, 0))) * _Width * 0.5;

                // Turned around the flame's direction to face the camera.
                float3 view = GetWorldSpaceNormalizeViewDir(origin + direction * 0.5);
                float3 side = cross(direction, view);
                side /= max(length(side), 0.0001);

                float3 position = origin + direction * along + side * (across * halfWidth);
                output.positionCS = TransformWorldToHClip(position);

                // Offset by position, so two flames don't move in unison.
                float time = _Time.y * _Speed + dot(origin, float3(0.7, 1.9, 2.3));

                // The tail shortens and stretches quickly and unevenly.
                float stretch = 1.0 - _Flicker * (0.5 + 0.3 * sin(time * 31.0) + 0.2 * sin(time * 53.0 + 1.3));
                output.flame.x = along / stretch;
                output.flame.y = across;
                output.flame.z = time * 26.0;
                output.flame.w = 0.94 + 0.06 * sin(time * 43.0 + 0.7);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = input.flame.x;

                // A wave runs down the flame, growing toward the tail.
                float across = input.flame.y + _Wobble * t * sin(t * 11.0 - input.flame.z);

                // Round at the nozzle, widest just after it, then a long taper.
                float remaining = saturate(1.0 - t);
                float nozzle = saturate(t * 9.0);
                float width = sqrt(nozzle * (2.0 - nozzle)) * (0.12 + 0.88 * remaining) * 0.92;

                half body = saturate(1.0 - abs(across) / max(width, 0.001));
                body = body * body * (3.0 - 2.0 * body);

                // Fades out along the length, and softly at the nozzle.
                half strength = body * remaining * saturate(remaining * 1.6) * nozzle;

                half core = smoothstep(0.38, 0.85, strength);
                half middle = smoothstep(0.02, 0.45, strength);
                half3 color = lerp(lerp(_TailColor.rgb, _FlameColor.rgb, middle), _CoreColor.rgb, core);

                half alpha = saturate(strength * 1.7) * input.flame.w;
                return half4(color * alpha * _Brightness, alpha * (1.0 - _Glow));
            }
            ENDHLSL
        }
    }
}
