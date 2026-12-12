using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>The title's palette is independent of the shared story UI.</summary>
    public static class IdyllicTitleStyle
    {
        public static readonly Color Ivory = new Color32(255, 248, 230, 209); // 82% opacity
        public static readonly Color Border = new Color32(94, 140, 58, 255); // #5E8C3A
        public static readonly Color InnerHighlight = new Color32(255, 255, 240, 115);
        public static readonly Color Forest = new Color32(47, 90, 42, 255); // #2F5A2A
        public static readonly Color Moss = new Color32(79, 91, 58, 255); // #4F5B3A
        public static readonly Color Hint = new Color32(70, 88, 64, 255); // #465840
        public static readonly Color TitleGlow = new Color32(242, 196, 90, 90);
        // Deeper than #6BA34A so white labels meet 4.5:1 in every interactive state.
        public static readonly Color Chosen = new Color32(76, 119, 53, 255); // #4C7735
        public static readonly Color ChosenHover = new Color32(85, 127, 61, 255);
        public static readonly Color ChosenFocus = new Color32(69, 111, 63, 255);
        public static readonly Color ChosenPressed = new Color32(57, 94, 39, 255);
        public static readonly Color SelectionOutline = new Color32(167, 198, 132, 200);
        public static readonly Color Unchosen = new Color32(255, 252, 240, 153); // 60% opacity
        public static readonly Color UnchosenHover = new Color32(231, 241, 210, 240);
        public static readonly Color UnchosenFocus = new Color32(239, 235, 205, 245);
        public static readonly Color UnchosenPressed = new Color32(219, 232, 195, 255);
        public static readonly Color SunGold = new Color32(242, 196, 90, 255); // #F2C45A
        public static readonly Color SunHover = new Color32(255, 215, 120, 255);
        public static readonly Color SunFocus = new Color32(247, 207, 108, 255);
        public static readonly Color SunPressed = new Color32(198, 204, 120, 255); // #C6CC78, a darker leaf-gold
        public static readonly Color Disabled = new Color32(227, 231, 210, 255);
        public static readonly Color ButtonShadow = new Color32(47, 70, 33, 45);
        public static readonly Color StartShadow = new Color32(80, 98, 43, 65);
        public static readonly Color Leaf = new Color32(107, 163, 74, 230);
        public static readonly Color LightLeaf = new Color32(153, 184, 98, 220);
        public static readonly Color Blossom = new Color32(219, 151, 168, 230);
    }
}
