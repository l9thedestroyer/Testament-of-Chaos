using Terraria.ID;
using Terraria.ModLoader;
using ScriptureMod.Content.Projectiles;

namespace ScriptureMod.Content.Items.Gear
{
    // One line per item. Stats and effects live in OreData.cs, behaviour in GearBases.cs.

    // ---- Fulmenite (Heaven, tier 1)
    public class FulmenitePickaxe : OrePickaxe { public override int OreIndex => 0; }
    public class FulmeniteAxe : OreAxe { public override int OreIndex => 0; }
    public class FulmeniteHammer : OreHammer { public override int OreIndex => 0; }
    public class FulmeniteSword : OreSword { public override int OreIndex => 0; }
    public class FulmeniteBow : OreBow { public override int OreIndex => 0; }
    public class FulmeniteStaff : OreStaff { public override int OreIndex => 0; protected override int BoltType => ModContent.ProjectileType<FulmeniteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class FulmeniteHelmet : OreHelmet { public override int OreIndex => 0; }
    [AutoloadEquip(EquipType.Body)] public class FulmeniteBreastplate : OreBreastplate { public override int OreIndex => 0; }
    [AutoloadEquip(EquipType.Legs)] public class FulmeniteLeggings : OreLeggings { public override int OreIndex => 0; }

    // ---- Aquavite (Heaven, tier 2)
    public class AquavitePickaxe : OrePickaxe { public override int OreIndex => 1; }
    public class AquaviteAxe : OreAxe { public override int OreIndex => 1; }
    public class AquaviteHammer : OreHammer { public override int OreIndex => 1; }
    public class AquaviteSword : OreSword { public override int OreIndex => 1; }
    public class AquaviteBow : OreBow { public override int OreIndex => 1; }
    public class AquaviteStaff : OreStaff { public override int OreIndex => 1; protected override int BoltType => ModContent.ProjectileType<AquaviteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class AquaviteHelmet : OreHelmet { public override int OreIndex => 1; }
    [AutoloadEquip(EquipType.Body)] public class AquaviteBreastplate : OreBreastplate { public override int OreIndex => 1; }
    [AutoloadEquip(EquipType.Legs)] public class AquaviteLeggings : OreLeggings { public override int OreIndex => 1; }

    // ---- Agapite (Heaven, tier 3)
    public class AgapitePickaxe : OrePickaxe { public override int OreIndex => 2; }
    public class AgapiteAxe : OreAxe { public override int OreIndex => 2; }
    public class AgapiteHammer : OreHammer { public override int OreIndex => 2; }
    public class AgapiteSword : OreSword { public override int OreIndex => 2; }
    public class AgapiteBow : OreBow { public override int OreIndex => 2; }
    public class AgapiteStaff : OreStaff { public override int OreIndex => 2; protected override int BoltType => ModContent.ProjectileType<AgapiteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class AgapiteHelmet : OreHelmet { public override int OreIndex => 2; }
    [AutoloadEquip(EquipType.Body)] public class AgapiteBreastplate : OreBreastplate { public override int OreIndex => 2; }
    [AutoloadEquip(EquipType.Legs)] public class AgapiteLeggings : OreLeggings { public override int OreIndex => 2; }

    // ---- Sophite (Heaven, tier 4)
    public class SophitePickaxe : OrePickaxe { public override int OreIndex => 3; }
    public class SophiteAxe : OreAxe { public override int OreIndex => 3; }
    public class SophiteHammer : OreHammer { public override int OreIndex => 3; }
    public class SophiteSword : OreSword { public override int OreIndex => 3; }
    public class SophiteBow : OreBow { public override int OreIndex => 3; }
    public class SophiteStaff : OreStaff { public override int OreIndex => 3; protected override int BoltType => ModContent.ProjectileType<SophiteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class SophiteHelmet : OreHelmet { public override int OreIndex => 3; }
    [AutoloadEquip(EquipType.Body)] public class SophiteBreastplate : OreBreastplate { public override int OreIndex => 3; }
    [AutoloadEquip(EquipType.Legs)] public class SophiteLeggings : OreLeggings { public override int OreIndex => 3; }

    // ---- Elpidite (Heaven, tier 5)
    public class ElpiditePickaxe : OrePickaxe { public override int OreIndex => 4; }
    public class ElpiditeAxe : OreAxe { public override int OreIndex => 4; }
    public class ElpiditeHammer : OreHammer { public override int OreIndex => 4; }
    public class ElpiditeSword : OreSword { public override int OreIndex => 4; }
    public class ElpiditeBow : OreBow { public override int OreIndex => 4; }
    public class ElpiditeStaff : OreStaff { public override int OreIndex => 4; protected override int BoltType => ModContent.ProjectileType<ElpiditeBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class ElpiditeHelmet : OreHelmet { public override int OreIndex => 4; }
    [AutoloadEquip(EquipType.Body)] public class ElpiditeBreastplate : OreBreastplate { public override int OreIndex => 4; }
    [AutoloadEquip(EquipType.Legs)] public class ElpiditeLeggings : OreLeggings { public override int OreIndex => 4; }

    // ---- Irite (Hell, tier 1)
    public class IritePickaxe : OrePickaxe { public override int OreIndex => 5; }
    public class IriteAxe : OreAxe { public override int OreIndex => 5; }
    public class IriteHammer : OreHammer { public override int OreIndex => 5; }
    public class IriteSword : OreSword { public override int OreIndex => 5; }
    public class IriteBow : OreBow { public override int OreIndex => 5; }
    public class IriteStaff : OreStaff { public override int OreIndex => 5; protected override int BoltType => ModContent.ProjectileType<IriteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class IriteHelmet : OreHelmet { public override int OreIndex => 5; }
    [AutoloadEquip(EquipType.Body)] public class IriteBreastplate : OreBreastplate { public override int OreIndex => 5; }
    [AutoloadEquip(EquipType.Legs)] public class IriteLeggings : OreLeggings { public override int OreIndex => 5; }

    // ---- Cindrite (Hell, tier 2)
    public class CindritePickaxe : OrePickaxe { public override int OreIndex => 6; }
    public class CindriteAxe : OreAxe { public override int OreIndex => 6; }
    public class CindriteHammer : OreHammer { public override int OreIndex => 6; }
    public class CindriteSword : OreSword { public override int OreIndex => 6; }
    public class CindriteBow : OreBow { public override int OreIndex => 6; }
    public class CindriteStaff : OreStaff { public override int OreIndex => 6; protected override int BoltType => ModContent.ProjectileType<CindriteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class CindriteHelmet : OreHelmet { public override int OreIndex => 6; }
    [AutoloadEquip(EquipType.Body)] public class CindriteBreastplate : OreBreastplate { public override int OreIndex => 6; }
    [AutoloadEquip(EquipType.Legs)] public class CindriteLeggings : OreLeggings { public override int OreIndex => 6; }

    // ---- Malicite (Hell, tier 3)
    public class MalicitePickaxe : OrePickaxe { public override int OreIndex => 7; }
    public class MaliciteAxe : OreAxe { public override int OreIndex => 7; }
    public class MaliciteHammer : OreHammer { public override int OreIndex => 7; }
    public class MaliciteSword : OreSword { public override int OreIndex => 7; }
    public class MaliciteBow : OreBow { public override int OreIndex => 7; }
    public class MaliciteStaff : OreStaff { public override int OreIndex => 7; protected override int BoltType => ModContent.ProjectileType<MaliciteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class MaliciteHelmet : OreHelmet { public override int OreIndex => 7; }
    [AutoloadEquip(EquipType.Body)] public class MaliciteBreastplate : OreBreastplate { public override int OreIndex => 7; }
    [AutoloadEquip(EquipType.Legs)] public class MaliciteLeggings : OreLeggings { public override int OreIndex => 7; }

    // ---- Delirite (Hell, tier 4)
    public class DeliritePickaxe : OrePickaxe { public override int OreIndex => 8; }
    public class DeliriteAxe : OreAxe { public override int OreIndex => 8; }
    public class DeliriteHammer : OreHammer { public override int OreIndex => 8; }
    public class DeliriteSword : OreSword { public override int OreIndex => 8; }
    public class DeliriteBow : OreBow { public override int OreIndex => 8; }
    public class DeliriteStaff : OreStaff { public override int OreIndex => 8; protected override int BoltType => ModContent.ProjectileType<DeliriteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class DeliriteHelmet : OreHelmet { public override int OreIndex => 8; }
    [AutoloadEquip(EquipType.Body)] public class DeliriteBreastplate : OreBreastplate { public override int OreIndex => 8; }
    [AutoloadEquip(EquipType.Legs)] public class DeliriteLeggings : OreLeggings { public override int OreIndex => 8; }

    // ---- Gloomite (Hell, tier 5)
    public class GloomitePickaxe : OrePickaxe { public override int OreIndex => 9; }
    public class GloomiteAxe : OreAxe { public override int OreIndex => 9; }
    public class GloomiteHammer : OreHammer { public override int OreIndex => 9; }
    public class GloomiteSword : OreSword { public override int OreIndex => 9; }
    public class GloomiteBow : OreBow { public override int OreIndex => 9; }
    public class GloomiteStaff : OreStaff { public override int OreIndex => 9; protected override int BoltType => ModContent.ProjectileType<GloomiteBolt>(); }
    [AutoloadEquip(EquipType.Head)] public class GloomiteHelmet : OreHelmet { public override int OreIndex => 9; }
    [AutoloadEquip(EquipType.Body)] public class GloomiteBreastplate : OreBreastplate { public override int OreIndex => 9; }
    [AutoloadEquip(EquipType.Legs)] public class GloomiteLeggings : OreLeggings { public override int OreIndex => 9; }
}
