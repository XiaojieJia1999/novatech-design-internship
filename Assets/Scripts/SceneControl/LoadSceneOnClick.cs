using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 挂在按钮上，点击后跳转到指定场景。
/// 在 Inspector 中将此脚本的 LoadScene() 绑定到按钮的 onClick 事件。
/// </summary>
public class LoadSceneOnClick : MonoBehaviour
{
    [Tooltip("要加载的场景名称（需已添加到 Build Settings）")]
    public string sceneName;

    public void LoadScene()
    {
        SceneManager.LoadScene(sceneName);
    }
}
