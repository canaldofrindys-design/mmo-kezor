#nullable enable
using System.Collections.Generic;
using Kezor.Core.Characters;

namespace Kezor.Core.Server
{
    /// <summary>
    /// Gravação do ouro entre herói e cofre (ADR-0016, Decisão 6): a foto do herói é tirada na thread dona dele (o canal) e gravada
    /// junto com a guilda num lote só, na thread do dono das guildas (o Realm). Com o gravador (<c>WriterRepository</c>) é uma
    /// transação; nos repositórios antigos, grava um depois do outro.
    /// </summary>
    /// <example><code>
    /// var foto = store.SnapshotHero(heroi);          // no canal, já sem o ouro depositado
    /// store.SaveGuildAndHero(guilda, foto);          // no Realm, depois de somar no cofre
    /// </code></example>
    public interface IGuildGoldStore
    {
        /// <summary>Foto do herói como está agora (imutável). Chamar só na thread que é dona do herói.</summary>
        object SnapshotHero(Character c);
        /// <summary>Grava a guilda e, se houver, a foto do herói, juntos.</summary>
        void SaveGuildAndHero(Guild g, object? hero);
        /// <summary>
        /// Igual, dizendo quem perdeu: <paramref name="heroFirst"/> = o herói pagou (depósito, Insígnias), então, sem transação, a foto
        /// dele vai antes da guilda; senão (saque) a guilda vai antes. Uma queda entre os dois perde o valor, nunca o duplica. Com o
        /// gravador é uma transação e a ordem não importa.
        /// </summary>
        void SaveGuildAndHero(Guild g, object? hero, bool heroFirst) => SaveGuildAndHero(g, hero);
        /// <summary>Grava só a foto do herói (resgate de canal que caiu).</summary>
        void SaveHero(object hero);
        /// <summary>Guilda, herói e um estado do Realm (o castelo, nas melhorias do cerco) juntos.</summary>
        void SaveGuildHeroAndRealmState(Guild g, object? hero, string key, string json);
    }

    /// <summary>Para repositórios sem gravador (testes, JSON, banco direto): a foto é o JSON do herói; grava guilda e herói em sequência.</summary>
    public sealed class RepoGuildGoldStore : IGuildGoldStore
    {
        private readonly IGuildRepository _guilds;
        private readonly ICharacterRepository _chars;

        public RepoGuildGoldStore(IGuildRepository guilds, ICharacterRepository chars) { _guilds = guilds; _chars = chars; }

        public object SnapshotHero(Character c) => MiniJson.Write(SaveData.CharacterToJson(c, includeVault: c.AccountName == ""), pretty: false);

        public void SaveGuildAndHero(Guild g, object? hero)
        {
            _guilds.SaveGuild(g);
            if (hero != null) SaveHero(hero);
        }

        /// <summary>Sem transação, quem perdeu grava primeiro (ver <see cref="IGuildGoldStore.SaveGuildAndHero(Guild, object?, bool)"/>).</summary>
        public void SaveGuildAndHero(Guild g, object? hero, bool heroFirst)
        {
            if (heroFirst && hero != null) { SaveHero(hero); _guilds.SaveGuild(g); }
            else SaveGuildAndHero(g, hero);
        }

        /// <summary>Sem gravador: um depois do outro; o estado vai para o repositório de heróis ou de guildas que souber guardá-lo.</summary>
        public void SaveGuildHeroAndRealmState(Guild g, object? hero, string key, string json)
        {
            SaveGuildAndHero(g, hero);
            (_chars as IRealmStateRepository ?? _guilds as IRealmStateRepository)?.SaveRealmState(key, json);
        }

        public void SaveHero(object hero)
        {
            if (hero is string json && MiniJson.Read(json) is IDictionary<string, object?> o)
                _chars.Save(SaveData.CharacterFromJson(o, 0));
        }
    }
}
