using System.Collections.Generic;
using UnityEngine;
using Kezor.Core.Characters;
using Kezor.Core.Items;

namespace Kezor.Client
{
    /// <summary>
    /// Visual fixo do herói (decisão de 2026-12-10: o equipamento não aparece no corpo). O herói é sempre o corpo base da classe
    /// com a arma inicial da classe na mão, seja qual for o item equipado; armaduras, elmos, asas e o brilho de refino continuam
    /// existindo como atributos e ícones no inventário, mas não mudam o modelo. Ficam a montaria e o mascote (companheiros, não
    /// peças do corpo) e os modelos das armas para o item no chão, o ícone e a prévia girando no inventário.
    /// </summary>
    public static class Gear
    {
        public static string BaseModel(CharacterClass c) => Models.ClassModel(c) + "Base";

        /// <summary>Arma que o herói sempre carrega (a arma inicial da classe), independente do que estiver equipado.</summary>
        public static int ClassWeaponId(CharacterClass c) => c switch
        {
            CharacterClass.Warden => 1,         // Lâmina de Ferro
            CharacterClass.Arcanist => 10,      // Cajado de Aprendiz
            CharacterClass.Bladeweaver => 50,   // Lâmina Rúnica Curta
            CharacterClass.Commander => 53,     // Lança de Recruta
            CharacterClass.Invoker => 56,       // Tomo do Eco Menor
            CharacterClass.EmberFist => 59,     // Manoplas de Couro Cru
            _ => 20,                            // Arco de Caça
        };

        /// <summary>Modelos das armas (Resources/Models/Equip), usados no chão, no ícone e na prévia do inventário.</summary>
        internal static readonly Dictionary<int, string> WeaponModels = new Dictionary<int, string>
        {
            { 1, "Arma_LaminaFerro" }, { 3, "Arma_MachadoGuerra" }, { 2, "Arma_MontanteTempestade" }, { 30, "Arma_LaminaVortice" }, { 40, "Arma_FendenteRubro" },
            { 10, "Arma_CajadoAprendiz" }, { 12, "Arma_VarinhaAmbar" }, { 11, "Arma_CajadoOraculo" }, { 41, "Arma_CetroAuroraVelada" },
            { 20, "Arma_ArcoCaca" }, { 21, "Arma_ArcoComposto" }, { 22, "Arma_ArcoVentoNorte" }, { 42, "Arma_ArcoSussurroBrasa" },
            { 120, "Escudo_Bronze" }, { 121, "Escudo_PavesJuramento" },
            { 50, "Arma_LaminaRunicaCurta" }, { 51, "Arma_SabreCrepusculo" }, { 52, "Arma_EspadaMarePrismatica" }, { 43, "Arma_LaminaAstralPartida" },
            { 53, "Arma_LancaRecruta" }, { 54, "Arma_LancaVanguarda" }, { 55, "Arma_AlabardaBastiao" }, { 44, "Arma_HasteJuramentoSolar" },
            { 56, "Arma_TomoEcoMenor" }, { 57, "Arma_SinoPrataVelada" }, { 58, "Arma_GrimorioMilEcos" }, { 45, "Arma_SinoSilencioEterno" },
            { 59, "Arma_ManoplasCouroCru" }, { 60, "Arma_ManoplasFerroFundido" }, { 61, "Arma_PunhosMagma" }, { 46, "Arma_NucleoBrasaViva" },
            // Geada Rubra (Colosso da Escarpa): modelos existentes, recoloridos em vermelho-gelo (WeaponTints)
            { 70, "Arma_MontanteTempestade" }, { 71, "Arma_CajadoOraculo" }, { 72, "Arma_ArcoVentoNorte" }, { 73, "Arma_EspadaMarePrismatica" },
            { 74, "Arma_AlabardaBastiao" }, { 75, "Arma_GrimorioMilEcos" }, { 76, "Arma_PunhosMagma" },
            // Armas do roteiro (design/gdd/items-high-tier.md §3.4): modelos existentes com tinta própria de cada faixa
            // Ossário (tier 4): modelos da Geada Rubra cor de osso
            { 77, "Arma_MontanteTempestade" }, { 78, "Arma_CajadoOraculo" }, { 79, "Arma_ArcoVentoNorte" }, { 80, "Arma_EspadaMarePrismatica" },
            { 81, "Arma_AlabardaBastiao" }, { 82, "Arma_GrimorioMilEcos" }, { 83, "Arma_PunhosMagma" },
            // Sal Rubro (tier 5): modelos das épicas cor de sal rosado
            { 84, "Arma_FendenteRubro" }, { 85, "Arma_CetroAuroraVelada" }, { 86, "Arma_ArcoSussurroBrasa" }, { 87, "Arma_LaminaAstralPartida" },
            { 88, "Arma_HasteJuramentoSolar" }, { 89, "Arma_SinoSilencioEterno" }, { 90, "Arma_NucleoBrasaViva" },
            // Pântano Lúgubre (tier 6): modelos das épicas cor de lodo esverdeado
            { 98, "Arma_FendenteRubro" }, { 99, "Arma_CetroAuroraVelada" }, { 105, "Arma_ArcoSussurroBrasa" }, { 106, "Arma_LaminaAstralPartida" },
            { 107, "Arma_HasteJuramentoSolar" }, { 108, "Arma_SinoSilencioEterno" }, { 109, "Arma_NucleoBrasaViva" },
            // Cidadela Partida (tier 7): modelos das épicas em brasa negra
            { 91, "Arma_FendenteRubro" }, { 92, "Arma_CetroAuroraVelada" }, { 93, "Arma_ArcoSussurroBrasa" }, { 94, "Arma_LaminaAstralPartida" },
            { 95, "Arma_HasteJuramentoSolar" }, { 96, "Arma_SinoSilencioEterno" }, { 97, "Arma_NucleoBrasaViva" },
            // escudos das faixas altas: modelos próprios (Art/scripts/kezor_escudos.py), sem tinta por cima
            { 122, "Escudo_PavesOssos" }, { 123, "Escudo_SalRubro" }, { 124, "Escudo_BaluarteRachado" }, { 125, "Escudo_PantanoLugubre" },
        };

        /// <summary>Montarias e mascotes (não são peças do corpo).</summary>
        internal static readonly Dictionary<int, string> ExtraModels = new Dictionary<int, string>
        {
            { 400, "Mounts/Montaria_LagartoBasalto" }, { 401, "Mounts/Montaria_LoboBrasas" },
            { 500, "Pets/Mascote_DiabreteCinza" }, { 501, "Pets/Mascote_LumeGuardiao" },
        };

        /// <summary>Altura do assento de cada montaria (topo da sela, em metros, medido no Blender).</summary>
        private static readonly Dictionary<int, float> SeatHeight = new Dictionary<int, float> { { 400, 0.78f }, { 401, 1.35f } };
        private const float HipHeight = 0.92f;

        /// <summary>Modelos (Resources/Models/...) que representam o item (armas, montarias, mascotes). Vazio se não houver modelo.</summary>
        public static List<string> ModelPathsFor(ItemDefinition d)
        {
            var list = new List<string>();
            if (WeaponModels.TryGetValue(d.Id, out var w))
            {
                list.Add("Equip/" + w);
                if (d.Kind == ItemKind.Gauntlet) list.Add("Equip/" + w + "_L");
            }
            else if (ExtraModels.TryGetValue(d.Id, out var x)) list.Add(x);
            return list;
        }

        /// <summary>Monta o herói: corpo base da classe, arma fixa da classe, montaria e mascote. Sem FBX, cai no modelo antigo ou no procedural.</summary>
        public static Rig Player(string name, CharacterClass cls, Appearance a)
        {
            int weaponId = ClassWeaponId(cls);
            var rig = ModelLibrary.Rig(BaseModel(cls), name);
            bool legacy = false;
            if (rig == null) { rig = ModelLibrary.Rig(Models.ClassModel(cls), name); legacy = true; } // modelo antigo já vem armado
            if (rig == null) return Models.Humanoid(name, Models.OutfitFor(cls, weaponId));

            if (!legacy && WeaponModels.TryGetValue(weaponId, out var wm))
            {
                var def = ItemDatabase.Get(weaponId);
                bool bow = def?.Kind == ItemKind.Bow;                              // arco fica na mão esquerda
                Attach(rig, "Equip/" + wm, bow ? rig.ArmL : rig.ArmR, out _);
                if (def?.Kind == ItemKind.Gauntlet) Attach(rig, "Equip/" + wm + "_L", rig.ArmL, out _);   // manoplas: o par nas duas mãos
            }

            var mount = a[EquipSlot.Mount];
            if (a.Mounted && mount.Def != null && ExtraModels.TryGetValue(mount.Id, out var mp)) AttachMount(rig, mp, SeatHeight.TryGetValue(mount.Id, out var seat) ? seat : 1f);

            var pet = a[EquipSlot.Pet];
            if (pet.Def != null && ExtraModels.TryGetValue(pet.Id, out var pp)) PetFollower.Spawn(rig, pp, pet.Def.Name);
            return rig;
        }

        // Tintas das armas do roteiro (antes de WeaponTints, que as usa): osso (Catacumbas), sal rosado (Dunas), lodo (Pântano Lúgubre),
        // brasa negra (Cidadela)
        private static readonly Color Bone = new Color(1.15f, 1.05f, 0.82f), Salt = new Color(1.3f, 0.86f, 0.8f), Mire = new Color(0.72f, 0.95f, 0.78f),
            BlackEmber = new Color(0.55f, 0.42f, 0.42f);
        /// <summary>Armas que reaproveitam um modelo com outra cor (Geada Rubra: vermelho com reflexo de gelo).</summary>
        internal static readonly Dictionary<int, Color> WeaponTints = new Dictionary<int, Color>
        {
            { 70, new Color(1.25f, 0.62f, 0.7f) }, { 71, new Color(1.25f, 0.62f, 0.7f) }, { 72, new Color(1.25f, 0.62f, 0.7f) }, { 73, new Color(1.25f, 0.62f, 0.7f) },
            { 74, new Color(1.25f, 0.62f, 0.7f) }, { 75, new Color(1.25f, 0.62f, 0.7f) }, { 76, new Color(1.25f, 0.62f, 0.7f) },
            { 77, Bone }, { 78, Bone }, { 79, Bone }, { 80, Bone }, { 81, Bone }, { 82, Bone }, { 83, Bone },
            { 84, Salt }, { 85, Salt }, { 86, Salt }, { 87, Salt }, { 88, Salt }, { 89, Salt }, { 90, Salt },
            { 98, Mire }, { 99, Mire }, { 105, Mire }, { 106, Mire }, { 107, Mire }, { 108, Mire }, { 109, Mire },
            { 91, BlackEmber }, { 92, BlackEmber }, { 93, BlackEmber }, { 94, BlackEmber }, { 95, BlackEmber }, { 96, BlackEmber }, { 97, BlackEmber },
        };

        /// <summary>
        /// Ícone do item (Kezor ▸ Gerar ícones): a tinta das armas que reaproveitam um modelo, para o ícone não ficar igual ao
        /// do modelo de onde saíram.
        /// </summary>
        public static void TintItemForIcon(GameObject root, ItemDefinition d)
        {
            if (WeaponTints.TryGetValue(d.Id, out var tint)) Tint(new List<Renderer>(root.GetComponentsInChildren<Renderer>()), tint);
        }

        private static void Tint(List<Renderer> rs, Color tint)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in rs)
            {
                r.GetPropertyBlock(mpb);
                mpb.SetColor(KezorLook.TintId, tint);
                r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>Pendura a malha "Piece" do modelo na parte (posição local zero = pivô da articulação).</summary>
        public static List<Renderer> Attach(Rig rig, string path, Transform? part, out Transform? piece)
        {
            piece = null;
            var list = new List<Renderer>();
            if (part == null) return list;
            var go = ModelLibrary.Instantiate(path, path, null);
            if (go == null) return list;
            piece = go.transform.Find("Piece");
            if (piece == null)
                foreach (var t in go.GetComponentsInChildren<Transform>(true))   // FBX com um vazio por cima ("__a5_root/Piece")
                    if (t.name == "Piece") { piece = t; break; }
            if (piece == null) { Debug.LogWarning($"[Kezor] '{path}' sem a malha 'Piece'"); Object.Destroy(go); return list; }
            piece.SetParent(part, false);
            piece.localPosition = Vector3.zero;
            piece.localRotation = Quaternion.identity;
            piece.localScale = Vector3.one;
            piece.name = path.Substring(path.LastIndexOf('/') + 1);
            Object.Destroy(go);
            foreach (var r in piece.GetComponentsInChildren<Renderer>()) { list.Add(r); rig.Renderers.Add(r); }
            return list;
        }

        private static void AttachMount(Rig rig, string path, float seat)
        {
            var m = ModelLibrary.Rig(path, "Montaria");
            if (m == null) return;
            m.Root.SetParent(rig.Root, false);
            m.Root.localPosition = Vector3.zero; m.Root.localRotation = Quaternion.identity;
            rig.ExtraLegs.AddRange(m.ExtraLegs);              // a montaria anda; o EntityView balança as pernas
            rig.Renderers.AddRange(m.Renderers);
            rig.Seated = true;
            rig.BodyBase = new Vector3(0, seat - HipHeight + 0.04f, 0);
            rig.Height += rig.BodyBase.y;
        }
    }

    /// <summary>Material e partículas compartilhados pelos efeitos (faíscas, brasas, magias).</summary>
    public sealed class GearFx : MonoBehaviour
    {
        private static Material? _fxMat;

        /// <summary>Material das partículas e rastros: o mesmo shader, com cor emissiva vinda do alfa 0 da cor do vértice.</summary>
        public static Material FxMaterial
        {
            get
            {
                if (_fxMat != null) return _fxMat;
                _fxMat = new Material(KezorLook.Material) { name = "KezorFx" };
                _fxMat.SetFloat(HdrId, 1.0f);                 // faíscas e rastros passam de 1 no HDR (o bloom pega)
                return _fxMat;
            }
        }
        public static readonly int HdrId = Shader.PropertyToID("_Hdr");

        private static Mesh? _diamond;
        /// <summary>Losango 3D (octaedro alongado, faces chapadas) das faíscas e brasas: lê melhor que o quadradinho.</summary>
        public static Mesh DiamondMesh
        {
            get
            {
                if (_diamond != null) return _diamond;
                const float h = 0.6f, w = 0.3f;
                var top = new Vector3(0, h, 0); var bot = new Vector3(0, -h, 0);
                var eq = new[] { new Vector3(w, 0, 0), new Vector3(0, 0, w), new Vector3(-w, 0, 0), new Vector3(0, 0, -w) };
                var verts = new List<Vector3>(); var tris = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    var a0 = eq[i]; var a1 = eq[(i + 1) % 4];
                    foreach (var tri in new[] { new[] { top, a1, a0 }, new[] { bot, a0, a1 } })
                        foreach (var v in tri) { tris.Add(verts.Count); verts.Add(v); }
                }
                var cols = new Color[verts.Count];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                _diamond = new Mesh { name = "Losango" };
                _diamond.SetVertices(verts);
                _diamond.SetTriangles(tris, 0);
                _diamond.colors = cols;
                _diamond.RecalculateNormals();
                _diamond.RecalculateBounds();
                return _diamond;
            }
        }

        /// <summary>Desenha as partículas como losangos que giram no ar (em vez de quadradinhos virados para a câmera).</summary>
        public static void UseDiamond(ParticleSystem ps, float spin = 4f)
        {
            var main = ps.main;
            main.startRotation3D = true;
            var full = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationX = full; main.startRotationY = full; main.startRotationZ = full;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-spin, spin);
            rot.y = new ParticleSystem.MinMaxCurve(-spin, spin);
            rot.z = new ParticleSystem.MinMaxCurve(-spin, spin);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = DiamondMesh;
            r.alignment = ParticleSystemRenderSpace.World;
        }

        private static Color Emissive(Color c) { c.a = 0f; return c; }

        /// <summary>Faíscas que sobem (gravidade negativa) numa caixa em volta do ponto local dado.</summary>
        public ParticleSystem Sparks(Transform parent, Vector3 localPos, Vector3 boxSize, Color color, float rate, float size, float gravity)
        {
            var go = new GameObject("Faiscas");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.startColor = Emissive(color);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            main.playOnAwake = true;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(0.05f, boxSize.x), Mathf.Max(0.05f, boxSize.y), Mathf.Max(0.05f, boxSize.z));
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = FxMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            UseDiamond(ps);
            ps.Play();
            return ps;
        }
    }

    /// <summary>Gira o objeto no eixo Y (anéis de aura).</summary>
    public sealed class Spin : MonoBehaviour
    {
        public float Speed = 30f;
        private void Update() => transform.Rotate(0, Speed * Time.deltaTime, 0, Space.Self);
    }

    /// <summary>Mascote: segue o herói por cima do ombro, flutuando; o diabrete bate as asas e o lume gira as orbes.</summary>
    public sealed class PetFollower : MonoBehaviour
    {
        private Transform _target = null!;
        private Rig _pet = null!;
        private Transform? _wingL, _wingR;
        private float _phase;

        public static void Spawn(Rig owner, string path, string name)
        {
            var pet = ModelLibrary.Rig(path, name);
            if (pet == null) return;
            var f = pet.Root.gameObject.AddComponent<PetFollower>();
            f._target = owner.Root;
            f._pet = pet;
            f._wingL = pet.Body.Find("WingL"); f._wingR = pet.Body.Find("WingR");
            f._phase = Random.value * 6f;
            pet.Root.position = owner.Root.position + Vector3.up * 1.6f;
        }

        private void LateUpdate()
        {
            if (_target == null) { Destroy(gameObject); return; }
            float t = Time.time + _phase;
            var want = _target.position + _target.right * 0.85f - _target.forward * 0.45f + Vector3.up * (1.55f + Mathf.Sin(t * 2.2f) * 0.12f);
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-5f * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, _target.rotation, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (_wingL != null && _wingR != null)
            {
                float f = Mathf.Sin(t * 16f) * 35f;
                _wingL.localRotation = Quaternion.Euler(0, 0, f);
                _wingR.localRotation = Quaternion.Euler(0, 0, -f);
            }
            for (int i = 0; i < _pet.ExtraLegs.Count; i++)
            {   // orbes do lume em volta do núcleo (pivô da orbe está a 0,3 m do centro)
                float a = t * 2f + i * 2.094f;
                _pet.ExtraLegs[i].localPosition = new Vector3(Mathf.Cos(a) * 0.3f, 0.45f + Mathf.Sin(t * 3f + i) * 0.06f, Mathf.Sin(a) * 0.3f);
            }
        }
    }
}
