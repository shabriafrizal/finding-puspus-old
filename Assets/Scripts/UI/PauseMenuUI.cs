using UnityEngine;

/// <summary>
/// Pause-panel state. Buttons and the restart confirmation are authored in
/// Assets/Prefabs/UI/PausePanel.prefab; this only resets the sub-screens when
/// the panel opens and toggles the confirm dialog.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject confirmPanel;
    [SerializeField] private OptionsUI optionsUI;

    private void OnEnable()
    {
        if (confirmPanel != null)
            confirmPanel.SetActive(false);

        if (optionsUI != null)
            optionsUI.Hide();
    }

    public void ShowRestartConfirm()
    {
        if (confirmPanel != null)
            confirmPanel.SetActive(true);
    }

    public void CancelRestart()
    {
        if (confirmPanel != null)
            confirmPanel.SetActive(false);
    }
}
