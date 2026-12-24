using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace NprLab
{
    /// <summary>Copies motion vectors and depth to a readable target. Does nothing, and costs nothing, unless Target is set.</summary>
    public sealed class AuxCaptureFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;
        public static RTHandle Target;

        Material material;
        AuxPass pass;

        public void SetShader(Shader s) => shader = s;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new AuxPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (Target == null || material == null || renderingData.cameraData.cameraType != CameraType.Game) return;
            pass.material = material;
            pass.ConfigureInput(ScriptableRenderPassInput.Motion | ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class AuxPass : ScriptableRenderPass
        {
            public Material material;
            static readonly int MotionId = Shader.PropertyToID("_AuxMotion"), DepthId = Shader.PropertyToID("_AuxDepth");
            static readonly int ScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            static readonly MaterialPropertyBlock Block = new();

            sealed class PassData { public TextureHandle motion, depth; public Material material; }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                if (!res.motionVectorColor.IsValid() || !res.cameraDepthTexture.IsValid()) return;
                TextureHandle target = graph.ImportTexture(Target);
                using var builder = graph.AddRasterRenderPass<PassData>("NPR Lab Aux Capture", out var data);
                data.motion = res.motionVectorColor; data.depth = res.cameraDepthTexture; data.material = material;
                builder.UseTexture(data.motion);
                builder.UseTexture(data.depth);
                builder.SetRenderAttachment(target, 0);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (PassData d, RasterGraphContext ctx) =>
                {
                    Block.Clear();
                    Block.SetTexture(MotionId, d.motion);
                    Block.SetTexture(DepthId, d.depth);
                    Block.SetVector(ScaleBiasId, new Vector4(1, 1, 0, 0));
                    ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, Block);
                });
            }
        }
    }
}
