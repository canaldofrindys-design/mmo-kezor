#nullable enable
namespace Kezor.Core.Items
{
    /// <summary>Por onde um item pode sair do dono (story itens-runas-forja 003, TR-items-009).</summary>
    public enum LeaveReason { Vault, Trade, PersonalShop, Drop, PkDrop }

    /// <summary>
    /// A checagem única do item vinculado (<see cref="ItemDefinition.Bound"/>). Todo caminho que tira um item do dono
    /// passa por aqui, e um teste falha se aparecer outra checagem de <c>Def.Bound</c> no Core.
    /// </summary>
    public static class ItemRules
    {
        public static bool CanLeaveOwner(Item it, LeaveReason why, out string error)
        {
            error = "";
            if (!it.Def.Bound) return true;
            error = why switch
            {
                LeaveReason.Vault => "item vinculado não pode ir para o baú",
                LeaveReason.Trade => "item vinculado não pode ser trocado",
                LeaveReason.PersonalShop => "item vinculado não pode ser vendido",
                LeaveReason.Drop => "este item não pode ser largado",
                _ => "item vinculado não cai",
            };
            return false;
        }

        /// <summary>Forma curta para quem só quer saber se pode (ex.: escolher o que cai na morte do PK).</summary>
        public static bool CanLeaveOwner(Item it, LeaveReason why) => CanLeaveOwner(it, why, out _);
    }
}
