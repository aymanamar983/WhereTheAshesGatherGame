using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections;
public class PanelSwitching : MonoBehaviour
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

    private int currentPage = 0;
    private bool isSwitching = false;
    private CanvasGroup[] canvasGroups;
    private VideoPlayer[] allVideoPlayers; // Cache all VideoPlayers to prevent multiple instances

    public static PanelSwitching Instance;

    void Awake()
    {
        if (fadeCurve == null || fadeCurve.keys.Length == 0)
            fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ShowPage(5);
        }
    }

    void Start()
    {
        InitializeCanvasGroups();
        CacheAllVideoPlayers(); // NEW: Cache all video players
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

            bool isCurrent = (i == currentPage);
            page.SetActive(isCurrent);
            cg.alpha = isCurrent ? 1f : 0f;
            cg.interactable = isCurrent;
            cg.blocksRaycasts = isCurrent;
        }
    }

    // NEW: Cache all VideoPlayers to prevent duplicate instances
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
        var oldPage = pages[oldPageIndex];
        var newPage = pages[newPageIndex];
        var oldCg = canvasGroups[oldPageIndex];
        var newCg = canvasGroups[newPageIndex];

        // Make sure the incoming page is active & not interactable yet
        newPage.SetActive(true);
        newCg.alpha = 0f;
        newCg.interactable = false;
        newCg.blocksRaycasts = false;

        // Optional: freeze layout and size fitters to prevent jitter
        (Behaviour[] disabledLayoutsOld, Behaviour[] disabledLayoutsNew) = (null, null);
        if (freezeLayoutDuringFade)
        {
            disabledLayoutsOld = ToggleLayouts(oldPage, false);
            disabledLayoutsNew = ToggleLayouts(newPage, false);
        }

        // Give Unity one frame to settle layout before we start blending
        yield return new WaitForEndOfFrame();

        // FIXED: Properly stop all videos, not just old page
        StopAllVideosGlobally();
        yield return new WaitForSeconds(0.05f); // Small delay to ensure videos stop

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

        // Ensure final states
        oldCg.alpha = 0f;
        newCg.alpha = 1f;

        // Interactivity: only new page clickable
        oldCg.interactable = false;
        oldCg.blocksRaycasts = false;
        newCg.interactable = true;
        newCg.blocksRaycasts = true;

        // Deactivate the old page AFTER the fade finishes
        oldPage.SetActive(false);

        // FIXED: Prepare and play new page videos with timeout
        yield return StartCoroutine(PlayAllVideosWithPrepare(newPage));

        // Re-enable layout components
        if (freezeLayoutDuringFade)
        {
            ToggleLayouts(oldPage, true, disabledLayoutsOld);
            ToggleLayouts(newPage, true, disabledLayoutsNew);
        }

        currentPage = newPageIndex;
        isSwitching = false;

        Debug.Log($"✓ Switched to Page {newPageIndex}");
    }

    // Immediate page switch without animation (for initialization)
    private void ShowPageImmediate(int pageIndex)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            bool show = (i == pageIndex);
            pages[i].SetActive(show);

            var cg = canvasGroups[i];
            cg.alpha = show ? 1f : 0f;
            cg.interactable = show;
            cg.blocksRaycasts = show;

            var vp = pages[i].GetComponentInChildren<VideoPlayer>(true);
            if (vp != null)
            {
                if (show)
                {
                    vp.Stop();
                    vp.Play();
                    Debug.Log($"✓ Playing video on Page {i} (immediate)");
                }
                else
                {
                    vp.Stop();
                }
            }
        }
        currentPage = pageIndex;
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

    public void HideAllPanels()
    {
        if (isSwitching) return;

        StopAllVideosGlobally();

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] == null) continue;

            pages[i].SetActive(false);

            if (canvasGroups != null && i < canvasGroups.Length && canvasGroups[i] != null)
            {
                canvasGroups[i].alpha = 0f;
                canvasGroups[i].interactable = false;
                canvasGroups[i].blocksRaycasts = false;
            }
        }

        currentPage = -1;

        Debug.Log("✓ All panels hidden");
    }

    public int GetCurrentPage() => currentPage;
    public bool IsSwitching() => isSwitching;

    // ---------- FIXED HELPERS ----------

    // NEW: Stop ALL videos globally to prevent duplicates
    private void StopAllVideosGlobally()
    {
        foreach (var vp in allVideoPlayers)
        {
            if (vp && vp.isPlaying)
            {
                vp.Stop();
                Debug.Log($"⊗ Stopped video: {vp.clip?.name ?? "unknown"}");
            }
        }
    }

    // NEW: Play videos with proper preparation
    private IEnumerator PlayAllVideosWithPrepare(GameObject root)
    {
        if (!root) yield break;

        var videos = root.GetComponentsInChildren<VideoPlayer>(true);

        foreach (var v in videos)
        {
            if (!v || !v.clip) continue;

            // Prepare video before playing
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

            // Now play
            v.Play();
            Debug.Log($"▶ Playing video: {v.clip.name}");
        }
    }

    // Temporarily disable layout components to avoid rebuild jitter while both pages are active.
    private static Behaviour[] ToggleLayouts(GameObject root, bool enable, Behaviour[] toRestore = null)
    {
        if (root == null) return null;

        if (toRestore != null)
        {
            foreach (var b in toRestore)
                if (b) b.enabled = enable;
            return null;
        }

        var list = new System.Collections.Generic.List<Behaviour>();
        var groups = root.GetComponentsInChildren<LayoutGroup>(true);
        var fitters = root.GetComponentsInChildren<ContentSizeFitter>(true);

        foreach (var g in groups) { if (g.enabled) { list.Add(g); g.enabled = enable; } }
        foreach (var f in fitters) { if (f.enabled) { list.Add(f); f.enabled = enable; } }

        return list.ToArray();
    }

    // OLD: Stop only old page videos (REPLACED by global stop)
    private static void StopAllVideos(GameObject root)
    {
        if (!root) return;
        var videos = root.GetComponentsInChildren<VideoPlayer>(true);
        foreach (var v in videos) if (v) v.Stop();
    }

    // OLD: Play all videos (REPLACED by prepare version)
    private static void PlayAllVideos(GameObject root)
    {
        if (!root) return;
        var videos = root.GetComponentsInChildren<VideoPlayer>(true);
        foreach (var v in videos)
        {
            if (!v) continue;
            v.Stop();
            v.Play();
        }
    }
}
