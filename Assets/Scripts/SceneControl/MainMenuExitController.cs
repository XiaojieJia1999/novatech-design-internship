using UnityEngine;

public class MainMenuExitController : MonoBehaviour
{
    [SerializeField] private GameObject confirmPanel;

    private void Awake()
    {
        if (confirmPanel == null)
        {
            var found = transform.Find("ExitConfirmPanel");
            if (found != null)
            {
                confirmPanel = found.gameObject;
            }
        }

        if (confirmPanel != null)
        {
            confirmPanel.SetActive(false);
        }
    }

    public void ShowExitConfirm()
    {
        if (confirmPanel != null)
        {
            // Always render the dialog above other UI elements.
            confirmPanel.transform.SetAsLastSibling();
            confirmPanel.SetActive(true);
        }
    }

    public void CancelExit()
    {
        if (confirmPanel != null)
        {
            confirmPanel.SetActive(false);
        }
    }

    public void ConfirmExit()
    {
        GameSaveService.SaveCurrentGame();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
