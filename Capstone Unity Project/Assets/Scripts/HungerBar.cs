using UnityEngine;
using UnityEngine.UI;

public class HungerBar : MonoBehaviour
{
    public Image amt;

    void Awake()
    {
        if (amt == null) amt = GetComponent<Image>();
    }

    public void Show(float percent)
    {
        if (amt != null) amt.fillAmount = Mathf.Clamp01(percent);
    }
}
