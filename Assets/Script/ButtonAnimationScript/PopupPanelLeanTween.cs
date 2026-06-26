using UnityEngine;

public class PopupPanelLeanTween : MonoBehaviour
{
    [Header("Panel")]
    public RectTransform panel;

    [Header("Animation Settings")]
    public float animationTime = 0.35f;
    public LeanTweenType openEase = LeanTweenType.easeOutBack;
    public LeanTweenType closeEase = LeanTweenType.easeInBack;

    [Header("Input")]
    public KeyCode closeKey = KeyCode.Escape;

    private Vector3 originalScale;
    private bool isOpen;

    private void Awake()
    {
        if (panel == null)
            panel = GetComponent<RectTransform>();

        originalScale = panel.localScale;

        panel.localScale = Vector3.zero;
        gameObject.SetActive(false);
        isOpen = false;
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(closeKey))
        {
            ClosePopup();

            if (PanelSwitching.Instance != null)
            {
                PanelSwitching.Instance.HideAllPanels();
            }
            else
            {
                Debug.LogWarning("PanelSwitching Instance not found!");
            }
        }
    }

    public void OpenPopup()
    {
        gameObject.SetActive(true);
        isOpen = true;

        panel.localScale = Vector3.zero;

        LeanTween.cancel(panel.gameObject);

        LeanTween.scale(panel, originalScale, animationTime)
            .setEase(openEase);
    }

    public void ClosePopup()
    {
        if (!isOpen) return;

        isOpen = false;

        LeanTween.cancel(panel.gameObject);

        LeanTween.scale(panel, Vector3.zero, animationTime)
            .setEase(closeEase)
            .setOnComplete(() =>
            {
                gameObject.SetActive(false);
            });
    }
}