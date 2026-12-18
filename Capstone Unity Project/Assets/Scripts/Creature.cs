using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Creature : Interactable
{
    public enum State { Wandering, Joining, Talking, Hungry, InLine, Eating, GoingToSleep, Asleep, PlayingGuitar, 
    Reading, Pace}
    public enum Emotion { Sad, Happy, Angry, Nervous, Scared, Flirty, Silly }

    Emotion emotion = Emotion.Happy;

    [Header("Status")]
    [SerializeField] State state = State.Wandering;
    public bool isTalking;
    public Food knownFood;

    [Header("Wandering")]
    public float wanderRadius = 20f;
    public float waitTime = 2f;

    [Header("Vision")]
    public float visionRadius = 5f;
    public float visionAngle = 20f;
    public Interactable[] seeing = new Interactable[200];

    [Header("Hunger")]
    public HungerBar hungerBar;
    public float fullness = 100f;
    public float maxFullness = 100f;
    public float hungerPerSecond = 0.5f;
    [Range(0f, 1f)] public float hungryAt = 0.2f;
    public float fullFor = 20f;

    [Header("Energy")]
    public float energy = 100f;
    public float maxEnergy = 100f;
    public float tiredPerSecond = 0.5f;
    [Range(0f, 1f)] public float tiredAt = 0.3f;

    [Header("Talking")]
    public float talkRadius = 1.5f;
    public float conversationLength = 12f;
    public float talkInterval = 1.5f;
    public float chatCooldown = 5f;
    public string lastHeard;

    [Header("Items")]
    public GameObject[] items;

    [Header("Talking")]
    public Personality personality;

    public bool IsInPlace => state == State.Talking;
    bool IsHungry => fullTimer <= 0f && fullness / maxFullness <= hungryAt;
    bool IsTired => energy / maxEnergy <= tiredAt;
    bool BusyWithFood => state == State.Hungry || state == State.InLine || state == State.Eating;
    bool IsAvailable => state == State.Wandering && cooldownTimer <= 0f && !IsHungry && !IsTired;

    Conversation conversation;
    float cooldownTimer;
    float eatTimer;
    float fullTimer;
    int index = 0;
    Renderer objRenderer;
    NavMeshAgent agent;
    float timer;
    bool trackReaction = false;
    Vector3 circleCenter;
    public float paceRadius = 2f;
public float paceSpeed = 1f;
float paceAngle;

    void Start()
    {
        hungerBar = GetComponentInChildren<HungerBar>();
        agent = GetComponent<NavMeshAgent>();
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

        fullness = maxFullness * Random.Range(0.6f, 1f);
        energy = maxEnergy * Random.Range(0.6f, 1f);

        PickNewPoint();

        objRenderer = GetComponent<Renderer>();
        personality = gameObject.AddComponent<Personality>();
    }

    void Update()
    {
        if (state == State.Asleep) return;

        Sensing();
        UpdateNeeds();

        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (!BusyWithFood)
        {
            if (IsHungry) StartLookingForFood();
        }

        switch(emotion)
        {
            case Emotion.Happy:
                objRenderer.material.color = Color.green;
                break;
            case Emotion.Sad:
                objRenderer.material.color = Color.blue;
                break;
            case Emotion.Angry:
                objRenderer.material.color = Color.red;
                break;
            case Emotion.Nervous:
                objRenderer.material.color = Color.yellow;
                break;
            case Emotion.Scared:
                objRenderer.material.color = Color.black;
                break;
            case Emotion.Silly:
                objRenderer.material.color = Color.orange;
                break;
            case Emotion.Flirty:
                objRenderer.material.color = Color.pink;
                break;
        }
        switch (state)
        {
            case State.Wandering:
                Wander();
                break;

            case State.Joining:
                if (conversation == null) { state = State.Wandering; break; }
                conversation.Tick();
                if (conversation == null) break;
                if (Arrived())
                {
                    state = State.Talking;
                    agent.ResetPath();
                    agent.updateRotation = false;
                }
                break;

            case State.Talking:
                if (conversation == null) { trackReaction = false; state = State.Wandering; break; }
                conversation.Tick();
                if (conversation == null) { trackReaction = false; break; }
                if (!trackReaction) ReactToConvo();
                FaceTowards(conversation.Center);
                break;

            case State.Hungry:
                FindALine();
                break;

            case State.InLine:
                WaitInLine();
                break;

            case State.Eating:
                Eat();
                break;
            case State.PlayingGuitar:
                PlayingGuitar();
                break;
            case State.Reading:
                Reading();
                break;
            case State.Pace:
                PaceInCircle();
                break;
        }

        isTalking = state == State.Talking;
    }

    void UpdateNeeds()
    {
        if (fullTimer > 0f)
            fullTimer -= Time.deltaTime;
        else
            fullness = Mathf.Max(0f, fullness - hungerPerSecond * Time.deltaTime);

        energy = Mathf.Max(0f, energy - tiredPerSecond * Time.deltaTime);

        if (hungerBar != null) hungerBar.Show(fullness / maxFullness);
    }

    void Wander()
    {
        if (Arrived())
        {
            timer += Time.deltaTime;
            if (timer >= waitTime)
            {
                if (Random.Range(0, 100) < personality.extraversion)
                {
                    LookForSomeoneToTalkTo();
                } else if(Random.Range(0, 100) < personality.openness) {
                    InventoryActivity();
                    timer = 0f;
                } else if(Random.Range(0,100) < personality.neuroticism)
                {
                    circleCenter = transform.position;
                    PaceInCircle();
                    state = State.Pace;
                    timer = 0f;
                }
                else
                {
                    PickNewPoint();
                    timer = 0f;
                }
            }
        }
    }

    void PaceInCircle()
    {
        timer += Time.deltaTime;
        if (timer > 10f)
        {
            state = State.Wandering;
            timer = 0f;
            PickNewPoint();
            return;
        }

        paceAngle += paceSpeed * Time.deltaTime;
        Vector3 target = circleCenter + new Vector3(Mathf.Cos(paceAngle), 0f, Mathf.Sin(paceAngle)) * paceRadius;
        agent.SetDestination(target);
    }

    void InventoryActivity()
    {
        if(Random.Range(0,150) < personality.openness + personality.neuroticism)
        {
            state = State.PlayingGuitar;
            items[0].SetActive(true);
        } else if (Random.Range(0,150) < personality.conscientiousness + personality.openness)
        {
            state = State.Reading;
            items[1].SetActive(true);
        }
    }

    void PlayingGuitar()
    {
        timer += Time.deltaTime;
        if(timer > 10)
        {
            state = State.Wandering;
            items[0].SetActive(false);
        }
    }

    void Reading()
    {
        timer += Time.deltaTime;
        if(timer > 10)
        {
            state = State.Wandering;
            items[1].SetActive(false);
        }
    }

    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
    }

    void PickNewPoint()
    {
        Vector3 random = transform.position + Random.insideUnitSphere * wanderRadius;
        if (NavMesh.SamplePosition(random, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    bool MoveTo(Vector3 spot)
    {
        if ((agent.destination - spot).sqrMagnitude > 0.04f)
            agent.SetDestination(spot);

        return FlatDistance(spot) <= 0.6f ||
               (!agent.pathPending && agent.remainingDistance <= 0.2f);
    }

    float FlatDistance(Vector3 target)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 5f * Time.deltaTime);
        }
    }

    void StartLookingForFood()
    {
        if (conversation != null) LeaveConversation();
        state = State.Hungry;
        timer = 0f;
    }

    Food FindNearestFood()
    {
        Food nearest = null;
        float best = float.MaxValue;

        for (int i = 0; i < ObjectManager.Count; i++)
        {
            Food f = ObjectManager.MasterList[i] as Food;
            if (f == null || !f.HasRoom) continue;

            float d = FlatDistance(f.transform.position);
            if (d < best)
            {
                best = d;
                nearest = f;
            }
        }
        return nearest;
    }

    void FindALine()
    {
        if (!IsHungry)
        {
            state = State.Wandering;
            return;
        }

        knownFood = FindNearestFood();
        if (knownFood == null)
        {
            Wander();
            return;
        }

        if (knownFood.JoinLine(this))
            state = State.InLine;
    }

    void WaitInLine()
    {
        if (knownFood == null)
        {
            state = State.Hungry;
            return;
        }

        if (!MoveTo(knownFood.GetSpot(this))) return;

        FaceTowards(knownFood.transform.position);

        if (knownFood.IsFront(this))
        {
            state = State.Eating;
            eatTimer = 0f;
        }
    }

    void Eat()
    {
        if (knownFood == null)
        {
            state = State.Hungry;
            return;
        }

        FaceTowards(knownFood.transform.position);

        eatTimer += Time.deltaTime;
        if (eatTimer < knownFood.serveTime) return;

        knownFood.LeaveLine(this);
        fullness = maxFullness;
        fullTimer = fullFor;
        Debug.Log($"{name} ate and is full");

        knownFood = null;
        state = State.Wandering;
        PickNewPoint();
    }

    bool JoinConversation(Conversation conv, bool canReject = false)
{
    if (conversation != null) return false;
    if (!conv.Join(this, canReject)) return false;
    conversation = conv;
    state = State.Joining;
    timer = 0f;
    agent.SetDestination(conv.GetSlotPosition(this));
    return true;
}

void LookForSomeoneToTalkTo()
{
    if (cooldownTimer > 0f || IsHungry || IsTired) return;

    for (int i = 0; i < index; i++)
    {
        Creature other = seeing[i] as Creature;
        if (other == null) continue;

        if (other.conversation != null)
        {
            if (JoinConversation(other.conversation, true))
            {
                emotion = Emotion.Happy;
                return;
            }
            emotion = Emotion.Sad;
            cooldownTimer = chatCooldown;
            timer = 0f;
            PickNewPoint();
            return;
        }

        if (other.IsAvailable)
        {
            Vector3 center = (transform.position + other.transform.position) / 2f;
            Conversation conv = new Conversation(center, talkRadius, conversationLength, talkInterval);

            bool me = JoinConversation(conv);
            bool them = me && other.JoinConversation(conv, true);

            if (them) { emotion = Emotion.Happy; return; }

            if (me) { LeaveConversation(); state = State.Wandering; }
            else conv.End();

            emotion = Emotion.Sad;
            cooldownTimer = chatCooldown;
            timer = 0f;
            PickNewPoint();
            return;
        }
    }
}

    void LeaveConversation()
    {
        Conversation c = conversation;
        conversation = null;
        agent.updateRotation = true;
        cooldownTimer = chatCooldown;
        c.Leave(this);
    }


    public void Hear(Creature speaker, string line)
    {
        lastHeard = $"{speaker.name}: {line}";
    }

    public void OnConversationEnded()
    {
        conversation = null;
        state = State.Wandering;
        cooldownTimer = chatCooldown;
        agent.updateRotation = true;
        PickNewPoint();
    }

    void OnDestroy()
    {
        if (conversation != null) conversation.Leave(this);
        if (knownFood != null) knownFood.LeaveLine(this);
    }

    void RemoveVisibleAt(int i)
    {
        for (int j = i; j < index - 1; j++)
            seeing[j] = seeing[j + 1];

        index--;
        seeing[index] = null;
    }

    bool Contains(Interactable inter) => GetIndex(inter) != -1;

    int GetIndex(Interactable inter)
    {
        for (int i = 0; i < index; i++)
            if (inter == seeing[i]) return i;
        return -1;
    }

    void Sensing()
    {
        for (int i = index - 1; i >= 0; i--)
            if (seeing[i] == null) RemoveVisibleAt(i);

        for (int i = 0; i < ObjectManager.Count; i++)
        {
            Interactable other = ObjectManager.MasterList[i];
            if (other == null) continue;
            if (other == this) continue;

            Vector3 toObj = other.transform.position - transform.position;
            float dist = toObj.magnitude;

            bool canSee = dist <= visionRadius &&
                          Vector3.Angle(transform.forward, toObj) <= visionAngle / 2f;

            if (canSee)
            {
                if (!Contains(other) && index < seeing.Length)
                {
                    seeing[index] = other;
                    index++;
                }
            }
            else
            {
                int at = GetIndex(other);
                if (at != -1) RemoveVisibleAt(at);
            }
        }
    }

    public float openness = 0f; // measures creativity
    public float conscientiousness = 0f; // measures self-control
    public float extraversion = 0f; // measures boldness
    public float agreeableness = 0f; // measures kindness
    public float neuroticism = 0f;
    void ReactToConvo()
    {
        trackReaction = true;
        if(conversation != null)
        {
            switch(conversation.GetConversationTopic()) {
            case Conversation.ConversationTopic.Flirt:
                    if(Random.Range(0, 150) < personality.agreeableness + personality.extraversion)
                    {
                        emotion = Emotion.Flirty;
                    } 
                    else
                    {
                        emotion = Emotion.Nervous;
                    }
                break;
            case Conversation.ConversationTopic.Joke:
                if(Random.Range(0, 150) < personality.openness + personality.agreeableness)
                    {
                        emotion = Emotion.Silly;
                    } 
                    else
                    {
                        emotion = Emotion.Nervous;
                    }
                break;
            case Conversation.ConversationTopic.PickFight:
                if(Random.Range(0, 150) < personality.neuroticism + (100 - personality.conscientiousness))
                    {
                        emotion = Emotion.Angry;
                    } 
                    else
                    {
                        emotion = Emotion.Nervous;
                    }
                break;
            case Conversation.ConversationTopic.AskAbout:
                if(Random.Range(0, 150) < personality.extraversion + personality.openness)
                    {
                        emotion = Emotion.Happy;
                    } 
                    else
                    {
                        emotion = Emotion.Nervous;
                    }
                break;
            case Conversation.ConversationTopic.Compliment:
                emotion = Emotion.Happy;
                break;
            }
        }
    }
}