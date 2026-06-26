using UnityEngine;
using UnityEngine.UI;

public class AutoScrollbarScroll : MonoBehaviour
{
    [Header("Scrollbar")]
    public Scrollbar scrollbar;

    [Header("Auto Scroll Settings")]
    public float scrollSpeed = 0.2f;
    public bool scrollDown = true;
    public bool loop = true;
    public bool autoStart = true;

    private bool isScrolling;

    private void Start()
    {
        if (autoStart)
            StartScrolling();
    }

    private void Update()
    {
        if (!isScrolling || scrollbar == null) return;

        if (scrollDown)
        {
            scrollbar.value -= scrollSpeed * Time.deltaTime;

            if (scrollbar.value <= 0f)
            {
                scrollbar.value = 0f;

                if (loop)
                    scrollbar.value = 1f;
                else
                    StopScrolling();
            }
        }
        else
        {
            scrollbar.value += scrollSpeed * Time.deltaTime;

            if (scrollbar.value >= 1f)
            {
                scrollbar.value = 1f;

                if (loop)
                    scrollbar.value = 0f;
                else
                    StopScrolling();
            }
        }
    }

    public void StartScrolling()
    {
        isScrolling = true;
    }

    public void StopScrolling()
    {
        isScrolling = false;
    }

    public void ResetToTop()
    {
        if (scrollbar != null)
            scrollbar.value = 1f;
    }

    public void ResetToBottom()
    {
        if (scrollbar != null)
            scrollbar.value = 0f;
    }
}