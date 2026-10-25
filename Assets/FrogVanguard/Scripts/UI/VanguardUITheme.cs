using UnityEngine;

namespace EmeraldFalls
{
    /// <summary>Original illustrated jungle UI. Values remain live Unity UI text and geometry.</summary>
    [CreateAssetMenu(menuName="Frog Vanguard/Illustrated UI Theme")]
    public sealed class VanguardUITheme : ScriptableObject
    {
        public Sprite background,title;
        public Sprite buttonNormal,buttonHover,buttonPressed,buttonSelected,buttonDisabled;
        public Sprite mainPanel,pausePanel,settingsPanel,controlsPanel,confirmPanel,victoryPanel,defeatPanel,tooltipPanel,notificationPanel;
        public Sprite healthContainer,heartFull,heartDamaged,heartEmpty;
        public Sprite energyFrame,energyFill,energyReadyOrnament;
        public Sprite coin,currencyBacking,coinCounterBacking,crystalCounterBacking,crystal;
        public Sprite abilityFrame,dash,grapple,doubleJump,teleport,slam,shapeshift,cooldownOverlay,keyPrompt,bossFrame,bossFill;
        public Font displayFont,bodyFont;
    }
}
