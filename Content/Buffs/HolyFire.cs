using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ScriptureMod.Content.Buffs
{
    public class HolyFire : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(NPC npc, ref int buffIndex) => npc.GetGlobalNPC<HolyFireNPC>().Burning = true;
    }

    public class HolyFireNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;
        public bool Burning;

        public override void ResetEffects(NPC npc) => Burning = false;

        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (!Burning) return;
            if (npc.lifeRegen > 0) npc.lifeRegen = 0;
            npc.lifeRegen -= 24;            // 12 damage a second
            if (damage < 3) damage = 3;
        }

        public override void DrawEffects(NPC npc, ref Microsoft.Xna.Framework.Color drawColor)
        {
            if (Burning && Main.rand.NextBool(3))
                Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GoldFlame, 0f, -2f, 0, default, 1.4f)
                    .noGravity = true;
        }
    }
}
