using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Kezor.Tests.PlayMode
{
    /// <summary>Primeiro teste de PlayMode: confere as regras de render do ADR-0007 com o jogo rodando.</summary>
    public class RenderPipelineTests
    {
        [Test]
        public void ActivePipeline_IsKezorUrp()
        {
            // ADR-0007 Decisão 1: um pipeline só, URP, com os assets Kezor_URP_*.
            var rp = GraphicsSettings.currentRenderPipeline;
            Assert.IsNotNull(rp, "nenhum render pipeline ativo: o projeto caiu no Built-in");
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(rp);
            StringAssert.StartsWith("Kezor_URP", rp.name);
        }

        [Test]
        public void SrpBatcher_IsOn()
        {
            // ADR-0007 Decisão 3: o SRP Batcher fica ligado nos três níveis.
            Assert.IsTrue(GraphicsSettings.useScriptableRenderPipelineBatching);
        }

        [UnityTest]
        public IEnumerator OneFrame_Advances()
        {
            int before = Time.frameCount;
            yield return null;
            Assert.Greater(Time.frameCount, before);
        }
    }
}
