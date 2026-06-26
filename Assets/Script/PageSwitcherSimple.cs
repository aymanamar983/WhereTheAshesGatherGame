using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public class PageSwitcherSimple : MonoBehaviour
{
    public static PageSwitcherSimple Instance;

    [Header("Pages")]
    public GameObject[] pages;

    [Header("Start Settings")]
    public bool hideAllPagesAtStart = true;
    public int currentPage = -1;

    [Header("Animation Settings")]
    public float fadeDuration = 0.8f;
    public AnimationCurve fadeCurve = null;
    public bool useUnscaledTime = true;

    [Header("Stability")]
    public bool freezeLayoutDuringFade = true;

    [Header("Video Settings")]
    public bool prepareVideosBeforePlaying = true;
    public float videoPrepareTimeout = 5f;

    private bool isSwitching = false;
    private CanvasGroup[] canvasGroups;
    private VideoPlayer[] allVideoPlayers;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (fadeCurve == null || fadeCurve.keys.Length == 0)
        {
            fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        }
    }

    private void Start()
    {
        InitializeCanvasGroups();
        CacheAllVideoPlayers();

        if (hideAllPagesAtStart)
        {
            HideAllPages();
        }
        else
        {
            ShowPageImmediate(0);
        }
    }

    private void InitializeCanvasGroups()
    {
        if (pages == null || pages.Length == 0) return;

        canvasGroups = new CanvasGroup[pages.Length];

        for (int i = 0; i < pages.Length; i++)
        {
            GameObject page = pages[i];
            if (page == null) continue;

            page.SetActive(true);

            CanvasGroup cg = page.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = page.AddComponent<CanvasGroup>();
            }

            canvasGroups[i] = cg;
        }
    }

    private void HideAllPages()
    {
        StopAllVideosGlobally();

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null) continue;

            CanvasGroup cg = canvasGroups[i];

            if (cg != null)
            {
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }

            pages[i].SetActive(false);
        }

        currentPage = -1;
    }

    public void ShowPage(int pageIndex)
    {
        if (pages == null || pages.Length == 0) return;
        if (pageIndex < 0 || pageIndex >= pages.Length) return;
        if (isSwitching) return;

        // If no page is active, show directly with fade in
        if (currentPage == -1)
        {
            StartCoroutine(FadeInPage(pageIndex));
            return;
        }

        if (pageIndex == currentPage) return;

        StartCoroutine(SmoothCrossfade(pageIndex));
    }

    private IEnumerator FadeInPage(int pageIndex)
    {
        isSwitching = true;

        StopAllVideosGlobally();

        GameObject page = pages[pageIndex];
        CanvasGroup cg = canvasGroups[pageIndex];

        page.SetActive(true);

        cg.alpha = 0f;
        cg.interactable = false;
        cg.blocksRaycasts = false;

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

        currentPage = pageIndex;

        yield return StartCoroutine(PlayAllVideosWithPrepare(page));

        isSwitching = false;

        Debug.Log("Page activated: " + pageIndex);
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
    }

    private void ShowPageImmediate(int pageIndex)
    {
        StopAllVideosGlobally();

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null) continue;

            bool show = i == pageIndex;

            pages[i].SetActive(show);

            CanvasGroup cg = canvasGroups[i];

            cg.alpha = show ? 1f : 0f;
            cg.interactable = show;
            cg.blocksRaycasts = show;
        }

        currentPage = pageIndex;

        if (pages[pageIndex] != null)
        {
            StartCoroutine(PlayAllVideosWithPrepare(pages[pageIndex]));
        }
    }

    public void NextPage()
    {
        if (pages == null || pages.Length == 0) return;

        if (currentPage == -1)
        {
            ShowPage(0);
            return;
        }

        int next = (currentPage + 1) % pages.Length;
        ShowPage(next);
    }

    public void PreviousPage()
    {
        if (pages == null || pages.Length == 0) return;

        if (currentPage == -1)
        {
            ShowPage(0);
            return;
        }

        int prev = (currentPage - 1 + pages.Length) % pages.Length;
        ShowPage(prev);
    }

    private void CacheAllVideoPlayers()
    {
        var videoList = new System.Collections.Generic.List<VideoPlayer>();

        foreach (GameObject page in pages)
        {
            if (page == null) continue;

            VideoPlayer[] videos = page.GetComponentsInChildren<VideoPlayer>(true);
            videoList.AddRange(videos);
        }

        allVideoPlayers = videoList.ToArray();
    }

    private void StopAllVideosGlobally()
    {
        if (allVideoPlayers == null) return;

        foreach (VideoPlayer vp in allVideoPlayers)
        {
            if (vp != null)
            {
                vp.Stop();
            }
        }
    }

    private IEnumerator PlayAllVideosWithPrepare(GameObject root)
    {
        if (root == null) yield break;

        VideoPlayer[] videos = root.GetComponentsInChildren<VideoPlayer>(true);

        foreach (VideoPlayer v in videos)
        {
            if (v == null || v.clip == null) continue;

            v.Stop();

            if (prepareVideosBeforePlaying)
            {
                v.Prepare();

                float waitTime = 0f;

                while (!v.isPrepared && waitTime < videoPrepareTimeout)
                {
                    yield return null;
                    waitTime += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                }
            }

            v.Play();
        }
    }

    private static Behaviour[] ToggleLayouts(GameObject root, bool enable, Behaviour[] toRestore = null)
    {
        if (root == null) return null;

        if (toRestore != null)
        {
            foreach (Behaviour b in toRestore)
            {
                if (b != null)
                {
                    b.enabled = enable;
                }
            }

            return null;
        }

        var list = new System.Collections.Generic.List<Behaviour>();

        LayoutGroup[] groups = root.GetComponentsInChildren<LayoutGroup>(true);
        ContentSizeFitter[] fitters = root.GetComponentsInChildren<ContentSizeFitter>(true);

        foreach (LayoutGroup g in groups)
        {
            if (g != null && g.enabled)
            {
                list.Add(g);
                g.enabled = enable;
            }
        }

        foreach (ContentSizeFitter f in fitters)
        {
            if (f != null && f.enabled)
            {
                list.Add(f);
                f.enabled = enable;
            }
        }

        return list.ToArray();
    }
}