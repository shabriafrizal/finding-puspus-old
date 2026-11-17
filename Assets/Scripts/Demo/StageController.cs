using UnityEngine;

/// <summary>
/// Watches the dummies in the test arena and opens the upgrade screen when the
/// last one dies. Hook your real wave/stage manager into the same call.
/// </summary>
public class StageController : MonoBehaviour
{
    [SerializeField] private StageUpgradeUI upgradeUI;
    [SerializeField] private TrainingDummy[] dummies;

    private int aliveCount;

    private void Start()
    {
        if (upgradeUI == null)
            upgradeUI = FindAnyObjectByType<StageUpgradeUI>();

        if (dummies == null || dummies.Length == 0)
            dummies = FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude);

        aliveCount = 0;

        foreach (TrainingDummy dummy in dummies)
        {
            if (dummy == null)
                continue;

            aliveCount++;
            dummy.Killed += HandleDummyKilled;
        }

        if (aliveCount == 0)
            Debug.LogWarning("StageController: no TrainingDummy objects found in the stage.");
    }

    private void OnDestroy()
    {
        if (dummies == null)
            return;

        foreach (TrainingDummy dummy in dummies)
        {
            if (dummy != null)
                dummy.Killed -= HandleDummyKilled;
        }
    }

    /// <summary>For the test button: show the upgrade screen immediately.</summary>
    public void ForceWinStage()
    {
        if (upgradeUI != null)
            upgradeUI.OpenUpgradeScreen();
    }

    private void HandleDummyKilled(TrainingDummy dummy)
    {
        aliveCount--;

        if (aliveCount <= 0 && upgradeUI != null)
            upgradeUI.OpenUpgradeScreen();
    }
}
