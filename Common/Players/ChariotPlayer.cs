using Terraria.ModLoader;

namespace ScriptureMod.Common.Players
{
    /// <summary>The hover of the Wing of the Fallen Chariot.</summary>
    public class ChariotPlayer : ModPlayer
    {
        public bool CanHover;

        public override void ResetEffects() => CanHover = false;

        public override void PreUpdateMovement()
        {
            // the wings only use up wingTime in the air, so the hover ends when it runs out
            if (CanHover && Player.controlDown && Player.controlJump && Player.wingTime > 0f && Player.velocity.Y != 0f)
                Player.velocity.Y = 0.00001f;     // not quite zero, so the game still counts it as flying
        }
    }
}
