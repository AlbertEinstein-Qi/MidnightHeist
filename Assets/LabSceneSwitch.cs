using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LabSceneSwitch : MonoBehaviour
{
    const string Game = "MidnightHeist";
    const string Lab = "NightGallery";
    string target;
    string hint;
    float hideAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || (scene.name != Game && scene.name != Lab)) return;
        bool inGame = scene.name == Game;
        string next = inGame ? Lab : Game;
        if (!Application.CanStreamedLevelBeLoaded(next)) return;
        var menu = new GameObject("Lab Scene Switch").AddComponent<LabSceneSwitch>();
        menu.target = next;
        menu.hint = inGame ? "F9   基础实验 · 画廊行为树" : "F9   返回扩展游戏";
        menu.hideAt = Time.unscaledTime + 8f;
    }

    void LateUpdate()
    {
        if (!Input.GetKeyDown(KeyCode.F9)) return;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(target);
    }

    void OnGUI()
    {
        if (Time.unscaledTime >= hideAt) return;
        GUI.depth = -10000;
        GUI.Box(new Rect((Screen.width - 220) / 2f, Screen.height - 34, 220, 26), hint);
    }
}
