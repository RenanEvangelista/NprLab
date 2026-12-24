using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using BlitMaterialParameters = UnityEngine.Rendering.RenderGraphModule.Util.RenderGraphUtils.BlitMaterialParameters;

namespace NprLab
{
    /// <summary>One fullscreen pass: plate slip, grade and grain. It replaces the camera colour, so nothing is copied back.</summary>
    public sealed class VerseCompositeFeature : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;
        public static bool Enabled = true;

        Material material;
        CompositePass pass;

        public void SetShader(Shader s) => shader = s;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new CompositePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing, requiresIntermediateTexture = true };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!Enabled || material == null || renderingData.cameraData.cameraType != CameraType.Game) return;
            pass.material = material;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class CompositePass : ScriptableRenderPass
        {
            public Material material;

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var res = frameData.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer) return;
                TextureHandle source = res.activeColorTexture;
                TextureDesc desc = graph.GetTextureDesc(source);
                desc.name = "_VerseComposite"; desc.clearBuffer = false; desc.msaaSamples = MSAASamples.None; desc.depthBufferBits = DepthBits.None;
                TextureHandle target = graph.CreateTexture(desc);
                graph.AddBlitPass(new BlitMaterialParameters(source, target, material, 0), "Verse Composite");
                res.cameraColor = target;
            }
        }
    }
}
