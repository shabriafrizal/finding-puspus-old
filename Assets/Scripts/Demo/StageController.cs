using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level flow: watches every target in the scene, opens the reward screen when
/// the last one dies, then unlocks the exit trigger. Targets are found once at
/// Start and report their own death, so there is no per-frame scene scan.
/// </summary>
public class StageController : MonoBehaviour
{
    [SerializeField] private StageUpgradeUI upgradeUI;
    [SerializeField] private GoalZone exitZone;

    private readonly List<EnemyBase> enemies = new List<EnemyBase>();
    private readonly List<TrainingDummy> dummies = new List<TrainingDummy>();

    private int aliveCount;
    private bool cleared;

    /// <summary>
    /// Final-boss levels end through their own victory screen, so they turn the
    /// upgrade draft off and leave the exit to that flow.
    /// </summary>
    public bool RewardOnClear { get; set; } = true;

    private void Start()
    {
        if (upgradeUI == null)
            upgradeUI = FindAnyObjectByType<StageUpgradeUI>();

        // The exit stays disabled so the player has to take the reward first.
        if (exitZone == null)
            exitZone = FindAnyObjectByType<GoalZone>(FindObjectsInactive.Include);

        if (exitZone != null)
            exitZone.gameObject.SetActive(false);

        if (upgradeUI != null)
            upgradeUI.OnUpgradeApplied += HandleUpgradeApplied;

        // One scan per level; every target then reports its own death.
        // shortcut: runtime-spawned targets are not counted, add a Register() call
        // when a wave spawner exists.
        foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (enemy == null)
                continue;

            enemies.Add(enemy);
            enemy.Died += HandleEnemyDied;
            aliveCount++;
        }

        foreach (TrainingDummy dummy in FindObjectsByType<TrainingDummy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (dummy == null)
                continue;

            dummies.Add(dummy);
            dummy.Killed += HandleDummyKilled;
            aliveCount++;
        }

        if (aliveCount == 0)
            Debug.LogWarning("StageController: no EnemyBase or TrainingDummy targets found in the stage.");
    }

    private void OnDestroy()
    {
        foreach (EnemyBase enemy in enemies)
        {
            if (enemy != null)
                enemy.Died -= HandleEnemyDied;
        }

        foreach (TrainingDummy dummy in dummies)
        {
            if (dummy != null)
                dummy.Killed -= HandleDummyKilled;
        }

        if (upgradeUI != null)
            upgradeUI.OnUpgradeApplied -= HandleUpgradeApplied;
    }

    /// <summary>For the test button: show the upgrade screen immediately.</summary>
    public void ForceWinStage()
    {
        OpenReward();
    }

    private void HandleEnemyDied(EnemyBase enemy)
    {
        HandleTargetKilled();
    }

    private void HandleDummyKilled(TrainingDummy dummy)
    {
        HandleTargetKilled();
    }

    private void HandleTargetKilled()
    {
        aliveCount--;

        if (aliveCount <= 0)
            OpenReward();
    }

    private void OpenReward()
    {
        if (cleared)
            return;

        cleared = true;

        if (RewardOnClear && upgradeUI != null)
            upgradeUI.OpenUpgradeScreen();
        else
            UnlockExit();
    }

    private void HandleUpgradeApplied(UpgradeData upgrade)
    {
        UnlockExit();
    }

    private void UnlockExit()
    {
        if (exitZone != null)
            exitZone.gameObject.SetActive(true);
    }
}
