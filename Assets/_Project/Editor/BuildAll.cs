using System;

namespace EyesOnTheLight.EditorTools
{
    public static class BuildAll
    {
        // Fail before XR configuration, sample imports or generated-asset writes.
        public static void Run() => throw new InvalidOperationException(
            "Scenes are editor-owned. BuildAll is disabled. Open the saved S0–S3 scenes in Unity and save with Ctrl+S.");
    }
}
