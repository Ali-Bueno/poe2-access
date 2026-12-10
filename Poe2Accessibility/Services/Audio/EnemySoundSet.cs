namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The enemy sounds the player chose: recorded footsteps that grow louder as the enemy nears, or the mod's first growl (docs/enemy-sounds.md).</summary>
    public static class EnemySoundSet
    {
        public const string Growl = "growl";
        public const string Steps = "steps";

        /// <summary>The footsteps' folder under the plugin's <c>assets/</c>, a file per <see cref="CueSynth.LayerSound"/> key.</summary>
        public const string Folder = "footsteps";

        /// <summary>The boss's gong rings 1.2 s: beside the player, where pulses come every 150 ms, it would be a drone.</summary>
        public const float MaxSeconds = 0.35f;

        /// <summary>How loud a footstep is at the far end of its range, as in No Rest for the Wicked's mod.</summary>
        private const float FarGain = 0.15f;

        /// <summary>Sets in menu order, the default first.</summary>
        public static readonly string[] Sets = { Steps, Growl };

        /// <summary>1 with the bodies touching, 0 at the screen's side edge: the same distance counts the same on every side.</summary>
        public static float Nearness(float gapWorld) => 1f - Math.Clamp(gapWorld / CameraView.SideEdgeWorld, 0f, 1f);

        public static float Gain(float nearness) => FarGain + ((1f - FarGain) * Math.Clamp(nearness, 0f, 1f));
    }
}
