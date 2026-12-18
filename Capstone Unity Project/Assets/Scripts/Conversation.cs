using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using TMPro;

public class Conversation
{
    public enum ConversationTopic { Flirt, Joke, PickFight, AskAbout, Compliment };
    public ConversationTopic convoTopic;
    public Creature leader;
    public const int MaxMembers = 4;
    static readonly int[] slotOrder = { 0, 2, 1, 3 };

    public Vector3 Center { get; private set; }
    public bool IsOver { get; private set; }
    public bool HasRoom => !IsOver && members.Count < MaxMembers;

    readonly float radius;
    readonly float talkInterval;
    readonly List<Creature> members = new List<Creature>();
    readonly Creature[] slots = new Creature[MaxMembers];

    float timeLeft;
    float talkTimer;
    int speakerTurn;
    int lastTickFrame = -1;
    const float LabelHeight = 2f;
    readonly TextMeshPro label;

    public Conversation(Vector3 center, float radius, float duration, float talkInterval)
    {
        Center = center;
        this.radius = radius;
        this.talkInterval = talkInterval;
        timeLeft = duration;
        talkTimer = talkInterval;

        GameObject go = new GameObject("Conversation Text");
        go.transform.position = center + Vector3.up * LabelHeight;
        label = go.AddComponent<TextMeshPro>();
        label.text = "";
        label.fontSize = 16;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(6f, 2f);
    }

    public void SetText(string text)
    {
        if (label != null) label.text = text;
    }

    public void ChooseTopic()
    {
        int pick = Random.Range(0,5);
        if(pick == 0)
        {
            convoTopic = ConversationTopic.Flirt;
            SetText("Flirting");
        } 
        else if(pick == 1)
        {
            convoTopic = ConversationTopic.Joke; 
            SetText("Joking");
        } else if(pick == 2)
        {
            convoTopic = ConversationTopic.PickFight;
            SetText("Picking Fights");
        } else if(pick == 3)
        {
            convoTopic = ConversationTopic.AskAbout;
            SetText("Asking About Eachother");
        } else if(pick == 4)
        {
            convoTopic = ConversationTopic.Compliment;
            SetText("Complimenting Eachother");
        }
    }

    public bool Join(Creature c, bool canReject = false)
    {
        if (!HasRoom || members.Contains(c)) return false;
        if (canReject && Random.Range(0f, 10f) < 3f) return false;
        if(members.Count >= 2)
        {
            
        }

        foreach (int s in slotOrder)
        {
            if (slots[s] == null)
            {
                slots[s] = c;
                members.Add(c);
                leader = members[Random.Range(0,members.Count)];
                ChooseTopic();
                return true;
            }
        }
        return false;
    }

    public void Leave(Creature c)
    {
        if (!members.Remove(c)) return;

        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == c) slots[i] = null;

        if (members.Count < 2) End(); 
    }

    public Vector3 GetSlotPosition(Creature c)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != c) continue;
            float angle = i * Mathf.PI * 2f / MaxMembers;
            Vector3 pos = Center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, radius, NavMesh.AllAreas))
                return hit.position;
            return pos;
        }
        return Center;
    }

    public void Tick()
    {
        if (IsOver || lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;

        if (label != null && Camera.main != null)
            label.transform.rotation = Camera.main.transform.rotation;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { End(); return; }
    }

    public void End()
    {
        if (IsOver) return;
        IsOver = true;
        if (label != null) Object.Destroy(label.gameObject);

        List<Creature> leaving = new List<Creature>(members);
        members.Clear();
        for (int i = 0; i < slots.Length; i++) slots[i] = null;

        foreach (Creature c in leaving)
            if (c != null) c.OnConversationEnded();
    }

    public ConversationTopic GetConversationTopic() { return convoTopic; }
}
