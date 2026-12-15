using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using ScriptureMod.Common.Systems;

namespace ScriptureMod.Content.Tiles
{
    /// <summary>Large one-off furniture: Heaven's altar and the shrine in the Devil's Sanctum.</summary>
    public abstract class SacredFurniture : ModTile
    {
        public abstract int Width { get; }
        public abstract int Height { get; }
        protected abstract Color MapColor { get; }
        protected abstract Vector3 Glow { get; }

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLavaDeath[Type] = false;
            Main.tileLighted[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3);
            TileObjectData.newTile.Width = Width;
            TileObjectData.newTile.Height = Height;
            var heights = new int[Height];
            for (int i = 0; i < Height; i++) heights[i] = 16;
            TileObjectData.newTile.CoordinateHeights = heights;
            TileObjectData.newTile.Origin = new Point16(Width / 2, Height - 1);
            TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile, Width, 0);
            TileObjectData.newTile.LavaDeath = false;
            TileObjectData.addTile(Type);
            AddMapEntry(MapColor);
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
        {
            r = Glow.X; g = Glow.Y; b = Glow.Z;
        }

        public override bool CanKillTile(int i, int j, ref bool blockDamaged) => !ScriptureWorldSystem.CitiesUnbreakable;
        public override bool CanExplode(int i, int j) => !ScriptureWorldSystem.CitiesUnbreakable;

        /// <summary>World generation: stamps the whole object with its top left corner at (x, y).</summary>
        public static void Stamp<T>(int x, int y) where T : SacredFurniture
        {
            T piece = ModContent.GetInstance<T>();
            for (int i = 0; i < piece.Width; i++)
                for (int j = 0; j < piece.Height; j++)
                {
                    Tile t = Main.tile[x + i, y + j];
                    t.HasTile = true;
                    t.TileType = piece.Type;
                    t.TileFrameX = (short)(i * 18);
                    t.TileFrameY = (short)(j * 18);
                    t.Slope = SlopeType.Solid;
                    t.IsHalfBlock = false;
                    t.LiquidAmount = 0;
                }
        }
    }

    public class HeavenAltar : SacredFurniture
    {
        public override int Width => 5;
        public override int Height => 3;
        protected override Color MapColor => new(255, 225, 120);
        protected override Vector3 Glow => new(0.8f, 0.75f, 0.55f);
    }

    public class HellShrine : SacredFurniture
    {
        public override int Width => 5;
        public override int Height => 4;
        protected override Color MapColor => new(170, 30, 30);
        protected override Vector3 Glow => new(0.7f, 0.25f, 0.08f);
    }
}
