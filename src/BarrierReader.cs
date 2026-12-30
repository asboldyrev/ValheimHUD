using System.Reflection;
using HarmonyLib;

namespace ValheimHUD
{
    // One passive adapter for both the player and summoned creatures.
    // These are runtime status-effect fields, not changes to the effect.
    internal static class BarrierReader
    {
        private static readonly FieldInfo Total=AccessTools.Field(typeof(SE_Shield),"m_totalAbsorbDamage");
        private static readonly FieldInfo Damage=AccessTools.Field(typeof(SE_Shield),"m_damage");
        internal static BarrierValue Read(Character character)
        {
            var manager=character.GetSEMan();
            if(manager==null)return default;
            foreach(var effect in manager.GetStatusEffects())
            {
                if(!(effect is SE_Shield shield))continue;
                if(Total?.GetValue(shield) is float total&&Damage?.GetValue(shield) is float damage)
                    return new BarrierValue(true,total,damage);
                return new BarrierValue(true,0,0);
            }
            return default;
        }
    }
}
