using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class showPageOpen : MonoBehaviour
{
    [Header("Pages (root GameObjects of each page)")]
    public GameObject[] pages;

    [Header("Animation Settings")]
    public float fadeDuration = 0.8f;
    public AnimationCurve fadeCurve = null;
    public bool useUnscaledTime = true;

    [Header("Stability")]
    [Tooltip("Temporarily disable LayoutGroups & ContentSizeFitters while crossfading to avoid jitter/rebuilds.")]
    public bool freezeLayoutDuringFade = true;

    [Header("Video Settings")]
    [Tooltip("Wait for video to prepare before playing")]
    public bool prepareVideosBeforePlaying = true;
    public float videoPrepareTimeout = 5f;

    [Header("Auto Page Flow")]
    public float firstPageDelay = 5f;
    public float nextPageDelay = 4f;
    public bool autoStartPageFlow = true;

    private int currentPage = 0;
    private bool isSwitching = false;
    private CanvasGroup[] canvasGroups;
    private VideoPlayer[] allVideoPlayers;

    public static showPageOpen Instance;

    void Awake()
    {
        if (fadeCurve == null || fadeCurve.keys.Length == 0)
            fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        if (Instance == null)
        {
            Instance = this;
        }
    }

    void Start()
    {
        InitializeCanvasGroups();
        CacheAllVideoPlayers();

        if (autoStartPageFlow)
            StartCoroutine(AutoPageFlowRoutine());
        else
            ShowPageImmediate(currentPage);
    }

    void InitializeCanvasGroups()
    {
        if (pages == null || pages.Length == 0) return;

        canvasGroups = new CanvasGroup[pages.Length];

        for (int i = 0; i < pages.Length; i++)
        {
            var page = pages[i];
            if (!page) continue;

            var cg = page.GetComponent<CanvasGroup>();
            if (!cg) cg = page.AddComponent<CanvasGroup>();

            canvasGroups[i] = cg;

            page.SetActive(false);
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }
    }

    private void CacheAllVideoPlayers()
    {
        var videoList = new System.Collections.Generic.List<VideoPlayer>();

        foreach (var page in pages)
        {
            if (page)
            {
                var videos = page.GetComponentsInChildren<VideoPlayer>(true);
                videoList.AddRange(videos);
            }
        }

        allVideoPlayers = videoList.ToArray();
        Debug.Log($"Cached {allVideoPlayers.Length} VideoPlayers");
    }

    private IEnumerator AutoPageFlowRoutine()
    {
        isSwitching = true;

        // Hide all pages at start
        HideAllPages();

        // After 5 seconds show Page 0
        yield return WaitTime(firstPageDelay);
        yield return StartCoroutine(ShowPageFirstTime(0));

        // After 4 seconds show Page 1
        yield return WaitTime(nextPageDelay);
        yield return StartCoroutine(SmoothCrossfade(1));

        // After 4 seconds show Page 2
        yield return WaitTime(nextPageDelay);
        

        if (SmoothSceneTransition.Instance != null)
        {
            SmoothSceneTransition.Instance.FadeToNextLevel();
        }
        else
        {
            Debug.LogError("SmoothSceneTransition Instance missing!");
        }

        isSwitching = false;
    }

    private IEnumerator ShowPageFirstTime(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= pages.Length) yield break;

        currentPage = pageIndex;

        GameObject page = pages[pageIndex];
        CanvasGroup cg = canvasGroups[pageIndex];

        page.SetActive(true);
        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

        StopAllVideosGlobally();

        float t = 0f;
        float dur = Mathf.Max(0.0001f, fadeDuration);

        while (t < 1f)
        {
            t += (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) / dur;

            float e = fadeCurve.Evaluate(Mathf.Clamp01(t));
            cg.alpha = e;

            yield return null;
        }

        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;

        yield return StartCoroutine(PlayAllVideosWithPrepare(page));

        Debug.Log($"✓ First Page {pageIndex} activated");
    }

    public void ShowPage(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= pages.Length) return;
        if (isSwitching || pageIndex == currentPage) return;

        StartCoroutine(SmoothCrossfade(pageIndex));
    }

    private IEnumerator SmoothCrossfade(int newPageIndex)
    {
        isSwitching = true;

        int oldPageIndex = currentPage;

        GameObject oldPage = pages[oldPageIndex];
        GameObject newPage = pages[newPageIndex];

        CanvasGroup oldCg = canvasGroups[oldPageIndex];
        CanvasGroup newCg = canvasGroups[newPageIndex];

        newPage.SetActive(true);
        newCg.alpha = 0f;
        newCg.interactable = false;
        newCg.blocksRaycasts = false;

        Behaviour[] disabledLayoutsOld = null;
        Behaviour[] disabledLayoutsNew = null;

        if (freezeLayoutDuringFade)
        {
            disabledLayoutsOld = ToggleLayouts(oldPage, false);
            disabledLayoutsNew = ToggleLayouts(newPage, false);
        }

        yield return new WaitForEndOfFrame();

        StopAllVideosGlobally();
        yield return WaitTime(0.05f);

        float t = 0f;
        float dur = Mathf.Max(0.0001f, fadeDuration);

        while (t < 1f)
        {
            t += (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) / dur;

            float e = fadeCurve.Evaluate(Mathf.Clamp01(t));

            oldCg.alpha = 1f - e;
            newCg.alpha = e;

            yield return null;
        }

        oldCg.alpha = 0f;
        newCg.alpha = 1f;

        oldCg.interactable = false;
        oldCg.blocksRaycasts = false;

        newCg.interactable = true;
        newCg.blocksRaycasts = true;

        oldPage.SetActive(false);

        yield return StartCoroutine(PlayAllVideosWithPrepare(newPage));

        if (freezeLayoutDuringFade)
        {
            ToggleLayouts(oldPage, true, disabledLayoutsOld);
            ToggleLayouts(newPage, true, disabledLayoutsNew);
        }

        currentPage = newPageIndex;
        isSwitching = false;

        Debug.Log($"✓ Switched to Page {newPageIndex}");
    }

    private void ShowPageImmediate(int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= pages.Length) return;

        StopAllVideosGlobally();

        for (int i = 0; i < pages.Length; i++)
        {
            bool show = i == pageIndex;

            pages[i].SetActive(show);

            CanvasGroup cg = canvasGroups[i];

            cg.alpha = show ? 1f : 0f;
            cg.interactable = show;
            cg.blocksRaycasts = show;

            if (show)
            {
                var videos = pages[i].GetComponentsInChildren<VideoPlayer>(true);
                foreach (var vp in videos)
                {
                    if (vp)
                    {
                        vp.Stop();
                        vp.Play();
                    }
                }
            }
        }

        currentPage = pageIndex;
    }

    private void HideAllPages()
    {
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null) continue;

            pages[i].SetActive(false);

            if (canvasGroups[i] != null)
            {
                canvasGroups[i].alpha = 0f;
                canvasGroups[i].interactable = false;
                canvasGroups[i].blocksRaycasts = false;
            }
        }
    }

    public void NextPage()
    {
        int next = (currentPage + 1) % pages.Length;
        ShowPage(next);
    }

    public void PreviousPage()
    {
        int prev = (currentPage - 1 + pages.Length) % pages.Length;
        ShowPage(prev);
    }

    public int GetCurrentPage()
    {
        return currentPage;
    }

    public bool IsSwitching()
    {
        return isSwitching;
    }

    private IEnumerator WaitTime(float seconds)
    {
        if (useUnscaledTime)
            yield return new WaitForSecondsRealtime(seconds);
        else
            yield return new WaitForSeconds(seconds);
    }

    private void StopAllVideosGlobally()
    {
        if (allVideoPlayers == null) return;

        foreach (var vp in allVideoPlayers)
        {
            if (vp)
            {
                vp.Stop();
                Debug.Log($"⊗ Stopped video: {vp.clip?.name ?? "unknown"}");
            }
        }
    }

    private IEnumerator PlayAllVideosWithPrepare(GameObject root)
    {
        if (!root) yield break;

        var videos = root.GetComponentsInChildren<VideoPlayer>(true);

        foreach (var v in videos)
        {
            if (!v || !v.clip) continue;

            v.Stop();

            if (prepareVideosBeforePlaying)
            {
                v.Prepare();

                float waitTime = 0f;

                while (!v.isPrepared && waitTime < videoPrepareTimeout)
                {
                    yield return null;
                    waitTime += Time.deltaTime;
                }

                if (!v.isPrepared)
                {
                    Debug.LogWarning($"⚠ Video {v.clip.name} failed to prepare within {videoPrepareTimeout}s");
                }
            }

            v.Play();
            Debug.Log($"▶ Playing video: {v.clip.name}");
        }
    }

    private static Behaviour[] ToggleLayouts(GameObject root, bool enable, Behaviour[] toRestore = null)
    {
        if (root == null) return null;

        if (toRestore != null)
        {
            foreach (var b in toRestore)
            {
                if (b) b.enabled = enable;
            }

            return null;
        }

        var list = new System.Collections.Generic.List<Behaviour>();

        var groups = root.GetComponentsInChildren<LayoutGroup>(true);
        var fitters = root.GetComponentsInChildren<ContentSizeFitter>(true);

        foreach (var g in groups)
        {
            if (g.enabled)
            {
                list.Add(g);
                g.enabled = enable;
            }
        }

        foreach (var f in fitters)
        {
            if (f.enabled)
            {
                list.Add(f);
                f.enabled = enable;
            }
        }

        return list.ToArray();
    }
}