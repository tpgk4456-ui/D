using UnityEngine;

namespace EyesOnTheLight.Flow
{
    /// <summary>Direct package texture references for both scene generation and runtime Configure.</summary>
    public sealed class IdyllicTitleArtwork : ScriptableObject
    {
        [SerializeField] private Texture2D leafOne = null;
        [SerializeField] private Texture2D leafTwo = null;
        [SerializeField] private Texture2D leafThree = null;
        [SerializeField] private Texture2D blossom = null;
        public Texture2D LeafOne => leafOne;
        public Texture2D LeafTwo => leafTwo;
        public Texture2D LeafThree => leafThree;
        public Texture2D Blossom => blossom;
    }
}
