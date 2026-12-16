using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace EyesOnTheLight.Scenery
{
    /// <summary>One color transform, no depth/opaque copy. RG swaps the output into cameraColor.</summary>
    public sealed class StormLensFeature : ScriptableRendererFeature
    {
        public Material material;
        private LensPass pass;
        public override void Create() => pass = new LensPass();
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            Camera camera = data.cameraData.camera;
            if (material == null || camera.cameraType != CameraType.Game) return;
            StormLens lens = camera.GetComponent<StormLens>();
            if (lens == null)
                foreach (var root in camera.gameObject.scene.GetRootGameObjects())
                {
                    lens = root.GetComponentInChildren<StormLens>();
                    if (lens != null) break;
                }
            if (lens == null) return;
            lens.PrepareForCamera(camera);
            if (!lens.CanRender) return;
            pass.Setup(material, lens.Rain, lens.Rush, lens.EffectTime, data.cameraData.xrRendering ? 4 : 6);
            renderer.EnqueuePass(pass);
        }
        private sealed class LensPass : ScriptableRenderPass
        {
            private Material material;
            private Vector4 strengths;
            public LensPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }
            public void Setup(Material value, float rain, float rush, float time, int blurSamples)
            { material = value; strengths = new Vector4(rain, rush, time, blurSamples); }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                desc.name = "StormLens Color";
                desc.clearBuffer = false;
                // Resolve MSAA input through the graph's sampled read; output is a post-effect color.
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                var destination = graph.CreateTexture(desc);
                var properties = new MaterialPropertyBlock();
                properties.SetVector("_StormLens", strengths);
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0);
                parameters.propertyBlock = properties;
                graph.AddBlitPass(parameters, passName: "StormLens");
                resources.cameraColor = destination;
            }
        }
    }
}
