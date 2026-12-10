using Kezor.Core.Visual;
using UnityEngine;

namespace Kezor.Client
{
    /// <summary>
    /// Kit gótico do cenário (mesma língua visual do HUD: ferro enegrecido, bronze velho, pedra fria, brasa #ff6a1a e
    /// rubi): peças mid poly montadas com o <see cref="MeshBuilder"/>, cada bloco de cantaria com uma variação de tom para
    /// não parecer plástico. As peças só desenham; quem decide onde ficam é <c>WorldBuilder.Gothic.cs</c>.
    /// Toda cor vem da <see cref="KezorPalette"/> (nada de cor de runa no cenário, guia de arte, Princípio 2).
    /// </summary>
    public static partial class WorldBuilder
    {
        /// <summary>Paleta de um mapa para o kit gótico (pedra, ferro, bronze, pano, osso, brasa).</summary>
        private sealed class GothicTheme
        {
            public Color StoneDark, Stone, StoneLight, Moss, Iron, IronLight, Bronze, Wood, Cloth, Bone, Wax, Dirt;
            public Color Ember, Flame, FlameCore, Ruby, Lamp;
            /// <summary>Gelo/sal assentado por cima da pedra (Escarpa, Pico, Dunas); alfa 0 = nada.</summary>
            public Color Frost;

            /// <summary>
            /// Multiplicador de cor para as peças do Blender: a pedra do mapa sobre a pedra fria em que elas foram feitas
            /// (limitado para não estourar), puxado para o branco-azulado da geada ou do sal onde há <see cref="Frost"/>.
            /// </summary>
            public Color ModelTint()
            {
                var baseStone = KezorLook.Hex(KezorPalette.Mundo.PedraFria[1]);
                var t = new Color(Mathf.Clamp(Stone.r / baseStone.r, 0.6f, 1.45f), Mathf.Clamp(Stone.g / baseStone.g, 0.6f, 1.45f),
                                  Mathf.Clamp(Stone.b / baseStone.b, 0.6f, 1.45f), 1f);
                if (Frost.a > 0f)
                    t = Color.Lerp(t, new Color(Mathf.Clamp(Frost.r / baseStone.r * 0.45f, 0.8f, 1.4f), Mathf.Clamp(Frost.g / baseStone.g * 0.45f, 0.8f, 1.4f),
                                                Mathf.Clamp(Frost.b / baseStone.b * 0.45f, 0.8f, 1.4f), 1f), 0.5f);
                return new Color(Mathf.Round(t.r * 100f) / 100f, Mathf.Round(t.g * 100f) / 100f, Mathf.Round(t.b * 100f) / 100f, 1f);
            }

            public static GothicTheme For(int artId)
            {
                var P = KezorPalette.Mundo.Pedra; var F = KezorPalette.Mundo.PedraFria;
                var t = new GothicTheme
                {
                    StoneDark = KezorLook.Hex(F[0]), Stone = KezorLook.Hex(F[1]), StoneLight = KezorLook.Hex(F[2]),
                    Moss = KezorLook.Hex(KezorPalette.Mundo.Vegetacao[1]),
                    Iron = KezorLook.Hex(KezorPalette.Interface.Ferro[0]), IronLight = KezorLook.Hex(KezorPalette.Interface.Ferro[1]),
                    Bronze = KezorLook.Hex(KezorPalette.Interface.Bronze[1]),
                    Wood = KezorLook.Hex(KezorPalette.Mundo.Madeira[0]),
                    Cloth = KezorLook.Hex(KezorPalette.Interface.Vida[0]) * 0.55f,
                    Bone = KezorLook.Hex(KezorPalette.Mundo.Osso[1]), Wax = KezorLook.Hex(KezorPalette.Mundo.Osso[2]),
                    Dirt = KezorLook.Hex(KezorPalette.Mundo.Terra[0]),
                    Ember = KezorLook.Hex(KezorPalette.LuzEFogo.Brasa), Flame = KezorLook.Hex(KezorPalette.LuzEFogo.Chama[2]),
                    FlameCore = KezorLook.Hex(KezorPalette.LuzEFogo.Chama[3]), Ruby = KezorLook.Hex(KezorPalette.Interface.Vida[0]),
                    Lamp = KezorLook.Hex(KezorPalette.LuzEFogo.Janela), Frost = Color.clear,
                };
                t.Cloth.a = 1f;
                switch (artId)
                {
                    case Kezor.Core.World.MapDefinition.CatacombsId:
                    case Kezor.Core.World.MapDefinition.VigilId:
                    case Kezor.Core.World.MapDefinition.ArenaId:
                    case Kezor.Core.World.MapDefinition.FortressId:
                    case Kezor.Core.World.MapDefinition.BrokenCitadelId:
                        t.StoneDark = KezorLook.Hex(P[0]); t.Stone = KezorLook.Hex(P[1]); t.StoneLight = KezorLook.Hex(P[2]);
                        break;
                    case Kezor.Core.World.MapDefinition.SaltDunesId:
                        t.StoneDark = KezorLook.Hex(P[1]); t.Stone = KezorLook.Hex(P[2]); t.StoneLight = KezorLook.Hex(P[3]);
                        t.Frost = KezorLook.Hex(KezorPalette.DunasSalRubro.Areia[1]);
                        break;
                    case Kezor.Core.World.MapDefinition.EscarpId:
                    case Kezor.Core.World.MapDefinition.FrostPeakId:
                        t.Frost = KezorLook.Hex(KezorPalette.PicoGeadaEterna.Gelo);
                        break;
                    case Kezor.Core.World.MapDefinition.SwampId:
                    case Kezor.Core.World.MapDefinition.GloomMarshId:
                        t.Moss = KezorLook.Hex(KezorPalette.Mundo.Vegetacao[2]);
                        break;
                }
                return t;
            }
        }

        /// <summary>
        /// Pincel do kit: uma base (posição, giro e escala da peça no mundo) e partes relativas a ela. Também guarda o
        /// sorteio determinístico, para todos os clientes verem a mesma ruína.
        /// </summary>
        private sealed class Kit
        {
            public MeshBuilder B = null!;
            public GothicTheme T = null!;
            public System.Random R = null!;
            private Matrix4x4 _base = Matrix4x4.identity;

            public Kit At(MeshBuilder b, Vector3 pos, float yaw, float scale = 1f)
            {
                B = b; _base = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale); B.M = _base; return this;
            }
            /// <summary>Parte com transformação própria (relativa à base).</summary>
            public MeshBuilder Part(Vector3 p, Vector3 euler) { B.M = _base * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one); return B; }
            public MeshBuilder Base() { B.M = _base; return B; }
            /// <summary>Matriz da base (posição, giro e escala da peça no mundo).</summary>
            public Matrix4x4 BaseMatrix => _base;
            /// <summary>Quadro local (para inclinar um grupo de partes junto).</summary>
            public Matrix4x4 Frame(Vector3 p, Vector3 euler) => _base * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one);
            public MeshBuilder In(Matrix4x4 frame, Vector3 p, Vector3 euler) { B.M = frame * Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one); return B; }
            public Vector3 World(Vector3 local) => _base.MultiplyPoint3x4(local);
            public float F(float a, float b) => a + (float)R.NextDouble() * (b - a);
            public bool Chance(double p) => R.NextDouble() < p;
            /// <summary>Tom variado de um bloco de pedra (±amp no brilho, um pouco de musgo de vez em quando).</summary>
            public Color Jit(Color c, float amp = 0.1f)
            {
                float k = 1f + F(-amp, amp);
                var o = new Color(c.r * k, c.g * k, c.b * k, 1f);
                return o;
            }
            public Color StoneJit() => Chance(0.12) ? Color.Lerp(Jit(T.Stone), T.Moss, 0.35f) : Jit(Chance(0.3) ? T.StoneDark : T.Stone, 0.12f);
        }

        private static Color Glow(Color c, float amount = 1f) => KezorLook.Glow(c, amount);

        /// <summary>
        /// Troca a peça procedural pelo modelo do Blender (Resources/Models/Environment, kezor_gotico.py), na mesma base e com as
        /// mesmas medidas: as luzes continuam nos mesmos pontos. Devolve false se o FBX faltar ou não for legível (desenha o kit).
        /// </summary>
        private static bool KitModel(Kit k, string path) => KitModel(k, path, Matrix4x4.identity);

        /// <summary>Como <see cref="KitModel(Kit, string)"/>, com uma transformação a mais relativa à base (inclinar, encurtar).</summary>
        private static bool KitModel(Kit k, string path, Matrix4x4 local)
        {
            var pf = ModelLibrary.Prefab("Environment/" + path);
            if (pf == null || !ModelLibrary.IsReadable(pf)) return false;
            _gc.AddModel(pf, k.BaseMatrix * local);
            return true;
        }

        // ================================================================ peças pequenas
        /// <summary>Lápide (5 formas: arredondada, ogival, cruz celta, quebrada, obelisco), torta e afundada, com o monte de terra.</summary>
        private static void Tombstone(Kit k)
        {
            // modelo do Blender: uma das cinco lápides (kezor_gotico2.py), um pouco torta e afundada como a procedural
            if (KitModel(k, "Lapide" + (1 + k.R.Next(5)), Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(k.F(-6f, 6f), k.F(-12f, 12f), k.F(-5f, 5f)), Vector3.one * k.F(0.9f, 1.1f))))
                return;
            var t = k.T; var b = k.Base();
            var c = k.Jit(k.Chance(0.4) ? t.StoneLight : t.Stone, 0.12f);
            var dark = k.Jit(t.StoneDark);
            int kind = k.R.Next(5);
            var tilt = new Vector3(k.F(-9f, 9f), 0, k.F(-7f, 7f));
            b.Box(new Vector3(0, 0.07f, 0), new Vector3(0.95f, 0.18f, 0.42f), dark);
            var tf = k.Frame(Vector3.zero, tilt);
            b = k.In(tf, Vector3.zero, Vector3.zero);
            switch (kind)
            {
                case 0:
                    b.Box(new Vector3(0, 0.6f, 0), new Vector3(0.7f, 0.9f, 0.16f), c);
                    b.Box(new Vector3(0, 0.95f, 0.085f), new Vector3(0.06f, 0.32f, 0.02f), dark);
                    b.Box(new Vector3(0, 0.98f, 0.085f), new Vector3(0.22f, 0.06f, 0.02f), dark);
                    k.In(tf, new Vector3(0, 1.05f, -0.08f), new Vector3(90, 0, 0)).Cylinder(Vector3.zero, 0.35f, 0.35f, 0.16f, 10, c);
                    break;
                case 1:
                    b.Box(new Vector3(0, 0.55f, 0), new Vector3(0.66f, 0.8f, 0.15f), c);
                    b.Box(new Vector3(0, 0.7f, 0.08f), new Vector3(0.4f, 0.04f, 0.02f), dark);
                    b.Box(new Vector3(0, 0.6f, 0.08f), new Vector3(0.3f, 0.04f, 0.02f), dark);
                    k.In(tf, new Vector3(0, 0.95f, 0), new Vector3(0, 90, 0)).Roof(Vector3.zero, new Vector3(0.15f, 0.42f, 0.66f), c, c);
                    break;
                case 2:
                    b.Box(new Vector3(0, 0.8f, 0), new Vector3(0.17f, 1.45f, 0.15f), c);
                    b.Box(new Vector3(0, 1.12f, 0), new Vector3(0.72f, 0.16f, 0.15f), c);
                    k.In(tf, new Vector3(0, 1.12f, 0), new Vector3(90, 0, 0)).Ring(Vector3.zero, 0.2f, 0.28f, 10, c);
                    break;
                case 3:
                    b.Box(new Vector3(0, 0.38f, 0), new Vector3(0.72f, 0.6f, 0.17f), c);
                    b.Ico(new Vector3(0.18f, 0.72f, 0), new Vector3(0.22f, 0.1f, 0.1f), c, 0.3f, k.R.Next());
                    k.Base().Box(new Vector3(k.F(-0.9f, 0.9f), 0.06f, k.F(0.6f, 0.9f)), new Vector3(0.45f, 0.12f, 0.3f), c);   // pedaço caído
                    break;
                default:
                    b.Cylinder(new Vector3(0, 0.15f, 0), 0.2f, 0.12f, 1.3f, 4, c, null, Mathf.PI / 4f);
                    b.Cylinder(new Vector3(0, 1.45f, 0), 0.13f, 0f, 0.3f, 4, c, null, Mathf.PI / 4f);
                    break;
            }
            k.Base().Ico(new Vector3(0, 0.02f, 0.85f), new Vector3(0.42f, 0.13f, 0.78f), k.Jit(t.Dirt), 0.25f, k.R.Next(), k.Chance(0.5) ? t.Moss : (Color?)null);
        }

        /// <summary>Grade de ferro com lanças de `a` até `bb` (mundo), mureta de pedra e pilares com remate de bronze.</summary>
        private static void IronFence(Kit k, MeshBuilder mb, Vector3 a, Vector3 bb, float h = 1.5f)
        {
            var d = bb - a; d.y = 0;
            float len = d.magnitude;
            if (len < 0.3f) return;
            k.At(mb, a, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            // modelos do Blender (kezor_grade.py): lances de 2 m esticados até a ponta e um pilar em cada extremo
            var lance = ModelLibrary.Prefab("Environment/GradeFerro"); var post = ModelLibrary.Prefab("Environment/PilarGrade");
            if (lance != null && post != null && ModelLibrary.IsReadable(lance) && ModelLibrary.IsReadable(post))
            {
                int segs = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                float segLen = len / segs, hk = h / 1.5f;
                for (int i = 0; i < segs; i++)
                    KitModel(k, "GradeFerro", Matrix4x4.TRS(new Vector3(0, 0, segLen * (i + 0.5f)), Quaternion.identity, new Vector3(1f, hk, segLen / 2f)));
                foreach (var z in new[] { 0f, len })
                    KitModel(k, "PilarGrade", Matrix4x4.TRS(new Vector3(0, 0, z), Quaternion.identity, new Vector3(1f, hk, 1f)));
                return;
            }
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.12f, len / 2f), new Vector3(0.32f, 0.3f, len + 0.2f), k.Jit(t.StoneDark));
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.32f));
            for (int i = 0; i <= n; i++)
            {
                float z = len * i / n;
                float hh = h + ((i & 1) == 0 ? 0.12f : 0f);
                b.Box(new Vector3(0, 0.25f + hh / 2f, z), new Vector3(0.045f, hh, 0.045f), t.Iron);
                b.Cylinder(new Vector3(0, 0.25f + hh, z), 0.06f, 0f, 0.2f, 4, t.IronLight);
            }
            b.Box(new Vector3(0, 0.45f, len / 2f), new Vector3(0.05f, 0.05f, len), t.Iron);
            b.Box(new Vector3(0, 0.25f + h - 0.22f, len / 2f), new Vector3(0.05f, 0.05f, len), t.Iron);
            foreach (var z in new[] { 0f, len })
            {
                b.Box(new Vector3(0, 0.25f + (h + 0.3f) / 2f, z), new Vector3(0.22f, h + 0.3f, 0.22f), k.Jit(t.Stone));
                b.Gem(new Vector3(0, 0.25f + h + 0.45f, z), 0.1f, 0.16f, t.Bronze);
            }
        }

        /// <summary>Velas no chão sobre uma laje: 5 a 9 velas de alturas diferentes, com chama acesa e uma luz quente fraca.</summary>
        private static void CandleCluster(Kit k, Transform parent, bool light = true)
        {
            if (KitModel(k, "VelasChao")) { if (light) AddLight(k.World(new Vector3(0, 0.9f, 0)), k.T.Flame, 4.5f); return; }
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.08f, 0), new Vector3(1.0f, 0.16f, 0.7f), k.Jit(t.StoneDark));
            int n = 5 + k.R.Next(5);
            for (int i = 0; i < n; i++)
            {
                float x = k.F(-0.4f, 0.4f), z = k.F(-0.27f, 0.27f), h = k.F(0.12f, 0.55f), r = k.F(0.035f, 0.055f);
                b.Cylinder(new Vector3(x, 0.16f, z), r * 1.6f, r * 1.2f, 0.04f, 6, t.Wax);
                b.Cylinder(new Vector3(x, 0.16f, z), r, r * 0.92f, h, 6, k.Jit(t.Wax, 0.06f));
                b.Box(new Vector3(x, 0.16f + h + 0.015f, z), new Vector3(0.008f, 0.03f, 0.008f), t.Iron);
                b.Gem(new Vector3(x, 0.16f + h + 0.08f, z), r * 0.6f, 0.06f, Glow(t.FlameCore));
            }
            if (light) AddLight(k.World(new Vector3(0, 0.9f, 0)), t.Flame, 4.5f);
        }

        /// <summary>Candelabro alto de ferro com três braços (masmorras e frente de mausoléu).</summary>
        private static void Candelabra(Kit k)
        {
            if (KitModel(k, "Candelabro")) { AddLight(k.World(new Vector3(0, 2.0f, 0)), k.T.Flame, 6f); return; }
            var t = k.T; var b = k.Base();
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                k.Part(Vector3.zero, new Vector3(0, a, 0)).Box(new Vector3(0, 0.1f, 0.22f), new Vector3(0.05f, 0.05f, 0.45f), t.Iron);
                k.B.Cylinder(new Vector3(0, 0, 0.44f), 0.05f, 0.02f, 0.12f, 4, t.Iron);
            }
            b = k.Base();
            b.Cylinder(new Vector3(0, 0.05f, 0), 0.06f, 0.04f, 1.7f, 6, t.Iron);
            b.Cylinder(new Vector3(0, 0.8f, 0), 0.09f, 0.09f, 0.08f, 6, t.Bronze);
            b.Box(new Vector3(0, 1.62f, 0), new Vector3(0.9f, 0.05f, 0.05f), t.Iron);
            foreach (var (x, y) in new[] { (-0.42f, 1.62f), (0f, 1.75f), (0.42f, 1.62f) })
            {
                b.Cylinder(new Vector3(x, y, 0), 0.07f, 0.1f, 0.06f, 6, t.Bronze);
                float h = k.F(0.18f, 0.32f);
                b.Cylinder(new Vector3(x, y + 0.06f, 0), 0.04f, 0.037f, h, 6, t.Wax);
                b.Gem(new Vector3(x, y + 0.06f + h + 0.07f, 0), 0.025f, 0.06f, Glow(t.FlameCore));
            }
            AddLight(k.World(new Vector3(0, 2.0f, 0)), t.Flame, 6f);
        }

        /// <summary>Braseiro gótico: tripé de ferro, bacia com espinhos na borda e carvão em brasa (luz e fagulhas).</summary>
        private static void GothicBrazier(Kit k, Transform parent)
        {
            var t = k.T;
            if (KitModel(k, "BraseiroGotico"))
            {
                var mtop = k.World(new Vector3(0, 1.4f, 0));
                AddLight(mtop + Vector3.up * 0.6f, t.Ember, 8.5f);
                AmbientFx.Embers(parent, mtop, 0.3f, 6f);
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                k.Part(Vector3.zero, new Vector3(0, a, 0)).Box(new Vector3(0, 0.03f, 0.42f), new Vector3(0.1f, 0.06f, 0.22f), t.Iron);   // pé
                k.Part(Quaternion.Euler(0, a, 0) * new Vector3(0, 0.55f, 0.27f), new Vector3(-14f, a, 0)).Box(Vector3.zero, new Vector3(0.07f, 1.15f, 0.07f), t.Iron);
            }
            var b = k.Base();
            b.Cylinder(new Vector3(0, 0.98f, 0), 0.22f, 0.6f, 0.36f, 8, t.Iron, t.Iron);
            b.Cylinder(new Vector3(0, 1.3f, 0), 0.62f, 0.62f, 0.06f, 8, t.IronLight);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) / 8f * Mathf.PI * 2f;
                b.Cylinder(new Vector3(Mathf.Cos(a) * 0.6f, 1.34f, Mathf.Sin(a) * 0.6f), 0.045f, 0f, 0.3f, 4, t.Iron);
            }
            b.Ico(new Vector3(0, 1.32f, 0), new Vector3(0.46f, 0.14f, 0.46f), Glow(t.Ember, 0.85f), 0.3f, k.R.Next(), Glow(t.Flame, 0.95f));
            b.Gem(new Vector3(0, 1.5f, 0), 0.18f, 0.28f, Glow(t.FlameCore));
            var top = k.World(new Vector3(0, 1.4f, 0));
            AddLight(top + Vector3.up * 0.6f, t.Ember, 8.5f);
            AmbientFx.Embers(parent, top, 0.3f, 6f);
        }

        /// <summary>Monte de crânios e ossos.</summary>
        private static void SkullPile(Kit k)
        {
            if (KitModel(k, "PilhaCranios")) return;
            var t = k.T; var b = k.Base();
            int n = 4 + k.R.Next(6);
            for (int i = 0; i < n; i++)
            {
                float x = k.F(-0.45f, 0.45f), z = k.F(-0.35f, 0.35f), y = 0.11f + (i > 3 ? 0.18f : 0f);
                var c = k.Jit(t.Bone, 0.15f);
                k.Part(new Vector3(x, y, z), new Vector3(k.F(-20, 20), k.F(0, 360), k.F(-15, 15)));
                k.B.Ico(Vector3.zero, new Vector3(0.14f, 0.13f, 0.16f), c, 0.08f, i);
                k.B.Box(new Vector3(0, -0.07f, 0.08f), new Vector3(0.12f, 0.07f, 0.1f), c);
                k.B.Box(new Vector3(-0.05f, 0.01f, 0.14f), new Vector3(0.05f, 0.05f, 0.03f), t.Iron);
                k.B.Box(new Vector3(0.05f, 0.01f, 0.14f), new Vector3(0.05f, 0.05f, 0.03f), t.Iron);
            }
            for (int i = 0; i < 3; i++)
                k.Part(new Vector3(k.F(-0.5f, 0.5f), 0.04f, k.F(-0.4f, 0.4f)), new Vector3(0, k.F(0, 180), 90)).Cylinder(new Vector3(0, -0.3f, 0), 0.03f, 0.03f, 0.6f, 5, t.Bone);
        }

        /// <summary>Caixão de seis lados deitado, de madeira escura com cruz de bronze (fechado ou com a tampa de lado).</summary>
        private static void Coffin(Kit k)
        {
            if (KitModel(k, "Caixao")) return;
            var t = k.T;
            var poly = new[] { new Vector2(-0.24f, -0.95f), new Vector2(0.24f, -0.95f), new Vector2(0.36f, 0.42f), new Vector2(0.22f, 0.95f), new Vector2(-0.22f, 0.95f), new Vector2(-0.36f, 0.42f) };
            var wood = k.Jit(t.Wood, 0.15f);
            Prism(k.Base(), poly, 0f, 0.34f, wood, wood * 1.2f);
            bool open = k.Chance(0.35);
            var lid = k.Part(open ? new Vector3(0.55f, 0.04f, 0.1f) : new Vector3(0, 0.34f, 0), new Vector3(0, open ? 18f : 0f, open ? -8f : 0f));
            Prism(lid, poly, 0f, 0.07f, wood * 1.1f, wood * 1.25f);
            lid.Box(new Vector3(0, 0.08f, 0.2f), new Vector3(0.06f, 0.02f, 0.9f), t.Bronze);
            lid.Box(new Vector3(0, 0.08f, 0.38f), new Vector3(0.36f, 0.02f, 0.06f), t.Bronze);
            if (open) k.Base().Box(new Vector3(0, 0.3f, 0), new Vector3(0.42f, 0.02f, 1.6f), t.Iron);
        }

        /// <summary>Prisma de base poligonal (sentido anti-horário visto de cima) de y0 a y1.</summary>
        private static void Prism(MeshBuilder b, Vector2[] poly, float y0, float y1, Color side, Color top)
        {
            int n = poly.Length;
            var c0 = Vector3.zero; foreach (var p in poly) c0 += new Vector3(p.x, 0, p.y); c0 /= n;
            for (int i = 0; i < n; i++)
            {
                var p0 = poly[i]; var p1 = poly[(i + 1) % n];
                var a0 = new Vector3(p0.x, y0, p0.y); var a1 = new Vector3(p1.x, y0, p1.y);
                var t0 = new Vector3(p0.x, y1, p0.y); var t1 = new Vector3(p1.x, y1, p1.y);
                b.Quad(a0, t0, t1, a1, side);
                b.Tri(c0 + Vector3.up * y1, t1, t0, top);
                b.Tri(c0 + Vector3.up * y0, a0, a1, side);
            }
        }

        // ================================================================ peças médias
        /// <summary>Lampião gótico: base de pedra, poste de ferro com ponta de lança, braço e lanterna engaiolada acesa.</summary>
        private static void LanternPost(Kit k)
        {
            if (KitModel(k, "LampiaoFerro")) { AddLight(k.World(new Vector3(0, 2.58f, 0.88f)), k.T.Flame, 7.5f); return; }
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.15f, 0), new Vector3(0.62f, 0.3f, 0.62f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.38f, 0), new Vector3(0.44f, 0.18f, 0.44f), k.Jit(t.Stone));
            b.Cylinder(new Vector3(0, 0.46f, 0), 0.08f, 0.05f, 3.25f, 6, t.Iron);
            b.Cylinder(new Vector3(0, 1.1f, 0), 0.12f, 0.12f, 0.12f, 6, t.Bronze);
            b.Cylinder(new Vector3(0, 3.7f, 0), 0.07f, 0f, 0.45f, 4, t.Iron);
            b.Box(new Vector3(0, 3.45f, 0.45f), new Vector3(0.05f, 0.05f, 0.95f), t.Iron);
            k.Part(new Vector3(0, 3.2f, 0.2f), new Vector3(-45f, 0, 0)).Box(Vector3.zero, new Vector3(0.04f, 0.45f, 0.04f), t.Iron);   // mão-francesa
            b = k.Base();
            b.Box(new Vector3(0, 3.27f, 0.88f), new Vector3(0.025f, 0.34f, 0.025f), t.Iron);
            float lz = 0.88f, ly = 2.78f;
            b.Cylinder(new Vector3(0, ly + 0.25f, lz), 0.24f, 0.02f, 0.24f, 4, t.Iron, null, Mathf.PI / 4f);
            b.Box(new Vector3(0, ly - 0.26f, lz), new Vector3(0.3f, 0.05f, 0.3f), t.Iron);
            foreach (var (x, z) in new[] { (-0.14f, -0.14f), (0.14f, -0.14f), (0.14f, 0.14f), (-0.14f, 0.14f) })
                b.Box(new Vector3(x, ly, lz + z), new Vector3(0.03f, 0.5f, 0.03f), t.Iron);
            b.Box(new Vector3(0, ly, lz), new Vector3(0.2f, 0.36f, 0.2f), Glow(t.Lamp, 0.75f));
            b.Gem(new Vector3(0, ly - 0.02f, lz), 0.06f, 0.11f, Glow(t.FlameCore));
            AddLight(k.World(new Vector3(0, ly - 0.2f, lz)), t.Flame, 7.5f);
        }

        /// <summary>Obelisco rúnico: três troncos de pedra afinando, runas de brasa nas quatro faces e um rubi.</summary>
        private static void RuneObelisk(Kit k, float scale = 1f)
        {
            if (KitModel(k, "ObeliscoRunico")) { AddLight(k.World(new Vector3(0, 2.0f, 0)), k.T.Ember, 6.5f * scale); return; }
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.15f, 0), new Vector3(2.1f, 0.3f, 2.1f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.4f, 0), new Vector3(1.55f, 0.22f, 1.55f), k.Jit(t.Stone));
            float q = Mathf.PI / 4f;
            b.Cylinder(new Vector3(0, 0.5f, 0), 0.62f, 0.55f, 1.45f, 4, k.Jit(t.Stone), null, q);
            b.Box(new Vector3(0, 2.0f, 0), new Vector3(0.9f, 0.12f, 0.9f), k.Jit(t.StoneDark));
            b.Cylinder(new Vector3(0, 2.06f, 0), 0.52f, 0.4f, 1.6f, 4, k.Jit(t.Stone), null, q);
            b.Cylinder(new Vector3(0, 3.66f, 0), 0.4f, 0.28f, 0.95f, 4, k.Jit(t.StoneLight), null, q);
            b.Cylinder(new Vector3(0, 4.61f, 0), 0.28f, 0f, 0.6f, 4, k.Jit(t.StoneLight), null, q);
            var ember = Glow(t.Ember, 0.9f);
            for (int f = 0; f < 4; f++)
            {
                var face = k.Part(Vector3.zero, new Vector3(0, f * 90f, 0));
                for (int g = 0; g < 4; g++)
                {
                    float y = 0.85f + g * 0.75f, r = y < 2f ? 0.58f : y < 3.6f ? 0.47f - (y - 2f) * 0.07f : 0.34f;
                    float d = r * 0.707f + 0.012f;
                    face.Box(new Vector3(0, y, d), new Vector3(0.045f, 0.34f, 0.02f), ember);
                    face.Box(new Vector3(k.F(-0.08f, 0.08f), y + k.F(-0.1f, 0.1f), d), new Vector3(0.16f, 0.04f, 0.02f), ember);
                    if (k.Chance(0.6)) face.Box(new Vector3(0.07f, y + 0.12f, d), new Vector3(0.04f, 0.14f, 0.02f), ember);
                }
            }
            k.Base().Gem(new Vector3(0, 2.9f, 0.37f), 0.09f, 0.14f, Glow(t.Ruby, 0.55f));
            AddLight(k.World(new Vector3(0, 2.0f, 0)), t.Ember, 6.5f * scale);
        }

        /// <summary>Forca com gaiola pendurada e ossada dentro.</summary>
        private static void Gibbet(Kit k)
        {
            if (KitModel(k, "Forca")) return;
            var t = k.T; var b = k.Base();
            var wood = k.Jit(t.Wood, 0.12f);
            b.Ico(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.2f, 0.6f), k.Jit(t.StoneDark), 0.3f, k.R.Next());
            b.Box(new Vector3(0, 2.0f, 0), new Vector3(0.24f, 4.0f, 0.24f), wood);
            b.Box(new Vector3(0, 3.8f, 0.75f), new Vector3(0.2f, 0.2f, 1.75f), wood);
            k.Part(new Vector3(0, 3.35f, 0.38f), new Vector3(45f, 0, 0)).Box(Vector3.zero, new Vector3(0.14f, 0.95f, 0.14f), wood);
            b = k.Base();
            b.Box(new Vector3(0, 3.42f, 1.45f), new Vector3(0.03f, 0.7f, 0.03f), t.Iron);
            float cy = 2.4f, cz = 1.45f;
            b.Cylinder(new Vector3(0, cy + 0.6f, cz), 0.4f, 0.06f, 0.3f, 8, t.Iron);
            b.Cylinder(new Vector3(0, cy - 0.66f, cz), 0.38f, 0.38f, 0.06f, 8, t.Iron);
            b.Cylinder(new Vector3(0, cy, cz), 0.4f, 0.4f, 0.05f, 8, t.Iron);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                b.Box(new Vector3(Mathf.Cos(a) * 0.37f, cy, cz + Mathf.Sin(a) * 0.37f), new Vector3(0.035f, 1.28f, 0.035f), t.Iron);
            }
            b.Ico(new Vector3(0.05f, cy + 0.25f, cz), new Vector3(0.12f, 0.14f, 0.13f), t.Bone, 0.1f, 3);
            for (int i = 0; i < 4; i++) b.Box(new Vector3(0.05f, cy - 0.05f - i * 0.12f, cz), new Vector3(0.28f - i * 0.03f, 0.03f, 0.18f), t.Bone);
            b.Box(new Vector3(0.05f, cy - 0.45f, cz + 0.1f), new Vector3(0.04f, 0.4f, 0.04f), t.Bone);
        }

        /// <summary>Estandarte rasgado: poste de ferro, travessa e pano carmim com franja desfiada e o emblema da brasa.</summary>
        private static void TatteredBanner(Kit k, float height = 4.2f)
        {
            // modelo do Blender feito com 4,2 m: os mais baixos encolhem só na altura
            if (KitModel(k, "EstandarteRasgado", Matrix4x4.Scale(new Vector3(1f, height / 4.2f, 1f)))) return;
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.24f, 0.5f), k.Jit(t.StoneDark));
            b.Cylinder(new Vector3(0, 0.2f, 0), 0.06f, 0.05f, height, 6, t.Iron);
            b.Gem(new Vector3(0, height + 0.38f, 0), 0.09f, 0.22f, t.Bronze);
            float top = height - 0.25f;
            b.Box(new Vector3(0, top, 0.08f), new Vector3(1.45f, 0.07f, 0.07f), t.Iron);
            foreach (var x in new[] { -0.72f, 0.72f }) b.Gem(new Vector3(x, top, 0.08f), 0.05f, 0.09f, t.Bronze);
            float w = 1.25f; int cols = 6;
            var cloth = k.Jit(t.Cloth, 0.1f); var clothBack = cloth * 0.7f; clothBack.a = 1f;
            float prevBottom = top - k.F(1.9f, 2.4f);
            for (int i = 0; i < cols; i++)
            {
                float x0 = -w / 2f + w * i / cols, x1 = -w / 2f + w * (i + 1) / cols;
                float bottom = top - k.F(1.6f, 2.5f) + (i == 2 || i == 3 ? -0.35f : 0f);
                float z0 = 0.13f + Mathf.Sin(i * 1.3f) * 0.04f, z1 = 0.13f + Mathf.Sin((i + 1) * 1.3f) * 0.04f;
                var a = new Vector3(x0, top, z0); var bb = new Vector3(x1, top, z1);
                var c = new Vector3(x1, bottom, z1 + 0.05f); var d = new Vector3(x0, prevBottom, z0 + 0.05f);
                b.Quad(a, bb, c, d, cloth);
                b.Quad(d, c, bb, a, clothBack);
                prevBottom = bottom;
            }
            b.Box(new Vector3(0, top - 0.09f, 0.14f), new Vector3(w, 0.07f, 0.02f), t.Bronze);
            k.Part(new Vector3(0, top - 0.75f, 0.17f), new Vector3(90, 0, 0)).Ring(Vector3.zero, 0.2f, 0.27f, 12, Glow(t.Ember, 0.6f));
            k.Base().Gem(new Vector3(0, top - 0.75f, 0.18f), 0.08f, 0.13f, Glow(t.Ruby, 0.6f));
        }

        /// <summary>Estátua de pedra encapuzada segurando a espada de ponta para baixo; com asas, vira o anjo do cemitério.</summary>
        private static void MournerStatue(Kit k, bool wings)
        {
            if (KitModel(k, wings ? "AnjoCemiterio" : "EstatuaCarpideira")) return;
            var t = k.T; var b = k.Base();
            var c = k.Jit(t.StoneLight, 0.08f); var cd = k.Jit(t.Stone, 0.08f);
            b.Box(new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.6f, 1.4f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.72f, 0), new Vector3(1.1f, 0.26f, 1.1f), cd);
            b.Box(new Vector3(0, 0.36f, 0.71f), new Vector3(0.7f, 0.12f, 0.02f), t.Bronze);   // placa
            b.Cylinder(new Vector3(0, 0.85f, 0), 0.52f, 0.25f, 1.75f, 8, c, cd);
            b.Cylinder(new Vector3(0, 0.85f, 0.08f), 0.56f, 0.5f, 0.25f, 8, cd);
            b.Ico(new Vector3(0, 2.55f, 0), new Vector3(0.4f, 0.2f, 0.3f), c, 0.05f, 11);
            b.Cylinder(new Vector3(0, 2.55f, -0.02f), 0.27f, 0.04f, 0.62f, 7, cd);
            b.Box(new Vector3(0, 2.72f, 0.17f), new Vector3(0.16f, 0.2f, 0.06f), k.Jit(t.StoneDark) * 0.6f);
            foreach (var s in new[] { -1f, 1f })
                k.Part(new Vector3(s * 0.26f, 2.25f, 0.18f), new Vector3(35f, 0, s * -25f)).Box(Vector3.zero, new Vector3(0.16f, 0.62f, 0.18f), c);
            b = k.Base();
            b.Box(new Vector3(0, 1.45f, 0.42f), new Vector3(0.09f, 1.25f, 0.035f), t.IronLight);
            b.Box(new Vector3(0, 2.1f, 0.42f), new Vector3(0.52f, 0.07f, 0.07f), t.Iron);
            b.Box(new Vector3(0, 2.26f, 0.42f), new Vector3(0.06f, 0.26f, 0.06f), t.Iron);
            b.Gem(new Vector3(0, 2.44f, 0.42f), 0.06f, 0.09f, Glow(t.Ruby, 0.5f));
            if (!wings) return;
            foreach (var s in new[] { -1f, 1f })
                for (int i = 0; i < 6; i++)
                {
                    float ang = s * (18f + i * 15f);
                    var f = k.Part(new Vector3(s * 0.18f, 2.45f, -0.25f), new Vector3(0, s * -18f, ang));
                    float len = 1.5f - i * 0.12f;
                    f.Box(new Vector3(s * len / 2f, 0, 0), new Vector3(len, 0.15f, 0.05f), i % 2 == 0 ? c : cd);
                    f.Box(new Vector3(s * (len - 0.05f), -0.05f, 0), new Vector3(0.18f, 0.2f, 0.04f), cd);
                }
        }

        // ================================================================ ruínas
        /// <summary>Coluna partida: plinto, tambores tortos, às vezes o capitel, e um tambor caído ao lado.</summary>
        private static void BrokenColumn(Kit k, bool intact = false)
        {
            if (KitModel(k, intact ? "ColunaInteira" : "ColunaRuina")) return;
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.2f, 0), new Vector3(1.15f, 0.4f, 1.15f), k.Jit(t.StoneDark));
            b.Cylinder(new Vector3(0, 0.4f, 0), 0.5f, 0.42f, 0.2f, 10, k.Jit(t.Stone));
            int n = intact ? 6 : 1 + k.R.Next(4);
            float y = 0.6f;
            for (int i = 0; i < n; i++)
            {
                float jx = k.F(-0.03f, 0.03f), jz = k.F(-0.03f, 0.03f);
                b.Cylinder(new Vector3(jx, y, jz), 0.38f, 0.36f, 0.68f, 10, k.StoneJit(), null, k.F(0f, 0.3f));
                y += 0.7f;
            }
            if (intact)
            {
                b.Cylinder(new Vector3(0, y, 0), 0.37f, 0.58f, 0.3f, 10, k.Jit(t.StoneLight));
                b.Box(new Vector3(0, y + 0.42f, 0), new Vector3(1.25f, 0.24f, 1.25f), k.Jit(t.Stone));
            }
            else
            {
                b.Ico(new Vector3(0, y + 0.02f, 0), new Vector3(0.36f, 0.16f, 0.36f), k.Jit(t.Stone), 0.45f, k.R.Next());
                var f = k.Part(new Vector3(k.F(0.9f, 1.4f), 0.36f, k.F(-0.6f, 0.6f)), new Vector3(0, k.F(0, 360), 90));
                f.Cylinder(new Vector3(0, -0.34f, 0), 0.37f, 0.36f, 0.68f, 10, k.StoneJit());
                if (k.Chance(0.6))
                {
                    f = k.Part(new Vector3(k.F(-1.4f, -0.8f), 0.36f, k.F(-0.8f, 0.8f)), new Vector3(0, k.F(0, 360), 90));
                    f.Cylinder(new Vector3(0, -0.34f, 0), 0.37f, 0.36f, 0.68f, 10, k.StoneJit());
                }
            }
            if (t.Frost.a > 0f) k.Base().Ico(new Vector3(0, y + 0.05f, 0), new Vector3(0.42f, 0.1f, 0.42f), t.Frost, 0.3f, k.R.Next());
        }

        /// <summary>Arco ogival (gótico) de cantaria entre dois pilares; quebrado, perde aduelas de um lado e deixa entulho.</summary>
        private static void PointedArch(Kit k, float span, float pillarH, bool broken)
        {
            // modelo do Blender feito com vão e pilares de 3,4 m: estica pela matriz; o quebrado cai para um lado ou para o outro
            float flip = broken && k.Chance(0.5) ? -1f : 1f;
            if (KitModel(k, broken ? "ArcoOgivalQuebrado" : "ArcoOgival", Matrix4x4.Scale(new Vector3(flip * span / 3.4f, pillarH / 3.4f, 1f)))) return;
            var t = k.T; var b = k.Base();
            float hw = span / 2f;
            foreach (var s in new[] { -1f, 1f })
            {
                float x = s * hw;
                b.Box(new Vector3(x, 0.22f, 0), new Vector3(1.05f, 0.44f, 1.05f), k.Jit(t.StoneDark));
                float top = broken && s > 0 ? pillarH * k.F(0.45f, 0.85f) : pillarH;
                for (float y = 0.44f; y < top; y += 0.48f)
                {
                    float h = Mathf.Min(0.48f, top - y);
                    b.Box(new Vector3(x + k.F(-0.03f, 0.03f), y + h / 2f, k.F(-0.03f, 0.03f)), new Vector3(0.78f, h - 0.03f, 0.78f), k.StoneJit());
                }
                if (top >= pillarH - 0.01f) b.Box(new Vector3(x, pillarH + 0.1f, 0), new Vector3(0.98f, 0.2f, 0.98f), k.Jit(t.Stone));
                else b.Ico(new Vector3(x, top, 0), new Vector3(0.4f, 0.18f, 0.4f), k.Jit(t.Stone), 0.4f, k.R.Next());
            }
            // aduelas: cada lado é um arco de raio = vão, com centro no pé do lado oposto (arco ogival equilátero)
            float baseY = pillarH + 0.2f; int segs = 7;
            foreach (var s in new[] { -1f, 1f })
            {
                if (broken && s > 0) continue;
                var center = new Vector2(-s * hw, baseY);
                float a0 = s < 0 ? 180f : 0f, a1 = s < 0 ? 120f : 60f;
                int keep = broken ? 3 + k.R.Next(3) : segs;
                for (int i = 0; i < Mathf.Min(keep, segs); i++)
                {
                    float u0 = Mathf.Lerp(a0, a1, i / (float)segs) * Mathf.Deg2Rad, u1 = Mathf.Lerp(a0, a1, (i + 1) / (float)segs) * Mathf.Deg2Rad;
                    var p0 = center + new Vector2(Mathf.Cos(u0), Mathf.Sin(u0)) * span;
                    var p1 = center + new Vector2(Mathf.Cos(u1), Mathf.Sin(u1)) * span;
                    float um = (u0 + u1) / 2f;
                    var nrm = new Vector2(Mathf.Cos(um), Mathf.Sin(um));
                    var mid = (p0 + p1) / 2f + nrm * 0.28f;
                    var dir = p1 - p0;
                    float rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    k.Part(new Vector3(mid.x, mid.y, 0), new Vector3(0, 0, rot)).Box(Vector3.zero, new Vector3(dir.magnitude + 0.02f, 0.56f, 0.72f), k.StoneJit());
                }
            }
            if (!broken)
            {
                float apex = baseY + span * 0.866f;
                b = k.Base();
                b.Box(new Vector3(0, apex + 0.2f, 0), new Vector3(0.42f, 0.7f, 0.8f), k.Jit(t.StoneLight));
                b.Box(new Vector3(0, apex + 0.15f, 0.41f), new Vector3(0.05f, 0.3f, 0.02f), Glow(t.Ember, 0.85f));
                b.Box(new Vector3(0, apex + 0.2f, 0.41f), new Vector3(0.18f, 0.04f, 0.02f), Glow(t.Ember, 0.85f));
            }
            else Rubble(k, new Vector3(hw * 0.6f, 0, 0.6f), 6);
            if (t.Frost.a > 0f) k.Base().Ico(new Vector3(-hw, pillarH + 0.25f, 0), new Vector3(0.55f, 0.12f, 0.55f), t.Frost, 0.3f, k.R.Next());
        }

        /// <summary>Muro em ruína com janela ogival (lanceta), topo quebrado e entulho no pé. Comprimento ao longo de X.</summary>
        private static void RuinWall(Kit k, float len, float h)
        {
            // modelo do Blender de 5,5 × 4,2 m, esticado no comprimento e na altura pedidos (e espelhado de vez em quando)
            if (KitModel(k, "MuroRuina", Matrix4x4.Scale(new Vector3((k.Chance(0.5) ? -1f : 1f) * len / 5.5f, h / 4.2f, 1f)))) return;
            var t = k.T; var b = k.Base();
            float wx = k.F(-len * 0.2f, len * 0.2f), wHalf = 0.5f, wy0 = 1.3f, wy1 = 2.9f;
            float seedA = k.F(0f, 10f);
            float Top(float x) => h * (0.55f + 0.45f * Mathf.Clamp01(Mathf.PerlinNoise(seedA + x * 0.35f, 0.5f) * 1.4f - 0.1f)) - Mathf.Abs(x) / len * h * 0.5f;
            int row = 0;
            for (float y = 0f; y < h; y += 0.44f, row++)
            {
                float x = -len / 2f + (row % 2 == 0 ? 0f : -0.35f);
                while (x < len / 2f)
                {
                    float bl = k.F(0.55f, 1.15f);
                    float xa = Mathf.Max(x, -len / 2f), xb = Mathf.Min(x + bl, len / 2f);
                    x += bl;
                    if (xb - xa < 0.15f) continue;
                    float cx = (xa + xb) / 2f;
                    if (y > Top(cx)) continue;
                    if (Mathf.Abs(cx - wx) < wHalf + (xb - xa) * 0.3f && y + 0.44f > wy0 && y < wy1) continue;   // vão da janela
                    b.Box(new Vector3(cx, y + 0.22f, k.F(-0.02f, 0.02f)), new Vector3(xb - xa - 0.03f, 0.41f, 0.7f), k.StoneJit());
                }
            }
            if (Top(wx) > wy1 + 0.5f)
            {   // arco ogival da janela e um brilho fraco de brasa vindo de dentro
                foreach (var s in new[] { -1f, 1f })
                    k.Part(new Vector3(wx + s * 0.27f, wy1 + 0.28f, 0), new Vector3(0, 0, s * -58f)).Box(Vector3.zero, new Vector3(0.72f, 0.3f, 0.74f), k.Jit(t.StoneLight));
                b = k.Base();
                b.Box(new Vector3(wx, (wy0 + wy1) / 2f, 0.05f), new Vector3(0.06f, wy1 - wy0, 0.06f), t.Iron);
                b.Box(new Vector3(wx, wy0 + 0.6f, 0.05f), new Vector3(wHalf * 2f, 0.05f, 0.05f), t.Iron);
            }
            Rubble(k, new Vector3(k.F(-len / 3f, len / 3f), 0, 0.9f), 5);
            if (t.Frost.a > 0f) k.Base().Box(new Vector3(0, Top(0) + 0.05f, 0), new Vector3(len * 0.5f, 0.08f, 0.74f), t.Frost);
        }

        private static void Rubble(Kit k, Vector3 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = at + new Vector3(k.F(-1.2f, 1.2f), 0, k.F(-0.6f, 0.6f));
                var f = k.Part(p, new Vector3(k.F(-15, 15), k.F(0, 360), k.F(-15, 15)));
                if (k.Chance(0.5)) f.Box(new Vector3(0, 0.15f, 0), new Vector3(k.F(0.4f, 0.8f), 0.3f, k.F(0.3f, 0.6f)), k.StoneJit());
                else f.Ico(new Vector3(0, 0.1f, 0), new Vector3(k.F(0.2f, 0.4f), 0.15f, k.F(0.2f, 0.35f)), k.StoneJit(), 0.3f, k.R.Next());
            }
        }

        /// <summary>Mausoléu: base em degraus, contrafortes com pináculos, telhado de ardósia íngreme, porta ogival com
        /// brasa por dentro, rosácea com rubi e cruz no alto. É o marco de cada cemitério.</summary>
        private static void Mausoleum(Kit k, Transform parent)
        {
            if (KitModel(k, "Mausoleu")) { AddLight(k.World(new Vector3(0, 1.4f, 3.6f)), k.T.Ember, 7.5f); return; }
            var t = k.T; var b = k.Base();
            var slate = k.Jit(t.StoneDark * 0.75f); slate.a = 1f;
            b.Box(new Vector3(0, 0.15f, 0.3f), new Vector3(5.4f, 0.3f, 6.8f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.4f, 0.1f), new Vector3(4.8f, 0.22f, 6.0f), k.Jit(t.Stone));
            // corpo em fiadas de cantaria
            for (float y = 0.51f; y < 3.5f; y += 0.5f)
            {
                b.Box(new Vector3(0, y + 0.25f, 0), new Vector3(4.0f, 0.47f, 5.0f), k.Jit(t.Stone, 0.07f));
                b.Box(new Vector3(0, y + 0.495f, 0), new Vector3(4.04f, 0.03f, 5.04f), k.Jit(t.StoneDark));
            }
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                {
                    var p = new Vector3(sx * 2.05f, 0, sz * 2.55f);
                    b.Box(p + new Vector3(0, 2.0f, 0), new Vector3(0.6f, 3.9f, 0.6f), k.Jit(t.StoneDark));
                    b.Cylinder(p + new Vector3(0, 3.95f, 0), 0.32f, 0.22f, 0.5f, 4, k.Jit(t.Stone), null, Mathf.PI / 4f);
                    b.Cylinder(p + new Vector3(0, 4.45f, 0), 0.22f, 0f, 0.9f, 4, k.Jit(t.StoneLight), null, Mathf.PI / 4f);
                }
            k.Part(new Vector3(0, 3.5f, 0), new Vector3(0, 90, 0)).Roof(Vector3.zero, new Vector3(5.6f, 2.6f, 4.6f), slate, k.Jit(t.Stone));
            b = k.Base();
            b.Box(new Vector3(0, 6.1f, 0), new Vector3(0.18f, 0.05f, 5.6f), t.Iron);
            for (int i = -4; i <= 4; i++) b.Cylinder(new Vector3(0, 6.1f, i * 0.6f), 0.04f, 0f, 0.25f, 4, t.Iron);
            // cruz de ferro no alto da fachada
            b.Box(new Vector3(0, 6.75f, 2.5f), new Vector3(0.1f, 1.1f, 0.1f), t.Iron);
            b.Box(new Vector3(0, 6.95f, 2.5f), new Vector3(0.6f, 0.1f, 0.1f), t.Iron);
            // porta ogival com brasa por dentro e moldura de aduelas
            b.Box(new Vector3(0, 1.45f, 2.52f), new Vector3(1.3f, 2.0f, 0.04f), KezorLook.Hex(KezorPalette.Interface.Carvao[0]));
            b.Box(new Vector3(0, 1.25f, 2.53f), new Vector3(0.95f, 1.5f, 0.03f), Glow(t.Ember, 0.3f));
            k.Part(new Vector3(0, 2.45f, 2.53f), new Vector3(0, 90, 0)).Roof(Vector3.zero, new Vector3(0.04f, 0.7f, 1.3f), KezorLook.Hex(KezorPalette.Interface.Carvao[0]), KezorLook.Hex(KezorPalette.Interface.Carvao[0]));
            foreach (var s in new[] { -1f, 1f })
            {
                k.Base().Box(new Vector3(s * 0.78f, 1.45f, 2.6f), new Vector3(0.26f, 2.1f, 0.2f), k.Jit(t.StoneLight));
                k.Part(new Vector3(s * 0.42f, 2.82f, 2.6f), new Vector3(0, 0, s * -55f)).Box(Vector3.zero, new Vector3(1.0f, 0.24f, 0.2f), k.Jit(t.StoneLight));
            }
            b = k.Base();
            for (int i = 0; i < 6; i++) b.Box(new Vector3(-0.5f + i * 0.2f, 1.2f, 2.66f), new Vector3(0.04f, 1.9f, 0.04f), t.Iron);   // grade da porta
            b.Box(new Vector3(0, 1.85f, 2.66f), new Vector3(1.2f, 0.05f, 0.05f), t.Iron);
            // rosácea
            k.Part(new Vector3(0, 4.35f, 2.56f), new Vector3(90, 0, 0)).Ring(Vector3.zero, 0.34f, 0.5f, 14, t.Bronze);
            k.Part(new Vector3(0, 4.35f, 2.55f), new Vector3(90, 0, 0)).Cylinder(new Vector3(0, -0.02f, 0), 0.34f, 0.34f, 0.02f, 14, Glow(t.Ember, 0.45f));
            k.Base().Gem(new Vector3(0, 4.35f, 2.6f), 0.09f, 0.13f, Glow(t.Ruby, 0.4f));
            // degraus e velas na entrada
            b = k.Base();
            b.Box(new Vector3(0, 0.1f, 3.35f), new Vector3(2.0f, 0.2f, 0.7f), k.Jit(t.Stone));
            foreach (var s in new[] { -1f, 1f })
            {
                var kk = new Kit { T = t, R = k.R }.At(k.B, k.World(new Vector3(s * 1.4f, 0.2f, 3.4f)), 0f, 0.7f);
                CandleCluster(kk, parent, light: false);
                k.Base();
            }
            AddLight(k.World(new Vector3(0, 1.4f, 3.6f)), t.Ember, 7.5f);
        }

        /// <summary>Sarcófago de pedra com a efígie deitada (masmorras).</summary>
        private static void Sarcophagus(Kit k)
        {
            if (KitModel(k, "Sarcofago")) return;
            var t = k.T; var b = k.Base();
            b.Box(new Vector3(0, 0.1f, 0), new Vector3(1.3f, 0.2f, 2.5f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.55f, 0), new Vector3(1.05f, 0.7f, 2.2f), k.Jit(t.Stone));
            for (int i = -2; i <= 2; i++) b.Box(new Vector3(0.53f, 0.55f, i * 0.42f), new Vector3(0.03f, 0.5f, 0.06f), k.Jit(t.StoneDark));
            b.Box(new Vector3(0, 0.96f, 0), new Vector3(1.18f, 0.14f, 2.34f), k.Jit(t.StoneLight));
            b.Cylinder(new Vector3(0, 1.03f, -0.2f), 0.3f, 0.2f, 0.18f, 8, k.Jit(t.StoneLight));
            b.Box(new Vector3(0, 1.12f, -0.25f), new Vector3(0.44f, 0.12f, 1.4f), k.Jit(t.StoneLight));
            b.Ico(new Vector3(0, 1.17f, 0.72f), new Vector3(0.16f, 0.13f, 0.18f), k.Jit(t.StoneLight), 0.05f, 5);
            b.Box(new Vector3(0, 1.22f, 0.05f), new Vector3(0.06f, 0.05f, 0.7f), t.Bronze);
        }

        // ================================================================ luzes e poças de luz
        private static readonly System.Collections.Generic.List<(Vector3 pos, Color col, float r)> _gothicLights = new System.Collections.Generic.List<(Vector3, Color, float)>();

        /// <summary>Luz local do kit + poça de luz no chão (desenhada pela GothicAtmosphere).</summary>
        private static void AddLight(Vector3 pos, Color col, float range)
        {
            LocalLights.Add(pos, col, range);
            _gothicLights.Add((pos, col, range));
        }
    }
}
