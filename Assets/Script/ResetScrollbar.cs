using UnityEngine;
using UnityEngine.UI;

public class ResetScrollbar : MonoBehaviour
{
    public Scrollbar scrollbar;

    public void ResetToStart()
    {
        scrollbar.value = 1f; // Top / Start
    }

    public void ResetToEnd()
    {
        scrollbar.value = 0f; // Bottom / End
    }
}