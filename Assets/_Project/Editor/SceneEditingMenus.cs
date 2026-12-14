using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyesOnTheLight.EditorTools
{
    public static class SceneEditingMenus
    {
        [MenuItem("Eyes on the Light/장면 열기/S0 호숫가와 타이틀")]
        static void S0() => Open(0);
        [MenuItem("Eyes on the Light/장면 열기/S1 폭풍 속 배")]
        static void S1() => Open(1);
        [MenuItem("Eyes on the Light/장면 열기/S2 물 위 걷기")]
        static void S2() => Open(2);
        [MenuItem("Eyes on the Light/장면 열기/S3 예수님에게 도착")]
        static void S3() => Open(3);

        static void Open(int index)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(SceneBuilder.ScenePaths[index]);
        }
    }
}
