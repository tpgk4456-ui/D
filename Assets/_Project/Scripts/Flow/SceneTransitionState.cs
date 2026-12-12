namespace EyesOnTheLight.Flow
{
    /// <summary>Pure transition guard, acquired before starting any asynchronous work.</summary>
    public sealed class SceneTransitionState
    {
        public bool IsTransitioning { get; private set; }
        public string Destination { get; private set; }

        public bool TryBegin(string scene)
        {
            if (IsTransitioning || !SceneNames.IsValid(scene)) return false;
            Destination = scene;
            IsTransitioning = true;
            return true;
        }

        public void Complete()
        {
            Destination = null;
            IsTransitioning = false;
        }
    }
}
