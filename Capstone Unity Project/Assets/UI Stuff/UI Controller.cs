using UnityEngine;
using UnityEngine.InputSystem;

public class UIController : MonoBehaviour
{
    public GameObject[] screens;
    int current = 0;
    void Start()
    {
        screens[0].SetActive(true);
        for(int i = 1; i < screens.Length; i++)
        {
            screens[i].SetActive(false);
        }
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            screens[current].SetActive(false);
            if(current == screens.Length - 1)
            {
                current = 0;
                screens[current].SetActive(true);
            } 
            else
            {
                current++;
                screens[current].SetActive(true);
            }
        }
    }
}

