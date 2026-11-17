using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Async scene loading with a screen fade. Lives on [SYSTEMS] so it survives
/// every scene change. The fade canvas is a child of the prefab and is drawn
/// above scene UI.
/// </summary>
public class SceneLoader : Singleton<SceneLoader>
{
    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float fadeDuration = 0.35f;
    [SerializeField] private float holdBlackDuration = 0.1f;
    [SerializeField] private bool fadeInOnStart = true;

    public bool IsTransitioning { get; private set; }

    private Coroutine initialFade;
    private string pendingSceneName;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetInstance();
    }

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.interactable = false;
            fadeCanvasGroup.blocksRaycasts = fadeInOnStart;
            fadeCanvasGroup.alpha = fadeInOnStart ? 1f : 0f;
        }
    }

    private void Start()
    {
        if (Instance != this)
            return;

        if (fadeCanvasGroup != null)
        {
            if (fadeInOnStart)
            {
                initialFade = StartCoroutine(FadeTo(0f, () => SetFadeBlocking(false)));
            }
            else
            {
                fadeCanvasGroup.alpha = 0f;
                SetFadeBlocking(false);
            }
        }
    }

    public void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("SceneLoader: scene name is empty.");
            return;
        }

        // A load requested during the fade-out/load/fade-in of another scene
        // must not be silently dropped. Keep the latest request and start it
        // as soon as the current transition ends.
        if (IsTransitioning)
        {
            pendingSceneName = sceneName;
            return;
        }

        if (initialFade != null)
        {
            StopCoroutine(initialFade);
            initialFade = null;
        }

        StartCoroutine(TransitionRoutine(sceneName));
    }

    public void ReloadCurrentScene()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        IsTransitioning = true;
        Time.timeScale = 1f;

        if (fadeCanvasGroup != null)
        {
            SetFadeBlocking(true);
            yield return FadeTo(1f);
        }

        AsyncOperation operation = null;
        try
        {
            operation = SceneManager.LoadSceneAsync(sceneName);
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"SceneLoader: could not load '{sceneName}'. {exception.Message}");
        }

        if (operation == null)
        {
            if (fadeCanvasGroup != null)
            {
                yield return FadeTo(0f);
                SetFadeBlocking(false);
            }

            CompleteTransition();
            yield break;
        }

        while (!operation.isDone)
            yield return null;

        if (holdBlackDuration > 0f)
            yield return new WaitForSecondsRealtime(holdBlackDuration);

        if (fadeCanvasGroup != null)
        {
            yield return FadeTo(0f);
            SetFadeBlocking(false);
        }

        CompleteTransition();
    }

    private void CompleteTransition()
    {
        IsTransitioning = false;

        if (string.IsNullOrEmpty(pendingSceneName))
            return;

        string nextScene = pendingSceneName;
        pendingSceneName = null;
        LoadScene(nextScene);
    }

    private IEnumerator FadeTo(float targetAlpha, System.Action onComplete = null)
    {
        if (fadeCanvasGroup == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        float startAlpha = fadeCanvasGroup.alpha;

        if (fadeDuration <= 0f)
        {
            fadeCanvasGroup.alpha = targetAlpha;
        }
        else
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            fadeCanvasGroup.alpha = targetAlpha;
        }

        onComplete?.Invoke();
    }

    private void SetFadeBlocking(bool blocking)
    {
        if (fadeCanvasGroup == null)
            return;

        fadeCanvasGroup.blocksRaycasts = blocking;
        fadeCanvasGroup.interactable = false;
    }
}
