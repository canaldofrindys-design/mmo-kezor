using Kezor.Core.Visual;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Aplica a proporção do guia de arte (<see cref="HeroProportion"/>) no herói montado, depois de vestir as peças e de
    /// esconder a pele coberta e antes do <see cref="SkinRig"/>: cabeça e elmo menores, braços, pernas, luvas, calças e
    /// botas afinando até a ponta, ombreiras da armadura mais largas. Vale igual para todo corpo e todo set, sem
    /// reexportar nada do Blender; armas, escudos, asas e montaria ficam como estão. Só chamado ao montar o herói (não roda
    /// por quadro). Exemplo: <c>HeroShape.Apply(rig);</c>
    /// </summary>
    public static class HeroShape
    {
        /// <summary>Proporção em uso; <see cref="HeroProportion.Off"/> volta ao modelo original.</summary>
        public static HeroProportion Settings = HeroProportion.Default;

        private const string Mark = "_forma";

        public static void Apply(Rig rig)
        {
            if (rig.LegL == null || rig.ArmL == null) return;
            var body = rig.Body;
            float s = body.InverseTransformPoint(rig.LegL.position).y / HeroProportion.LegTop;
            if (s < 0.3f) return;
            float sx = body.InverseTransformPoint(rig.ArmL.position).x < 0 ? -1f : 1f;   // o FBX espelha o X
            var verts = new System.Collections.Generic.List<Vector3>();
            foreach (var mf in rig.Root.GetComponentsInChildren<MeshFilter>(true))
            {
                var src = mf.sharedMesh;
                if (src == null || !src.isReadable || src.name.EndsWith(Mark)) continue;
                var part = PartOf(mf.transform, rig);
                if (part == HeroPart.None) continue;
                var mesh = src.name.EndsWith("_coberto") ? src : Object.Instantiate(src);   // a cópia do HideCovered já é só deste herói
                mesh.name = src.name + Mark;
                mesh.GetVertices(verts);
                var toBody = body.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var back = toBody.inverse;
                for (int i = 0; i < verts.Count; i++)
                {
                    var q = toBody.MultiplyPoint3x4(verts[i]) / s;          // corpo do Unity → esqueleto do Blender
                    var (x, y, z) = Settings.Apply(part, q.x * sx, q.z, q.y);
                    verts[i] = back.MultiplyPoint3x4(new Vector3(x * sx, z, y) * s);
                }
                mesh.SetVertices(verts);
                mesh.RecalculateBounds();
                mf.sharedMesh = mesh;
            }
        }

        /// <summary>Qual ajuste a malha recebe, pelo osso em que ela está pendurada.</summary>
        private static HeroPart PartOf(Transform t, Rig rig)
        {
            bool armor = false;
            for (var p = t; p != null && p != rig.Root; p = p.parent)
            {
                var n = p.name;
                if (n.StartsWith("Arma_") || n.StartsWith("Escudo_") || n.StartsWith("Asas") || n == "Wings" || n == "Montaria") return HeroPart.None;
                if (n.EndsWith("_Armadura")) armor = true;
                if (p == rig.Head) return HeroPart.Head;
                if (p == rig.ArmL || p == rig.ArmR) return HeroPart.Arm;
                if (p == rig.LegL || p == rig.LegR) return HeroPart.Leg;
                if (p == rig.Body) return armor ? HeroPart.Shoulder : HeroPart.None;
            }
            return HeroPart.None;
        }
    }
}
