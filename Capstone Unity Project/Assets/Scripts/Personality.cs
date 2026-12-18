using UnityEngine;

public class Personality : MonoBehaviour
{
    public float openness = 0f; // measures creativity
    public float conscientiousness = 0f; // measures self-control
    public float extraversion = 20f; // measures boldness
    public float agreeableness = 0f; // measures kindness
    public float neuroticism = 0f; // measures depression, irritability, and proneness to anxiety
    public enum PersonalityType { Creative, Disciplined, Extrovert, Agreeable, Neurotic }
    public PersonalityType personality;

    void Awake()
    {
        int pick = Random.Range(0, 5);
        if(pick == 0)
        {
            personality = PersonalityType.Creative;
            openness = 100f;
        } else if (pick == 1) {
            personality = PersonalityType.Disciplined;
            conscientiousness = 100f;
        } else if (pick == 2) {
            personality = PersonalityType.Extrovert;
            extraversion = 100f;
        } else if (pick == 3) {
            personality = PersonalityType.Agreeable;
            agreeableness = 100f;
        } else if (pick == 4) {
            personality = PersonalityType.Neurotic;
            neuroticism = 100f;
        }
    }

    void Update()
    {
        
    }
}
