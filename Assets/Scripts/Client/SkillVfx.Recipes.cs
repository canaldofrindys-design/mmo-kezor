using System;
using Kezor.Core.Visual;
using UnityEngine;
using Kezor.Core.Combat;

namespace Kezor.Client
{
    /// <summary>
    /// Receita visual de cada skill, no espírito do MU (golpes que brilham, magias que explodem, chão que racha), com
    /// formas e cores próprias do Kezor. Entradas: <see cref="Hit"/> (skill de alvo único, a cada golpe),
    /// <see cref="Area"/> (skill de área, uma vez no centro), <see cref="AreaVictim"/> (cada monstro pego pela área),
    /// <see cref="Cast"/> (buff, estandarte, invocação), <see cref="Combo"/> (Golpe do Fluxo) e <see cref="Dot"/> (chaga).
    /// </summary>
    public sealed partial class SkillVfx
    {
        // ---------------------------------------------------------------- paleta
        // Cores das skills pela paleta "efeitos" onde batiam com as de runa (+9 dourado, +13 violeta, +15 ciano) ou com o
        // Ascendente: a skill não pode parecer brilho de refino (guia de arte, Princípio 2).
        private static readonly Color Rune = KezorLook.Hex("#ff9a3c"), RuneHot = KezorLook.Hex("#ffe1a8");
        private static readonly Color Steel = KezorLook.Hex("#9fc8ff"), SteelHot = KezorLook.Hex("#eef6ff");
        private static readonly Color Violet = KezorLook.Hex(KezorPalette.Efeitos.Sombra[2]), VioletHot = KezorLook.Hex("#e6dcff");
        private static readonly Color Fire = KezorLook.Hex("#ff5a14"), FireHot = KezorLook.Hex("#ffd27a"), Ember = KezorLook.Hex("#ff2e0a");
        private static readonly Color Bolt1 = KezorLook.Hex("#6fb0ff"), BoltHot = KezorLook.Hex("#eaf4ff");
        private static readonly Color Ice = KezorLook.Hex(KezorPalette.Efeitos.Gelo[1]), IceHot = KezorLook.Hex("#e4fbff");
        private static readonly Color Leaf = KezorLook.Hex(KezorPalette.Efeitos.Vida[1]), LeafHot = KezorLook.Hex("#e2ffc8");
        private static readonly Color Wrath = KezorLook.Hex("#ff4a2a");
        private static readonly Color Gold = KezorLook.Hex(KezorPalette.Efeitos.Sagrado[1]), GoldHot = KezorLook.Hex("#fff1c4");
        private static readonly Color Azure = KezorLook.Hex("#4aa8ff"), AzureHot = KezorLook.Hex("#d8eeff");
        private static readonly Color Eclipse = KezorLook.Hex(KezorPalette.Efeitos.Sombra[2]);
        private static readonly Color Wisp = KezorLook.Hex(KezorPalette.Efeitos.Gelo[2]), WispHot = KezorLook.Hex("#e6ffff");
        private static readonly Color Toxic = KezorLook.Hex(KezorPalette.Efeitos.Veneno[2]), Rot = KezorLook.Hex("#c04aff");
        private static readonly Color Ash = new Color(0.16f, 0.13f, 0.12f, 0.6f), AshLight = new Color(0.32f, 0.29f, 0.26f, 0.45f);
        private static readonly Color DustCol = new Color(0.42f, 0.36f, 0.29f, 0.5f), DustLight = new Color(0.58f, 0.52f, 0.44f, 0.35f);
        private static readonly Color Void = new Color(0.12f, 0.02f, 0.22f, 0.75f);

        // ---------------------------------------------------------------- pontos do corpo
        private static Vector3 Ground(Vector3 p) => new Vector3(p.x, WorldBuilder.Height(p.x, p.z), p.z);
        private static Vector3 Chest(EntityView v) => v.transform.position + Vector3.up * v.Height * 0.6f;
        private static Vector3 Hand(EntityView v) => v.transform.position + Vector3.up * v.Height * 0.62f + v.transform.forward * 0.45f;
        private static Vector3 Flat(Vector3 d) { d.y = 0; return d.sqrMagnitude < 1e-4f ? Vector3.forward : d.normalized; }

        /// <summary>Segue o peito do alvo enquanto ele existir; se sumir (morreu), fica no último ponto.</summary>
        private static Func<Vector3> Track(EntityView? v, Vector3 fallback)
        {
            var last = fallback;
            return () => { if (v != null) last = Chest(v); return last; };
        }

        private static Color A(Color c, float a) { c.a = a; return c; }

        // ================================================================ blocos de efeito
        /// <summary>Explosão: clarão em estrela, bola de fogo, faíscas, anel no chão, fumaça e luz.</summary>
        private void Boom(Vector3 p, Color c, Color hot, float s, bool smoke = true, float delay = 0f)
        {
            Flare(p, hot, 2.4f * s, 0.3f, Look.Star, null, delay, 4f);
            Flare(p, c, 4f * s, 0.5f, Look.Glow, null, delay);
            P(new Emit { Pos = p, A = c, B = hot, Count = (int)(26 * s) + 4, Speed = V(2f * s, 7f * s), Size = V(0.25f * s, 0.6f * s), Life = V(0.2f, 0.5f), Drag = 4f, Radius = 0.2f, Delay = delay });
            Sparks(p, hot, c, (int)(30 * s) + 6, 10f * s, 0.09f, 1f, delay);
            var g = Ground(p);
            Decal(g, c, 0.3f * s, 2.8f * s, 0.55f, Look.Ring, 2.2f, 0, delay);
            Decal(g, c, 0.6f * s, 2f * s, 1.2f, Look.Glow, 1.3f, 0, delay);
            if (smoke) P(new Emit { Pos = p, A = Ash, B = AshLight, Count = (int)(10 * s) + 3, Speed = V(0.4f, 1.4f * s), Size = V(0.7f * s, 1.3f * s), Life = V(0.9f, 1.6f), Look = Look.Smoke, Grow = true, Up = 0.7f, Radius = 0.4f * s, Noise = 0.3f, Delay = delay + 0.05f });
            Flash(p + Vector3.up * 0.5f, c, 7f * s + 2f, 6f, 0.5f, delay);
        }

        /// <summary>Onda de choque no chão: anel que corre, poeira que levanta e (opcional) pedras.</summary>
        private void Shock(Vector3 g, Color c, float radius, float delay = 0f, int rocks = 0)
        {
            Decal(g, c, 0.3f, radius, 0.5f, Look.Ring, 2.4f, 0, delay);
            P(new Emit { Pos = g + Vector3.up * 0.15f, A = DustCol, B = DustLight, Count = 18, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.4f, Thickness = 0f, Speed = V(radius * 1.2f, radius * 2.2f), Size = V(0.5f, 1f), Life = V(0.5f, 0.9f), Look = Look.Smoke, Grow = true, Drag = 3f, Delay = delay });
            if (rocks > 0) Chunks(g, rocks, 5f, delay);
        }

        private void Chunks(Vector3 g, int n, float speed, float delay = 0f, float size = 0.22f) =>
            P(new Emit { Pos = g + Vector3.up * 0.2f, A = Color.white, B = new Color(0.8f, 0.75f, 0.7f, 1f), Count = n, Form = ParticleSystemShapeType.Cone, Angle = 35f, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.5f, Speed = V(speed * 0.5f, speed), Size = V(size * 0.5f, size), Life = V(0.7f, 1.1f), Gravity = 1.6f, Mesh = Rock, Solid = true, Delay = delay });

        /// <summary>Coluna de fogo que sobe do chão (brasas esticadas, chamas que crescem, clarão e brilho no chão).</summary>
        private void Pillar(Vector3 g, Color c, Color hot, float radius, float height, float delay = 0f, float life = 0.7f)
        {
            float up = height / Mathf.Max(0.2f, life * 0.8f);
            P(new Emit { Pos = g, A = c, B = hot, Count = 16, Rate = 70, Duration = life * 0.5f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius, Speed = V(0f, 0.3f), Up = up, Size = V(radius * 0.7f, radius * 1.4f), Life = V(life * 0.5f, life), Grow = true, Noise = 0.4f, Delay = delay });
            P(new Emit { Pos = g, A = hot, B = c, Count = 12, Rate = 40, Duration = life * 0.4f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius * 0.8f, Speed = V(0f, 0.2f), Up = up * 1.4f, Size = V(0.05f, 0.1f), Life = V(life * 0.5f, life), Stretch = 0.08f, Delay = delay });
            Flare(g + Vector3.up * 0.4f, hot, radius * 3.5f, 0.3f, Look.Glow, null, delay);
            Decal(g, c, radius * 0.8f, radius * 2.4f, life + 0.4f, Look.Glow, 1.6f, 0, delay);
        }

        /// <summary>Partículas que convergem para um ponto (carga antes do golpe).</summary>
        private void Charge(Vector3 p, Color c, float radius, float time, Transform? follow = null) =>
            P(new Emit { Pos = p, Follow = follow, Local = follow != null, A = c, B = Color.white, Count = 30, Rate = 40, Duration = time * 0.6f, Radius = radius, Thickness = 0f, Speed = V(0f, 0f), Radial = -radius / Mathf.Max(0.1f, time * 0.8f), Size = V(0.06f, 0.14f), Life = V(time * 0.7f, time), Stretch = 0.1f });

        /// <summary>Aura que sobe em volta de alguém (buffs): fagulhas e chamas subindo, presas ao corpo.</summary>
        private void Aura(EntityView v, Color c, Color hot, float radius, float time, float up = 2.4f, Look look = Look.Glow, float orbit = 2.5f)
        {
            var root = v.transform;
            P(new Emit { Pos = root.position + Vector3.up * 0.1f, Follow = root, Local = true, A = c, B = hot, Count = 10, Rate = 70, Duration = time, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius, Thickness = 0.3f, Speed = V(0f, 0.1f), Up = up, Orbit = orbit, Size = V(0.12f, 0.3f), Life = V(0.5f, 0.9f), Look = look, Spin = look != Look.Glow });
            P(new Emit { Pos = root.position + Vector3.up * 0.1f, Follow = root, Local = true, A = hot, B = c, Count = 0, Rate = 45, Duration = time, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius * 0.8f, Speed = V(0f, 0f), Up = up * 1.5f, Size = V(0.04f, 0.08f), Life = V(0.4f, 0.8f), Stretch = 0.12f });
        }

        /// <summary>Corte no alvo: arco de lâmina vindo do lado do atacante.</summary>
        private void Slash(EntityView a, EntityView t, Color c, float radius, float tilt, float a0, float a1, float dur, float width, float delay = 0f)
        {
            var fwd = Flat(t.transform.position - a.transform.position);
            var center = Chest(t) - fwd * radius * 0.55f;
            Sweep(center, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, tilt), radius, a0, a1, dur, c, width, delay);
        }

        /// <summary>Corte vertical (de cima para baixo ou ao contrário) no plano frente/cima.</summary>
        private void VSlash(EntityView a, EntityView t, Color c, float radius, float a0, float a1, float dur, float width, float delay = 0f)
        {
            var fwd = Flat(t.transform.position - a.transform.position);
            var center = Chest(t) - fwd * radius * 0.6f + Vector3.up * 0.1f;
            Sweep(center, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, 90), radius, a0, a1, dur, c, width, delay);
        }

        private void Impact(Vector3 p, Color c, Color hot, float s, float delay = 0f)
        {
            Flare(p, hot, 1.5f * s, 0.22f, Look.Star, null, delay, 4f);
            Flare(p, c, 2.2f * s, 0.3f, Look.Glow, null, delay);
            Sparks(p, hot, c, (int)(14 * s) + 4, 6f * s, 0.07f, 0.8f, delay);
        }

        // ================================================================ entradas
        /// <summary>Skill de alvo único (ou golpe nº <paramref name="seq"/> de uma skill de vários golpes). false = sem receita.</summary>
        public bool Hit(int skillId, EntityView a, EntityView t, HitType type, int seq)
        {
            var src = Hand(a); var dst = Chest(t); var track = Track(t, dst);
            var fwd = Flat(t.transform.position - a.transform.position);
            switch (skillId)
            {
                // ------------------------------------------------ Guardião
                case 1:   // Corte Rúnico: arco de runa em brasa e um círculo rúnico no alvo
                    Slash(a, t, Rune, 1.3f, -25f, -75f, 85f, 0.16f, 0.55f);
                    Later(0.08f, () => { Impact(track(), Rune, RuneHot, 1.1f); Decal(t.transform.position, Rune, 0.3f, 1.3f, 0.6f, Look.Rune, 2.2f, 120f); Flash(track(), Rune, 5f, 4f, 0.3f); });
                    return true;
                case 50:  // Golpe Descendente
                    VSlash(a, t, Steel, 1.4f, 110f, -45f, 0.17f, 0.6f);
                    Later(0.1f, () =>
                    {
                        var g = Ground(t.transform.position);
                        Impact(track(), Steel, SteelHot, 1.1f);
                        Decal(g, Steel, 0.2f, 1.6f, 0.6f, Look.Crack, 2f);
                        Shock(g, Steel, 1.8f);
                    });
                    return true;
                case 51:  // Talho Ascendente
                    VSlash(a, t, Rune, 1.4f, -50f, 120f, 0.17f, 0.6f);
                    Later(0.08f, () =>
                    {
                        Impact(track(), Rune, RuneHot, 1f);
                        P(new Emit { Pos = track(), A = RuneHot, B = Rune, Count = 26, Form = ParticleSystemShapeType.Cone, Angle = 20f, ShapeRot = new Vector3(-90, 0, 0), Speed = V(4f, 9f), Size = V(0.05f, 0.1f), Life = V(0.3f, 0.6f), Gravity = 1.2f, Stretch = 0.08f, Drag = 1f });
                    });
                    return true;
                case 52:  // Arremetida: avanço com a ponta da arma
                    Beam(src, dst + fwd * 0.6f, Steel, 0.45f, 0.25f);
                    Flare(dst, SteelHot, 1.6f, 0.25f, Look.Star);
                    P(new Emit { Pos = dst, Rot = Quaternion.LookRotation(fwd), A = SteelHot, B = Steel, Count = 22, Form = ParticleSystemShapeType.Cone, Angle = 18f, Speed = V(5f, 10f), Size = V(0.05f, 0.1f), Life = V(0.2f, 0.4f), Stretch = 0.08f, Drag = 2f });
                    Decal(Ground(t.transform.position), Steel, 0.2f, 1.4f, 0.4f, Look.Ring, 2f);
                    return true;

                // ------------------------------------------------ Arcanista
                case 3:   // Dardo Etéreo: estrela violeta com cauda de purpurina
                    Charge(src, Violet, 0.6f, 0.15f);
                    Missile(src, track, 0.3f, Violet, 0.35f, p => { Impact(p, Violet, VioletHot, 1f); Decal(Ground(p), Violet, 0.2f, 1.2f, 0.4f, Look.Ring, 2f); Flash(p, Violet, 5f, 4f, 0.3f); }, 0.5f, 0.22f, 0.3f, 60f, 0f, 0f, Look.Star);
                    return true;
                case 36:  // Centelha Rubra: bola de fogo
                    Missile(src, track, 0.32f, Fire, 0.5f, p => Boom(p, Fire, FireHot, 0.75f), 0.35f, 0.4f, 0.35f, 70f);
                    Flash(src, Fire, 4f, 3f, 0.25f);
                    return true;
                case 37:  // Onda do Véu: onda de força que corre rente ao chão
                {
                    var g0 = Ground(a.transform.position) + fwd * 0.6f; var g1 = Ground(t.transform.position);
                    Missile(g0 + Vector3.up * 0.45f, () => Ground(t != null ? t.transform.position : g1) + Vector3.up * 0.45f, 0.45f, Azure, 0.9f, p =>
                    {
                        Impact(p + Vector3.up * 0.4f, Azure, AzureHot, 1.3f);
                        P(new Emit { Pos = Ground(p), A = AzureHot, B = Azure, Count = 30, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.5f, Speed = V(0f, 0.3f), Up = 6f, Size = V(0.06f, 0.12f), Life = V(0.3f, 0.6f), Stretch = 0.1f });
                        Decal(Ground(p), Azure, 0.3f, 2f, 0.5f, Look.Ring, 2.5f);
                    }, 0f, 0.9f, 0.35f, 80f);
                    for (int i = 0; i < 7; i++)
                    {
                        var at = Vector3.Lerp(g0, g1, (i + 0.5f) / 7f);
                        Decal(Ground(at), Azure, 0.2f, 1.1f, 0.45f, Look.Ring, 2.2f, 0, i * 0.06f);
                    }
                    return true;
                }
                case 38:  // Raio do Véu: raios que caem do céu
                {
                    Bolt(src, src + Vector3.up * 1.4f, Bolt1, 0.12f, 0.25f, 1, 0.25f);
                    var top = dst + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 10f, UnityEngine.Random.Range(-1.5f, 1.5f));
                    Bolt(top, dst, Bolt1, 0.5f, 0.45f, 3, 0.7f);
                    Bolt(top + new Vector3(0.8f, 0, -0.4f), dst, Bolt1, 0.22f, 0.35f, 1, 0.9f, 0.06f);
                    Bolt(top + new Vector3(-0.6f, 0, 0.7f), dst, BoltHot, 0.18f, 0.3f, 1, 0.9f, 0.12f);
                    Flare(dst, BoltHot, 3f, 0.3f, Look.Star, null, 0f, 5f);
                    Flare(dst, Bolt1, 4.5f, 0.4f);
                    Sparks(dst, BoltHot, Bolt1, 34, 9f, 0.07f, 1f);
                    Decal(Ground(t.transform.position), Bolt1, 0.4f, 1.9f, 0.8f, Look.Crack, 2.5f);
                    Flash(dst + Vector3.up, BoltHot, 10f, 9f, 0.4f);
                    ShakeNear(dst, 0.12f, 0.2f);
                    return true;
                }
                case 39:  // Queda de Astro: rocha em brasa que despenca
                {
                    var g = Ground(t.transform.position);
                    var sky = g + new Vector3(-3.5f, 11f, -2.5f);
                    Missile(sky, () => Ground(t != null ? t.transform.position : g) + Vector3.up * 0.3f, 0.55f, Fire, 1f, p =>
                    {
                        Boom(p, Fire, FireHot, 1.6f);
                        Decal(Ground(p), Fire, 0.6f, 2.6f, 1.4f, Look.Crack, 2.2f);
                        Chunks(Ground(p), 12, 6f);
                        ShakeNear(p, 0.3f, 0.35f);
                    }, 0f, 0.9f, 0.5f, 90f, 0f, 0f, Look.Glow, Rock);
                    Decal(g, Fire, 1.4f, 0.6f, 0.55f, Look.Rune, 1.6f, 200f);   // alvo marcado enquanto a pedra cai
                    return true;
                }

                // ------------------------------------------------ Patrulheiro
                case 5:   // Disparo Perfurante: flecha dourada que rasga o ar
                    Missile(src, track, 0.18f, Gold, 0.28f, p =>
                    {
                        Flare(p, GoldHot, 1.8f, 0.22f, Look.Star, null, 0f, 4f);
                        P(new Emit { Pos = p, Rot = Quaternion.LookRotation(fwd), A = GoldHot, B = Gold, Count = 24, Form = ParticleSystemShapeType.Cone, Angle = 22f, Speed = V(5f, 11f), Size = V(0.05f, 0.09f), Life = V(0.2f, 0.45f), Stretch = 0.08f, Drag = 2f });
                        Decal(Ground(p), Gold, 0.2f, 1.2f, 0.35f, Look.Ring, 2f);
                    }, 0.12f, 0.16f, 0.22f, 30f, 0f, 0f, Look.Star);
                    return true;
                case 44:  // Flecha de Geada: flecha de gelo que estilhaça em cristais
                    Missile(src, track, 0.22f, Ice, 0.3f, p =>
                    {
                        Flare(p, IceHot, 2f, 0.3f, Look.Star, null, 0f, 4f);
                        P(new Emit { Pos = p, A = A(Ice, 0f), B = A(IceHot, 0f), Count = 12, Speed = V(2f, 4.5f), Size = V(0.25f, 0.5f), Life = V(0.5f, 0.9f), Gravity = 1.4f, Mesh = Crystal, Radius = 0.2f });
                        P(new Emit { Pos = p, A = new Color(0.75f, 0.92f, 1f, 0.45f), B = new Color(0.9f, 0.97f, 1f, 0.3f), Count = 10, Speed = V(0.3f, 1f), Size = V(0.8f, 1.4f), Life = V(0.8f, 1.3f), Look = Look.Smoke, Grow = true, Radius = 0.4f });
                        Decal(Ground(p), Ice, 0.4f, 1.8f, 1.3f, Look.Crack, 2f);
                        Flash(p, Ice, 5f, 4f, 0.4f);
                    }, 0.12f, 0.18f, 0.3f, 50f);
                    return true;

                // ------------------------------------------------ Lâmina Arcana
                case 10:  // Fio Encantado: corte azul cheio de runas
                    Slash(a, t, Azure, 1.25f, 20f, -80f, 80f, 0.15f, 0.5f);
                    Later(0.08f, () => { Impact(track(), Azure, AzureHot, 1f); P(new Emit { Pos = track(), A = AzureHot, B = Azure, Count = 10, Speed = V(0.5f, 2f), Size = V(0.2f, 0.4f), Life = V(0.4f, 0.7f), Look = Look.Star, Spin = true, Radius = 0.6f }); });
                    return true;
                case 13:  // Corte Estelar: dois cortes que se cruzam e uma chuva de estrelas
                    Slash(a, t, AzureHot, 1.4f, 35f, -85f, 85f, 0.16f, 0.5f);
                    Slash(a, t, Azure, 1.4f, -35f, 85f, -85f, 0.16f, 0.5f, 0.1f);
                    Sweep(Chest(t) + Vector3.down * 0.8f, Quaternion.identity, 1f, 0f, 540f, 0.45f, AzureHot, 0.25f, 0.05f, 1.6f, 0.3f);
                    for (int i = 0; i < 7; i++)
                        Flare(dst + UnityEngine.Random.insideUnitSphere * 1.1f, i % 2 == 0 ? AzureHot : GoldHot, UnityEngine.Random.Range(0.8f, 1.5f), 0.35f, Look.Star, null, 0.08f + i * 0.04f, 4f);
                    Later(0.15f, () => { Impact(track(), Azure, AzureHot, 1.3f); Flash(track(), Azure, 6f, 5f, 0.4f); });
                    return true;
                case 15:  // Eclipse da Lâmina: sombra que implode e um X devastador
                    P(new Emit { Pos = dst, A = Void, B = A(Eclipse, 0.5f), Count = 36, Radius = 2.6f, Thickness = 0f, Speed = V(0f, 0f), Radial = -8f, Size = V(0.4f, 0.8f), Life = V(0.3f, 0.35f), Look = Look.Smoke });
                    Charge(dst, Eclipse, 2.4f, 0.3f);
                    Later(0.25f, () =>
                    {
                        if (t == null || a == null) return;
                        Slash(a, t, Eclipse, 1.8f, 45f, -90f, 90f, 0.14f, 0.9f);
                        Slash(a, t, VioletHot, 1.8f, -45f, 90f, -90f, 0.14f, 0.9f, 0.05f);
                        Flare(track(), VioletHot, 3.2f, 0.35f, Look.Star, null, 0.1f, 5f);
                        Boom(track(), Eclipse, VioletHot, 1f, false, 0.1f);
                        P(new Emit { Pos = track(), A = Void, B = A(Eclipse, 0.4f), Count = 14, Speed = V(1f, 3f), Size = V(0.8f, 1.4f), Life = V(0.6f, 1f), Look = Look.Smoke, Grow = true, Drag = 2f, Delay = 0.1f });
                        Decal(Ground(t.transform.position), Eclipse, 0.5f, 2.6f, 1.2f, Look.Crack, 2.4f, 0, 0.1f);
                        ShakeNear(track(), 0.2f, 0.25f);
                    });
                    return true;

                // ------------------------------------------------ Comandante
                case 16:  // Estocada de Lança: lança de luz dourada
                    Beam(src, dst + fwd * 0.4f, Gold, 0.35f, 0.25f);
                    Flare(dst, GoldHot, 1.8f, 0.25f, Look.Star, null, 0.03f, 4f);
                    P(new Emit { Pos = dst, Rot = Quaternion.LookRotation(fwd), A = GoldHot, B = Gold, Count = 20, Form = ParticleSystemShapeType.Cone, Angle = 20f, Speed = V(4f, 9f), Size = V(0.05f, 0.09f), Life = V(0.2f, 0.4f), Stretch = 0.08f, Drag = 2f });
                    return true;

                // ------------------------------------------------ Invocador
                case 22:  // Sussurro do Eco: espírito que serpenteia até o alvo
                    Missile(src, track, 0.4f, Wisp, 0.32f, p => { Impact(p, Wisp, WispHot, 0.9f); Decal(Ground(p), Wisp, 0.2f, 1.2f, 0.4f, Look.Ring, 2f); }, 0.6f, 0.2f, 0.45f, 40f, 0f, 0.7f);
                    return true;
                case 24:  // Maldição do Peso: gelo que prende o alvo
                    Missile(src, track, 0.35f, Ice, 0.35f, p =>
                    {
                        var g = Ground(p);
                        Flare(p, IceHot, 2.2f, 0.3f, Look.Star, null, 0f, 4f);
                        P(new Emit { Pos = g, A = A(Ice, 0f), B = A(IceHot, 0f), Count = 10, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.8f, Thickness = 0f, Speed = V(0.2f, 0.6f), Up = 1.6f, Size = V(0.4f, 0.8f), Life = V(0.8f, 1.1f), Mesh = Crystal });
                        P(new Emit { Pos = p + Vector3.up * 1.2f, A = IceHot, B = Ice, Count = 24, Radius = 0.8f, Speed = V(0f, 0.2f), Gravity = 1.5f, Size = V(0.05f, 0.1f), Life = V(0.5f, 0.8f), Stretch = 0.1f });
                        Decal(g, Ice, 0.6f, 1.8f, 1.6f, Look.Rune, 1.8f, -60f);
                        Flash(p, Ice, 5f, 4f, 0.5f);
                    }, 0.5f, 0.25f, 0.35f, 40f);
                    return true;
                case 25:  // Chaga Ecoante: gota venenosa que espirra e corrói
                    Missile(src, track, 0.38f, Toxic, 0.35f, p =>
                    {
                        Impact(p, Toxic, A(Toxic, 1f), 0.9f);
                        P(new Emit { Pos = p, A = new Color(0.35f, 0.6f, 0.1f, 0.5f), B = new Color(0.45f, 0.15f, 0.55f, 0.45f), Count = 12, Speed = V(0.4f, 1.5f), Size = V(0.6f, 1.1f), Life = V(0.8f, 1.3f), Look = Look.Smoke, Grow = true, Radius = 0.3f });
                        P(new Emit { Pos = p, A = Toxic, B = Rot, Count = 22, Speed = V(1.5f, 4f), Size = V(0.06f, 0.14f), Life = V(0.4f, 0.8f), Gravity = 1.8f });
                        Decal(Ground(p), Rot, 0.4f, 1.6f, 1.5f, Look.Glow, 1.4f);
                    }, 0.5f, 0.25f, 0.4f, 50f, 0f, 0.4f);
                    return true;

                // ------------------------------------------------ Punho de Brasa
                case 28:  // Jab de Brasa: quatro socos curtos, cada um uma fagulha
                {
                    float d = seq * 0.1f;
                    var off = UnityEngine.Random.insideUnitSphere * 0.25f;
                    Later(d, () =>
                    {
                        var p = track() + off - fwd * 0.2f;
                        Flare(p, FireHot, 1.1f, 0.16f, Look.Star, null, 0f, 4f);
                        Flare(p, Fire, 1.4f, 0.2f);
                        P(new Emit { Pos = p, Rot = Quaternion.LookRotation(fwd), A = FireHot, B = Fire, Count = 10, Form = ParticleSystemShapeType.Cone, Angle = 25f, Speed = V(3f, 6f), Size = V(0.04f, 0.08f), Life = V(0.15f, 0.35f), Stretch = 0.07f, Drag = 2f });
                    });
                    if (seq == 0) Flash(dst, Fire, 4f, 3f, 0.5f);
                    return true;
                }
                case 29:  // Gancho Ígneo: dois ganchos de baixo para cima
                    VSlash(a, t, Fire, 1f, -70f, 120f, 0.14f, 0.45f, seq * 0.16f);
                    Later(seq * 0.16f + 0.06f, () =>
                    {
                        Impact(track(), Fire, FireHot, 1f);
                        P(new Emit { Pos = track(), A = FireHot, B = Ember, Count = 18, Form = ParticleSystemShapeType.Cone, Angle = 25f, ShapeRot = new Vector3(-90, 0, 0), Speed = V(3f, 7f), Size = V(0.05f, 0.1f), Life = V(0.3f, 0.6f), Gravity = 1f, Stretch = 0.07f });
                    });
                    return true;
                case 31:  // Rajada de Punhos: corrente de socos que explode no último
                {
                    float d = seq * 0.09f;
                    Later(d, () =>
                    {
                        var p = track() - fwd * 0.3f + UnityEngine.Random.insideUnitSphere * 0.3f;
                        Flare(p, FireHot, 1.5f, 0.18f, Look.Star, null, 0f, 4f);
                        Flare(p, Fire, 1.9f, 0.22f);
                        Decal(Ground(p), Fire, 0.2f, 1.2f, 0.35f, Look.Ring, 2f);
                        Sparks(p, FireHot, Fire, 10, 6f);
                        if (seq >= 3) { Boom(track(), Fire, FireHot, 0.8f); ShakeNear(p, 0.12f, 0.15f); }
                    });
                    return true;
                }
                case 33:  // Fúria do Núcleo: o punho junta o calor e explode
                    Charge(src, FireHot, 1.4f, 0.3f, a.transform);
                    Flare(src, Fire, 1.5f, 0.35f, Look.Glow, a.transform);
                    Later(0.28f, () =>
                    {
                        if (t == null) return;
                        var p = track();
                        Beam(a != null ? Hand(a) : p - fwd, p + fwd * 0.8f, FireHot, 0.7f, 0.25f);
                        Boom(p, Fire, FireHot, 2f);
                        Pillar(Ground(p), Fire, FireHot, 0.9f, 4.5f, 0.05f, 0.9f);
                        Decal(Ground(p), Ember, 0.6f, 3.2f, 1.4f, Look.Crack, 2.4f);
                        Chunks(Ground(p), 10, 6f);
                        ShakeNear(p, 0.45f, 0.4f);
                    });
                    return true;
            }
            return false;
        }

        /// <summary>Skill de área: o efeito grande, uma vez, no ponto do alvo (<paramref name="g"/>, no chão).</summary>
        public bool Area(int skillId, EntityView? a, Vector3 g, float radius)
        {
            var origin = a != null ? a.transform.position : g;
            var fwd = Flat(g - origin);
            var src = a != null ? Hand(a) : g + Vector3.up * 1.2f;
            switch (skillId)
            {
                case 2:   // Ciclone de Aço: giro duplo em volta do Guardião
                {
                    var c = Ground(origin) + Vector3.up * 1f;
                    Sweep(c, Quaternion.LookRotation(fwd), 1.8f, 0f, 720f, 0.45f, Steel, 0.75f, 0f, 0f, 0.25f);
                    Sweep(c + Vector3.down * 0.35f, Quaternion.LookRotation(fwd), 2.4f, 40f, 760f, 0.45f, Rune, 0.55f, 0.04f, 0f, 0.25f);
                    Decal(Ground(origin), Steel, 0.5f, 3.4f, 0.6f, Look.Ring, 2.4f);
                    P(new Emit { Pos = c, A = SteelHot, B = Rune, Count = 40, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 1.6f, Thickness = 0f, Speed = V(3f, 7f), Size = V(0.05f, 0.1f), Life = V(0.25f, 0.5f), Stretch = 0.08f, Drag = 2f, Delay = 0.1f });
                    Shock(Ground(origin), Steel, 3f, 0.1f);
                    ShakeNear(c, 0.08f, 0.2f);
                    return true;
                }
                case 34:  // Estocada Mortal: estocada que atravessa o alvo
                {
                    var dst = g + Vector3.up * 1.1f;
                    Beam(src, dst + fwd * 1.8f, Wrath, 0.55f, 0.3f);
                    Beam(src, dst + fwd * 1.8f, RuneHot, 0.18f, 0.22f);
                    Flare(dst, RuneHot, 2.2f, 0.28f, Look.Star, null, 0.04f, 4f);
                    P(new Emit { Pos = dst, Rot = Quaternion.LookRotation(fwd), A = RuneHot, B = Wrath, Count = 34, Form = ParticleSystemShapeType.Cone, Angle = 28f, Speed = V(5f, 12f), Size = V(0.05f, 0.11f), Life = V(0.25f, 0.5f), Stretch = 0.08f, Drag = 2f });
                    Decal(g, Wrath, 0.3f, 1.8f, 0.5f, Look.Ring, 2.2f);
                    Flash(dst, Wrath, 6f, 5f, 0.35f);
                    return true;
                }
                case 35:  // Fúria Rúnica: golpe no chão que racha a terra
                {
                    if (a != null) Sweep(Ground(origin) + fwd * 0.8f + Vector3.up * 1.2f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0, 0, 90), 1.5f, 120f, -20f, 0.14f, Rune, 0.7f);
                    Later(0.12f, () =>
                    {
                        Flare(g + Vector3.up * 0.6f, RuneHot, 3.8f, 0.35f, Look.Star, null, 0f, 5f);
                        Decal(g, Rune, 0.5f, 4f, 1.6f, Look.Crack, 2.8f);
                        Decal(g, Rune, 0.4f, 4.4f, 0.55f, Look.Ring, 2.6f);
                        Decal(g, Rune, 1f, 3f, 1.4f, Look.Glow, 1.2f);
                        Chunks(g, 16, 7f);
                        Shock(g, Rune, 4f);
                        Sparks(g + Vector3.up * 0.3f, RuneHot, Rune, 40, 9f, 0.09f, 1.2f);
                        Flash(g + Vector3.up, Rune, 10f, 7f, 0.6f);
                        ShakeNear(g, 0.35f, 0.4f);
                        for (int i = 0; i < 5; i++)
                        {
                            float ang = (i * 72f + UnityEngine.Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                            var at = Ground(g + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 2.3f);
                            Pillar(at, Rune, RuneHot, 0.35f, 2.2f, 0.18f + i * 0.07f, 0.5f);
                            Chunks(at, 3, 4f, 0.18f + i * 0.07f, 0.15f);
                        }
                    });
                    return true;
                }
                case 54:  // Redemoinho do Vórtice: a lâmina gira e puxa tudo
                {
                    var c = Ground(origin) + Vector3.up * 0.3f;
                    for (int i = 0; i < 3; i++)
                        Sweep(c, Quaternion.Euler(0, i * 120f, 0), 2.1f - i * 0.4f, 0f, 900f, 0.7f, i == 1 ? VioletHot : Violet, 0.5f, i * 0.05f, 1.6f, 0.3f);
                    P(new Emit { Pos = c + Vector3.up * 0.8f, A = Violet, B = Wisp, Count = 70, Radius = 3.6f, Thickness = 0f, Speed = V(0f, 0f), Radial = -6f, Orbit = 5f, Size = V(0.06f, 0.14f), Life = V(0.5f, 0.6f), Stretch = 0.1f });
                    Decal(Ground(origin), Violet, 1f, 3.2f, 1f, Look.Rune, 2.4f, 360f);
                    Flare(c + Vector3.up * 0.8f, VioletHot, 3f, 0.5f);
                    Flash(c + Vector3.up, Violet, 8f, 6f, 0.7f);
                    ShakeNear(c, 0.1f, 0.3f);
                    return true;
                }

                case 4:   // Chuva de Brasas: chuva de brasas grandes sobre a área
                {
                    Decal(g, Fire, radius * 0.9f, radius, 1.9f, Look.Rune, 2f, 40f, 0f, null, 0.2f);
                    for (int i = 0; i < 12; i++)
                    {
                        var land = Ground(g + Rnd2(radius * 0.9f));
                        var sky = land + new Vector3(-2f + UnityEngine.Random.Range(-0.5f, 0.5f), 9f, -1.5f);
                        bool smoke = i % 3 == 0;
                        Missile(sky, () => land + Vector3.up * 0.2f, 0.42f, Fire, 0.5f, p => Boom(p, Fire, FireHot, 0.55f, smoke), 0f, 0.45f, 0.3f, 30f, 0.1f + i * 0.09f);
                    }
                    Flash(g + Vector3.up * 2f, Fire, 10f, 4f, 1.6f, 0.3f);
                    Later(0.5f, () => ShakeNear(g, 0.12f, 0.8f));
                    return true;
                }
                case 40:  // Tormenta Espiral: tornado cortante
                {
                    float life = 1.6f;
                    P(new Emit { Pos = g, A = WispHot, B = Azure, Count = 0, Rate = 150, Duration = life, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.5f, Speed = V(0f, 0.2f), Up = 4f, Orbit = 7f, Radial = 0.9f, Size = V(0.06f, 0.12f), Life = V(0.6f, 0.9f), Stretch = 0.09f });
                    P(new Emit { Pos = g, A = DustCol, B = DustLight, Count = 0, Rate = 45, Duration = life, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.6f, Speed = V(0f, 0.2f), Up = 2.6f, Orbit = 5.5f, Radial = 0.7f, Size = V(0.6f, 1.1f), Life = V(0.8f, 1.1f), Look = Look.Smoke, Grow = true });
                    P(new Emit { Pos = g, A = Color.white, B = Color.white, Count = 0, Rate = 10, Duration = life * 0.8f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 1.2f, Speed = V(0f, 0.2f), Up = 3f, Orbit = 6f, Size = V(0.08f, 0.18f), Life = V(0.8f, 1f), Mesh = Rock, Solid = true });
                    for (int i = 0; i < 5; i++)
                        Sweep(g, Quaternion.Euler(0, i * 72f, 0), 0.8f + i * 0.25f, 0f, 720f, 0.7f, i % 2 == 0 ? WispHot : Azure, 0.35f, i * 0.18f, 3.5f, 0.3f);
                    Decal(g, Azure, 0.5f, radius, life, Look.Ring, 1.6f, 0f, 0f, null, 0.2f);
                    Decal(g, Azure, 1f, 2.5f, life, Look.Glow, 1f);
                    Flash(g + Vector3.up * 1.5f, Azure, 8f, 4f, life);
                    return true;
                }
                case 41:  // Espíritos do Véu: espíritos que saem girando do Arcanista
                {
                    var c0 = Ground(origin);
                    Decal(c0, Violet, 1f, radius, 1.2f, Look.Rune, 2.2f, 120f);
                    Flare(src, VioletHot, 2.5f, 0.4f);
                    float spin = UnityEngine.Random.Range(0f, 360f);
                    for (int i = 0; i < 10; i++)
                    {
                        float ang = (spin + i * 36f) * Mathf.Deg2Rad;
                        var end = Ground(c0 + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius) + Vector3.up * 1f;
                        var col = i % 2 == 0 ? Violet : Wisp;
                        Missile(c0 + Vector3.up * 1.2f, () => end, 0.65f, col, 0.45f, p => Impact(p, col, VioletHot, 0.7f), 1.2f, 0.4f, 0.5f, 25f, i * 0.035f, 1.4f);
                    }
                    Flash(c0 + Vector3.up, Violet, 9f, 5f, 0.9f);
                    return true;
                }
                case 42:  // Fornalha do Véu: anel de colunas de fogo e a explosão no meio
                {
                    Decal(g, Fire, radius * 0.95f, radius, 1.8f, Look.Rune, 2.4f, 70f, 0f, null, 0.15f);
                    for (int i = 0; i < 10; i++)
                    {
                        float ang = i * 36f * Mathf.Deg2Rad;
                        var at = Ground(g + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius * 0.8f);
                        Pillar(at, Fire, FireHot, 0.5f, 3.5f, i * 0.05f, 0.8f);
                    }
                    Boom(g + Vector3.up * 0.8f, Fire, FireHot, 2.3f, true, 0.6f);
                    Pillar(g, Ember, FireHot, 1.2f, 6f, 0.6f, 1f);
                    Decal(g, Ember, 0.5f, radius * 1.2f, 0.6f, Look.Ring, 2.8f, 0f, 0.6f);
                    Decal(g, Ember, 1f, radius, 1.6f, Look.Crack, 2f, 0f, 0.6f);
                    Later(0.6f, () => ShakeNear(g, 0.4f, 0.45f));
                    return true;
                }

                case 6:   // Saraivada: leque de flechas
                {
                    var side = Vector3.Cross(Vector3.up, fwd);
                    for (int i = 0; i < 5; i++)
                    {
                        var land = Ground(g + side * ((i - 2) * radius * 0.35f)) + Vector3.up * 0.6f;
                        Missile(src, () => land, 0.22f, Gold, 0.22f, p => { Impact(p, Gold, GoldHot, 0.7f); Decal(Ground(p), Gold, 0.2f, 1f, 0.35f, Look.Ring, 2f); }, 0.5f, 0.12f, 0.2f, 20f, (i % 2) * 0.05f, 0f, Look.Star);
                    }
                    return true;
                }
                case 43:  // Flecha Trespassante: atravessa a fila de inimigos
                {
                    var hit = g + Vector3.up * 1.1f; var end = hit + fwd * 5f;
                    Missile(src, () => end, 0.28f, Leaf, 0.3f, p => Flare(p, LeafHot, 1.2f, 0.25f, Look.Star), 0f, 0.2f, 0.25f, 40f, 0f, 0f, Look.Star);
                    Beam(src, end, Leaf, 0.3f, 0.45f, 0.08f);
                    Flare(hit, LeafHot, 1.8f, 0.3f, Look.Star, null, 0.1f, 4f);
                    return true;
                }

                case 11:  // Onda Arcana: onda azul que se abre
                    Flare(g + Vector3.up * 1f, AzureHot, 2.4f, 0.3f, Look.Star, null, 0f, 4f);
                    Decal(g, Azure, 0.3f, radius + 0.4f, 0.5f, Look.Ring, 2.6f);
                    Decal(g, AzureHot, 0.3f, radius, 0.6f, Look.Ring, 2f, 0f, 0.1f);
                    P(new Emit { Pos = g + Vector3.up * 0.6f, A = AzureHot, B = Azure, Count = 40, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.3f, Thickness = 0f, Speed = V(5f, 8f), Size = V(0.06f, 0.12f), Life = V(0.25f, 0.45f), Stretch = 0.1f, Drag = 2f });
                    Flash(g + Vector3.up, Azure, 7f, 5f, 0.4f);
                    return true;
                case 14:  // Maré de Lâminas: redemoinho de lâminas em brasa
                {
                    for (int i = 0; i < 6; i++)
                        Sweep(g + Vector3.up * (0.4f + i * 0.25f), Quaternion.Euler(0, i * 60f, 0), 1f + (i % 3) * 0.8f, 0f, 540f, 0.5f, i % 2 == 0 ? Fire : FireHot, 0.5f, i * 0.06f, 0.3f, 0.25f);
                    P(new Emit { Pos = g, A = FireHot, B = Ember, Count = 30, Rate = 60, Duration = 0.6f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius * 0.7f, Speed = V(0f, 0.3f), Up = 1.5f, Orbit = 6f, Size = V(0.05f, 0.1f), Life = V(0.4f, 0.8f), Stretch = 0.09f });
                    Decal(g, Fire, 0.5f, radius, 0.9f, Look.Ring, 2.2f);
                    Decal(g, Fire, 1f, radius * 0.8f, 1.1f, Look.Glow, 1.2f);
                    Flash(g + Vector3.up, Fire, 8f, 5f, 0.7f);
                    ShakeNear(g, 0.12f, 0.3f);
                    return true;
                }

                case 18:  // Ordem: Investida!: estrela dourada que explode no alvo
                    Missile(src, () => g + Vector3.up * 1f, 0.25f, Gold, 0.5f, p =>
                    {
                        Boom(p, Gold, GoldHot, 1.1f, false);
                        Decal(Ground(p), Gold, 0.5f, 2f, 1f, Look.Rune, 2.2f, 90f);
                    }, 0.4f, 0.3f, 0.3f, 50f, 0f, 0f, Look.Star);
                    return true;
                case 21:  // Ordem: Cerco de Ferro: o chão se ergue em lanças de ferro
                {
                    for (int i = 0; i < 3; i++) Shock(g, Steel, radius * (0.6f + i * 0.25f), i * 0.15f, i == 0 ? 10 : 0);
                    P(new Emit { Pos = g, A = new Color(0.55f, 0.58f, 0.62f, 1f), B = new Color(0.75f, 0.72f, 0.62f, 1f), Count = 16, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = radius * 0.8f, Speed = V(0f, 0.2f), Up = 3.5f, Gravity = 1.4f, Size = V(0.5f, 0.9f), Life = V(0.6f, 0.8f), Mesh = Crystal, Solid = true, Delay = 0.05f });
                    Decal(g, Gold, 1f, radius, 1.4f, Look.Rune, 2f, 50f);
                    Flare(g + Vector3.up * 0.8f, GoldHot, 3f, 0.35f, Look.Star, null, 0f, 4f);
                    Flash(g + Vector3.up, Gold, 9f, 5f, 0.6f);
                    ShakeNear(g, 0.3f, 0.45f);
                    return true;
                }

                case 27:  // Coro dos Ecos: espíritos que vêm de todos os lados e estouram no centro
                {
                    var mid = g + Vector3.up * 0.9f;
                    Decal(g, Wisp, 1f, radius, 1.4f, Look.Rune, 2.2f, -90f);
                    for (int i = 0; i < 10; i++)
                    {
                        float ang = i * 36f * Mathf.Deg2Rad;
                        var from = Ground(g + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radius) + Vector3.up * 1.6f;
                        Missile(from, () => mid, 0.5f, i % 2 == 0 ? Wisp : Rot, 0.35f, null, 0.8f, 0.3f, 0.4f, 20f, i * 0.03f, 0.8f);
                    }
                    Later(0.58f, () =>
                    {
                        Boom(mid, Wisp, WispHot, 1.2f, false);
                        P(new Emit { Pos = mid, A = new Color(0.25f, 0.5f, 0.55f, 0.4f), B = new Color(0.45f, 0.2f, 0.55f, 0.4f), Count = 14, Speed = V(1f, 3f), Size = V(0.8f, 1.4f), Life = V(0.8f, 1.3f), Look = Look.Smoke, Grow = true, Drag = 2f });
                    });
                    return true;
                }

                case 32:  // Coluna de Cinzas: quatro golpes que erguem colunas de fogo e cinza
                    for (int i = 0; i < 4; i++)
                    {
                        var at = Ground(g + Rnd2(radius * 0.6f));
                        float d = i * 0.12f;
                        Pillar(at, Fire, FireHot, 0.6f, 4f, d, 0.8f);
                        P(new Emit { Pos = at, A = Ash, B = AshLight, Count = 8, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.6f, Speed = V(0f, 0.3f), Up = 2.5f, Size = V(0.7f, 1.2f), Life = V(1f, 1.5f), Look = Look.Smoke, Grow = true, Noise = 0.4f, Delay = d + 0.1f });
                        Decal(at, Ember, 0.3f, 1.4f, 0.4f, Look.Ring, 2.2f, 0f, d);
                        Later(d, () => ShakeNear(at, 0.1f, 0.12f));
                    }
                    Flash(g + Vector3.up, Fire, 8f, 5f, 0.8f);
                    return true;
            }
            return false;
        }

        /// <summary>Cada monstro pego por uma skill de área: um impacto pequeno na cor da skill.</summary>
        public void AreaVictim(int skillId, EntityView t)
        {
            var (c, hot) = skillId switch
            {
                2 or 21 => (Steel, SteelHot),
                34 => (Wrath, RuneHot),
                35 => (Rune, RuneHot),
                54 or 41 or 15 => (Violet, VioletHot),
                4 or 42 or 14 or 32 => (Fire, FireHot),
                40 or 11 => (Azure, AzureHot),
                6 or 18 => (Gold, GoldHot),
                43 => (Leaf, LeafHot),
                27 => (Wisp, WispHot),
                _ => (Steel, SteelHot),
            };
            Impact(Chest(t), c, hot, 0.6f, UnityEngine.Random.Range(0.05f, 0.2f));
        }

        /// <summary>Skill sem alvo: buffs, estandartes e invocações, em volta de quem lançou.</summary>
        public bool Cast(SkillDefinition sk, EntityView? v, Vector3 g)
        {
            var root = v != null ? v.transform : null;
            var chest = v != null ? Chest(v) : g + Vector3.up * 1.2f;
            switch (sk.Kind)
            {
                case SkillKind.Banner:
                {   // estandarte: coluna de luz do céu, círculo do tamanho da aura e fagulhas subindo
                    var c = Models.BannerColor((int)sk.Buff);
                    var hot = Color.Lerp(c, Color.white, 0.6f);
                    Beam(g + Vector3.up * 14f, g, c, 1.4f, 0.6f);
                    Beam(g + Vector3.up * 14f, g, hot, 0.4f, 0.5f);
                    Flare(g + Vector3.up * 0.5f, hot, 3.5f, 0.4f, Look.Star, null, 0f, 4f);
                    Decal(g, c, sk.AuraRadius * 0.4f, sk.AuraRadius, 2.4f, Look.Rune, 1.8f, 30f, 0f, null, 0.25f);
                    Decal(g, c, 0.4f, sk.AuraRadius, 0.6f, Look.Ring, 2.4f);
                    P(new Emit { Pos = g, A = c, B = hot, Count = 20, Rate = 60, Duration = 1.6f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = sk.AuraRadius * 0.85f, Speed = V(0f, 0.1f), Up = 1.6f, Size = V(0.08f, 0.18f), Life = V(0.8f, 1.4f), Noise = 0.2f });
                    Flash(g + Vector3.up * 1.5f, c, 10f, 5f, 1.2f);
                    return true;
                }
                case SkillKind.Summon:
                {   // portal girando do lado do Invocador e algo subindo dele
                    bool light = sk.Id == 26;
                    var c = light ? Gold : Violet; var hot = light ? GoldHot : VioletHot;
                    var fwd = v != null ? Flat(v.transform.forward) : Vector3.forward;
                    var at = Ground(g + fwd * 1.4f);
                    Decal(at, c, 0.3f, 1.9f, 2f, Look.Rune, 2.4f, 140f, 0f, null, 0.2f);
                    Decal(at, c, 0.5f, 1.6f, 2f, Look.Glow, 1.4f);
                    P(new Emit { Pos = at, A = c, B = hot, Count = 20, Rate = 90, Duration = 1.2f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 1.2f, Thickness = 0.2f, Speed = V(0f, 0.1f), Up = 3f, Orbit = 3f, Radial = -0.6f, Size = V(0.06f, 0.14f), Life = V(0.6f, 1f), Stretch = 0.1f });
                    if (!light) P(new Emit { Pos = at, A = Void, B = A(Eclipse, 0.4f), Count = 10, Rate = 12, Duration = 1f, Form = ParticleSystemShapeType.Circle, ShapeRot = new Vector3(-90, 0, 0), Radius = 0.8f, Speed = V(0f, 0.2f), Up = 1.2f, Size = V(0.8f, 1.4f), Life = V(1f, 1.4f), Look = Look.Smoke, Grow = true });
                    Flare(at + Vector3.up * 1f, hot, 3f, 0.6f, Look.Star, null, 0.5f, 4f);
                    Flash(at + Vector3.up, c, 7f, 5f, 1.4f);
                    return true;
                }
            }
            if (v == null) return false;
            switch (sk.Id)
            {
                case 12:  // Lâmina Ressonante: chama azul que envolve o herói
                    Aura(v, Azure, AzureHot, 0.6f, 1.1f, 2.6f);
                    Sweep(v.transform.position + Vector3.up * 0.2f, Quaternion.identity, 0.9f, 0f, 720f, 0.8f, AzureHot, 0.3f, 0f, 2f, 0.35f);
                    Decal(v.transform.position, Azure, 0.5f, 2f, 1.4f, Look.Rune, 2.2f, 90f, 0f, root);
                    Flare(chest, AzureHot, 2.6f, 0.4f, Look.Star, root, 0f, 4f);
                    Flash(chest, Azure, 6f, 4f, 0.9f, 0f, root);
                    return true;
                case 30:  // Passo da Chama: chamas nos pés e anel de fogo
                    Aura(v, Fire, FireHot, 0.55f, 1.2f, 2.2f, Look.Glow, 3.5f);
                    Decal(v.transform.position, Fire, 0.3f, 2.4f, 0.6f, Look.Ring, 2.6f);
                    Decal(v.transform.position, Fire, 0.6f, 1.6f, 1.4f, Look.Glow, 1.4f, 0f, 0f, root);
                    Flare(chest, FireHot, 2.4f, 0.35f, Look.Star, root, 0f, 4f);
                    Flash(chest, Fire, 6f, 4f, 0.9f, 0f, root);
                    return true;
                case 45:  // Casca do Bosque: folhas girando e casca de luz verde
                    Aura(v, Leaf, LeafHot, 1f, 1f, 1.2f, Look.Shard, 3f);
                    P(new Emit { Pos = chest, Follow = root, Local = true, A = Leaf, B = LeafHot, Count = 60, Radius = 1.15f, Thickness = 0f, Speed = V(0f, 0f), Size = V(0.06f, 0.12f), Life = V(0.6f, 0.9f), Pop = true });
                    Decal(v.transform.position, Leaf, 0.6f, sk.PartyBuff ? sk.AuraRadius * 0.5f : 2f, 1.6f, Look.Rune, 2f, 45f);
                    Flash(chest, Leaf, 6f, 4f, 0.8f, 0f, root);
                    return true;
                case 46:  // Fúria do Bosque: aura vermelha que sobe em labaredas
                    Aura(v, Wrath, RuneHot, 0.7f, 1f, 3.5f);
                    Decal(v.transform.position, Wrath, 0.6f, sk.PartyBuff ? sk.AuraRadius * 0.5f : 2f, 1.6f, Look.Rune, 2.2f, -60f);
                    Flare(chest, RuneHot, 2.6f, 0.4f, Look.Star, root, 0f, 4f);
                    Flash(chest, Wrath, 6f, 4f, 0.8f, 0f, root);
                    return true;
                case 53:  // Postura de Escudo: cúpula dourada que se fecha em volta
                    P(new Emit { Pos = chest, Follow = root, Local = true, A = Gold, B = GoldHot, Count = 80, Radius = 1.2f, Thickness = 0f, Speed = V(0f, 0f), Size = V(0.06f, 0.12f), Life = V(0.7f, 1f), Pop = true });
                    Decal(v.transform.position, Gold, 0.6f, 1.6f, 1.2f, Look.Rune, 2.2f, 90f, 0f, root);
                    Flare(chest, GoldHot, 2.6f, 0.4f, Look.Star, root, 0f, 4f);
                    Flash(chest, Gold, 5f, 4f, 0.7f, 0f, root);
                    return true;
            }
            // outro buff qualquer: um brilho simples na cor da classe
            Aura(v, Steel, SteelHot, 0.6f, 0.8f);
            Decal(v.transform.position, Steel, 0.5f, 1.8f, 1f, Look.Rune, 2f, 60f);
            return true;
        }

        /// <summary>Golpe do Fluxo (Punho de Brasa, 5º acerto): explosão de fogo no alvo.</summary>
        public void Combo(EntityView t)
        {
            var p = Chest(t);
            Boom(p, Fire, FireHot, 1.1f);
            Decal(Ground(t.transform.position), Ember, 0.3f, 2.4f, 0.8f, Look.Crack, 2.4f);
            ShakeNear(p, 0.15f, 0.2f);
        }

        /// <summary>Tique da chaga: bolhas venenosas subindo do alvo.</summary>
        public void Dot(EntityView t)
        {
            var p = Chest(t);
            P(new Emit { Pos = p, A = Toxic, B = Rot, Count = 10, Radius = 0.4f, Speed = V(0.2f, 0.6f), Up = 1f, Size = V(0.08f, 0.18f), Life = V(0.5f, 0.8f), Pop = true });
            Flare(p, Rot, 1.2f, 0.3f);
        }

        private static Vector3 Rnd2(float r) { var v = UnityEngine.Random.insideUnitCircle * r; return new Vector3(v.x, 0, v.y); }
    }
}
