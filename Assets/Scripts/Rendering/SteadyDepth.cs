using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Keeps faces that lie close together apart far from the world's origin. The camera's matrix carries the camera's place, and a
    /// vertex shader rounds a point's depth and its distance each to about half a millimetre 4 km out; on WebGL, which has no
    /// reversed depth, their quotient then swims by centimetres and lettering flickers against its board. With the far plane at
    /// infinity both are the same sum, rounded alike, and the noise is gone. Only what the player's camera draws with changes: it
    /// culls, casts shadows and is asked about the screen with its own matrix.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SteadyDepth : MonoBehaviour
    {
        private Camera _camera;
        private UniversalAdditionalCameraData _data;
        private Pass _pass;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _data = _camera.GetUniversalAdditionalCameraData();
            _pass = new Pass();
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;

        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            // Reversed depth (not in a browser) is not rounded away, and there the endless matrix would take shaders' fog
            if (SystemInfo.usesReversedZBuffer) return;
            if (camera == _camera && !camera.orthographic) _data.scriptableRenderer?.EnqueuePass(_pass);
        }

        /// <summary>A perspective projection with its far plane at infinity: the depth row is the distance row, less twice the near plane.</summary>
        public static Matrix4x4 Endless(Matrix4x4 projection, float near)
        {
            projection.m20 = 0f;
            projection.m21 = 0f;
            projection.m22 = -1f;
            projection.m23 = -2f * near;
            return projection;
        }

        // After the pipeline has set the camera's own matrices, before anything is drawn with them
        private sealed class Pass : ScriptableRenderPass
        {
            public Pass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPrePasses;
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                CameraData data = renderingData.cameraData;
                CommandBuffer cmd = CommandBufferPool.Get();
                cmd.SetViewProjectionMatrices(data.GetViewMatrix(), Endless(data.GetProjectionMatrix(), data.camera.nearClipPlane));
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
        }
    }
}
