using System;

namespace Kezor.Core.Characters
{
    /// <summary>
    /// Classe jogável de Kezor. Desde 2026-12-10 o jogo recomeça com uma classe só, o Guardião Rúnico (o guerreiro de
    /// armadura pesada); as outras seis saíram com as skills, os sets e as árvores delas. Heróis salvos com uma classe que
    /// não existe mais voltam como Guardião (<see cref="ClassDefinition.FromSaved"/>). Os números 1 a 6 eram dessas classes:
    /// ficam reservados (saves, ranking e protocolo antigos) e não devem ser reaproveitados.
    /// </summary>
    public enum CharacterClass { Warden = 0 }

    [Flags]
    public enum ClassMask { None = 0, Warden = 1, All = 1 }

    /// <summary>Command (Comando) é o 5º atributo, só do Comandante (GDD classes-and-attributes §3.4).</summary>
    public enum StatType { Strength, Agility, Vitality, Energy, Command }

    public struct Attributes
    {
        public int Strength, Agility, Vitality, Energy;
        /// <summary>Comando: só o Comandante (inicial 25); 0 nas outras classes.</summary>
        public int Command;
        public Attributes(int str, int agi, int vit, int ene) { Strength = str; Agility = agi; Vitality = vit; Energy = ene; Command = 0; }
        public int Get(StatType t) => t switch
        {
            StatType.Strength => Strength, StatType.Agility => Agility,
            StatType.Vitality => Vitality, StatType.Command => Command, _ => Energy
        };
        /// <summary>Soma atributo a atributo (bônus de raça sobre a base da classe).</summary>
        public Attributes Plus(Attributes b) => new Attributes(Strength + b.Strength, Agility + b.Agility, Vitality + b.Vitality, Energy + b.Energy) { Command = Command + b.Command };

        public void Add(StatType t, int v)
        {
            switch (t)
            {
                case StatType.Strength: Strength += v; break;
                case StatType.Agility: Agility += v; break;
                case StatType.Vitality: Vitality += v; break;
                case StatType.Command: Command += v; break;
                default: Energy += v; break;
            }
        }
    }

    /// <summary>
    /// Definição de uma classe. As fórmulas seguem as do MU Online clássico (conferidas no OpenMU):
    /// vida = HpConst + HpPerLevel·Nv + HpPerVitality·VIT, mana igual com ENE, dano por divisores dos atributos etc.
    /// Ver docs/MECANICAS_MU.md.
    /// </summary>
    public sealed class ClassDefinition
    {
        /// <summary>Comando inicial do Comandante (e depois do renascimento).</summary>
        public const int InitialCommand = 25;

        public CharacterClass Class;
        public string DisplayName = "";
        public string Code = "";
        public string Lore = "";
        public Attributes BaseStats;
        public int PointsPerLevel = 5;
        /// <summary>Vida = HpConst + HpPerLevel·Nv + HpPerVitality·VIT.</summary>
        public float HpConst, HpPerLevel, HpPerVitality;
        /// <summary>Mana = MpConst + MpPerLevel·Nv + MpPerEnergy·(ENE − MpEnergyOffset).</summary>
        public float MpConst, MpPerLevel, MpPerEnergy;
        public int MpEnergyOffset;
        /// <summary>AG (Vigor) máximo = AgEne·ENE + AgVit·VIT + AgAgi·AGI + AgStr·FOR.</summary>
        public float AgEne, AgVit, AgAgi, AgStr;
        /// <summary>AG recuperado a cada tique: fração do máximo (Guardião 5%, demais 3%).</summary>
        public float AgRecovery = 0.03f;
        /// <summary>Dano físico: FOR/StrDiv + AGI/AgiDamageDiv + ENE/EnePhysDiv + VIT/VitPhysDiv (0 = não usa).</summary>
        public int StrDivMin, StrDivMax;
        public int AgiDamageDivMin, AgiDamageDivMax;
        public int EnePhysDivMin, EnePhysDivMax;
        public int VitPhysDivMin, VitPhysDivMax;
        /// <summary>Invocadora: o dano físico usa (FOR + AGI) / StrDiv.</summary>
        public bool StrAgiCombined;
        /// <summary>Dano mágico ENE/EneDiv (0 = sem magia).</summary>
        public int EneDivMin, EneDivMax;
        /// <summary>Defesa = AGI / AgiDivDefense; taxa de defesa = AGI / AgiDivDefenseRate.</summary>
        public int AgiDivDefense, AgiDivDefenseRate = 3;
        /// <summary>Taxa de ataque = ArPerLevel·Nv + ArPerAgi·AGI + FOR/ArStrDiv.</summary>
        public float ArPerLevel = 5f, ArPerAgi = 1.5f;
        public int ArStrDiv = 4;
        /// <summary>Velocidade de ataque = AGI / AttackSpeedDiv; de magia = AGI / MagicSpeedDiv.</summary>
        public int AttackSpeedDiv = 15, MagicSpeedDiv = 20;
        /// <summary>O ataque normal da classe é magia (usa a velocidade de magia).</summary>
        public bool CastsMagic;
        /// <summary>Multiplicador das skills: SkillMultiplier + SkillMultiplierPerEnergy·ENE.</summary>
        public float SkillMultiplier = 1f, SkillMultiplierPerEnergy;
        public float BasicRange;                       // alcance do ataque básico (unidades do mundo)
        /// <summary>Corrida a pé de todas as classes (m/s). Era 5,5; subiu para 6,8 no remodelamento de movimento e câmera
        /// e voltou para 5,0 no mesmo dia (Alex Lima, 2026-12-10: no mapa aberto o herói parecia acelerado; o trote da
        /// vila, 4,4, estava certo). Ver movimento-e-camera.md.</summary>
        public const float BaseRunSpeed = 5.0f;

        /// <summary>Velocidade de movimento: igual para todas as classes (decidido por Alex Lima em 2026-11-29).</summary>
        public float MoveSpeed = BaseRunSpeed;
        /// <summary>Resumo do papel para a tela de criação.</summary>
        public string Role = "";

        public static ClassMask MaskOf(CharacterClass c) => (ClassMask)(1 << (int)c);

        public static ClassDefinition Get(CharacterClass c) => Warden;

        /// <summary>Classe de um save: qualquer número de classe que não existe mais vira o Guardião.</summary>
        public static CharacterClass FromSaved(int value) => Enum.IsDefined(typeof(CharacterClass), value) ? (CharacterClass)value : CharacterClass.Warden;

        // Papel no MU: Dark Knight
        public static readonly ClassDefinition Warden = new ClassDefinition
        {
            Class = CharacterClass.Warden, DisplayName = "Guardião Rúnico", Code = "GUA",
            Lore = "Soldados que gravam runas de juramento na própria armadura. Linha de frente, muita vida, golpes em combo.", Role = "Linha de frente",
            BaseStats = new Attributes(28, 20, 25, 10), PointsPerLevel = 5,
            HpConst = 35, HpPerLevel = 2f, HpPerVitality = 3f, MpConst = 10, MpPerLevel = 0.5f, MpPerEnergy = 1f,
            AgEne = 1f, AgVit = 0.3f, AgAgi = 0.2f, AgStr = 0.15f, AgRecovery = 0.05f,
            StrDivMin = 6, StrDivMax = 4, AgiDivDefense = 3, AgiDivDefenseRate = 3,
            AttackSpeedDiv = 15, MagicSpeedDiv = 20, SkillMultiplier = 2f, SkillMultiplierPerEnergy = 0.001f, BasicRange = 2.3f
        };
        public static readonly ClassDefinition[] All = { Warden };

        public static bool TryParse(string code, out CharacterClass cls)
        {
            foreach (var d in All)
                if (string.Equals(d.Code, code, StringComparison.OrdinalIgnoreCase)) { cls = d.Class; return true; }
            cls = CharacterClass.Warden; return false;
        }
    }
}
