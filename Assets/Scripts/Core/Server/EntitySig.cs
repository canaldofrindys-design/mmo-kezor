#nullable enable
using System;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Assinaturas de entidade do snapshot (ADR-0014 Decisão 5, rede-protocolo-tick story 005): <c>InfoSig</c> é o hash dos campos de
    /// ficha (nome, nível, guilda, loja, grupo, arma, aparência, valor do estandarte, renascimento…) e <c>MoveSig</c> o hash do que muda
    /// a cada passo (x e z em décimos, hp, maxhp, direção). FNV-1a de 64 bits, estável entre execuções e sem alocar.
    /// Cada tipo tem uma função de ficha e o teste de campos (EntitySigTests) confere, pelo número de parâmetros, que todo campo
    /// novo também passou pelo teste.
    /// </summary>
    public static class EntitySig
    {
        public const ulong Seed = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        public static ulong Add(ulong h, int v)
        {
            unchecked
            {
                uint u = (uint)v;
                for (int i = 0; i < 4; i++) { h ^= u & 0xFF; h *= Prime; u >>= 8; }
                return h;
            }
        }

        public static ulong Add(ulong h, string? s)
        {
            unchecked
            {
                if (s == null) return Add(h, -1);
                h = Add(h, s.Length);   // separa "ab"+"c" de "a"+"bc"
                foreach (char ch in s) { h ^= (byte)ch; h *= Prime; h ^= (byte)(ch >> 8); h *= Prime; }
                return h;
            }
        }

        /// <summary>Posição em décimos de metro (o que o cliente vê); passos menores que 5 cm não mudam a assinatura.</summary>
        public static int Tenths(float v) => (int)Math.Round(v * 10f, MidpointRounding.AwayFromZero);

        public static ulong Move(float x, float z, int hp, int maxHp, int dir)
            => Add(Add(Add(Add(Add(Seed, Tenths(x)), Tenths(z)), hp), maxHp), dir);

        public static ulong Player(int id, string name, int level, int cls, int party, int infamy, int weapon, string appearance,
                                   string guild, string shop, int rebirths, int race = 0, int profession = 0)
        {
            ulong h = Add(Seed, 'P');
            h = Add(Add(Add(Add(h, id), name), level), cls);
            h = Add(Add(Add(Add(h, party), infamy), weapon), appearance);
            return Add(Add(Add(Add(Add(h, guild), shop), rebirths), race), profession);
        }

        /// <summary><paramref name="lives"/> conta os renascimentos do monstro: renascer com o mesmo id é ficha nova.</summary>
        public static ulong Monster(int id, int defId, int ownerId, int lives)
            => Add(Add(Add(Add(Add(Seed, 'M'), id), defId), ownerId), lives);

        public static ulong Banner(int id, int kind, string owner, float radius, int value)
            => Add(Add(Add(Add(Add(Add(Seed, 'B'), id), kind), owner), Tenths(radius)), value);

        public static ulong Drop(int id, int defId, int level, int rarity, string name)
            => Add(Add(Add(Add(Add(Add(Seed, 'D'), id), defId), level), rarity), name);
    }

    /// <summary>O que o snapshot guarda de cada entidade entre um envio e outro: as duas assinaturas e as linhas já montadas.</summary>
    public sealed class SnapEntity
    {
        public int Id, Map;
        public float X, Z;
        public ulong InfoSig, MoveSig;
        /// <summary>Ficha (<c>+;…</c>); só é remontada quando <see cref="InfoSig"/> muda.</summary>
        public string Plus = "";
        /// <summary>Movimento (<c>~;id;x;z;hp;maxhp;dir</c>); só é remontado quando <see cref="MoveSig"/> muda.</summary>
        public string Move = "";
        public int Seen;
        /// <summary>Quantas vezes cada linha foi remontada (para teste e para o relatório do soak).</summary>
        public int PlusBuilds, MoveBuilds;
    }

    /// <summary>O que uma sessão já mandou de uma entidade (ADR-0014 Decisão 6).</summary>
    public sealed class KnownEntity
    {
        public ulong Info, Move;
        public int Seen;
    }
}
