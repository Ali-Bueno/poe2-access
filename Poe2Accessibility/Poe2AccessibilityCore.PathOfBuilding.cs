namespace Poe2Accessibility
{
    using System;
    using Poe2Accessibility.Services;

    /// <summary>Path of Building's wiring in <see cref="Poe2AccessibilityCore"/> (docs/controls.md, Path of Building).</summary>
    public sealed partial class Poe2AccessibilityCore
    {
        private PathOfBuildingService? pathOfBuilding;

        private void CreatePathOfBuilding(PlayerSkills skills)
        {
            if (this.semantics == null || this.commands == null)
            {
                return;
            }

            this.semantics.SkillLevels = skills.Levels;
            this.pathOfBuilding = new PathOfBuildingService(new PoBRunner(this.DllDirectory, this.log!), this.output, this.semantics, () => this.Settings, () => this.settingsStore?.Save(this.Settings), this.log!)
            {
                Area = () => (this.gameState?.CurrentAreaId ?? string.Empty, this.gameState?.IsHideout == true,
                    GameReader.Core.States.InGameStateObject.CurrentAreaInstance.CurrentAreaLevel),
                UserAgent = $"Poe2Access/{typeof(Poe2AccessibilityCore).Assembly.GetName().Version}",
            };
            this.commands.MenuActions = new MenuActionsRouter(this.commands.MenuActions, this.pathOfBuilding);
            this.commands.PathOfBuilding = this.pathOfBuilding.OnFocused;
        }
    }
}
