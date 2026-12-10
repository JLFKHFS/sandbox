using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxNpc : MonoBehaviour
{
    public int Id { get; private set; }
    public float Health { get; private set; } = 100f;
    public bool IsDead { get; private set; }
    public bool InteractionOpen { get; set; }

    private CharacterController controller;
    private Transform player, torso, head, leftArm, rightArm, leftLeg, rightLeg;
    private bool handsUp, following, fleeing;
    private float fleeTime, movementSpeed = 2.6f, gait, idlePhase;
    private Renderer bodyRenderer;

    public void Initialize(int id, Material sharedBodyMaterial)
    {
        Id = id;
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = .30f; controller.center = new Vector3(0f, .9f, 0f);
        BuildCharacter();
        if (GetComponent<SandboxNpcHealthTag>() == null) gameObject.AddComponent<SandboxNpcHealthTag>();
        player = SandboxGame.Instance != null && SandboxGame.Instance.Player != null ? SandboxGame.Instance.Player.transform : null;
    }

    private static Material Mat(string name, Color color, float metallic = 0f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        Material mat = new Material(shader); mat.name = name; mat.color = color;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        return mat;
    }

    private Transform Part(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(transform, false);
        obj.transform.localPosition = pos; obj.transform.localScale = scale;
        Collider visualCollider = obj.GetComponent<Collider>(); if (visualCollider != null) Destroy(visualCollider);
        obj.GetComponent<Renderer>().material = mat;
        return obj.transform;
    }

    private void AddHurtbox(string name, Vector3 center, Vector3 size, bool headZone = false)
    {
        GameObject zone = new GameObject("Hitbox - " + name);
        zone.transform.SetParent(transform, false); zone.transform.localPosition = center;
        CapsuleCollider hitbox = zone.AddComponent<CapsuleCollider>();
        hitbox.direction = 1; hitbox.radius = size.x * .5f; hitbox.height = Mathf.Max(size.y, size.x); hitbox.isTrigger = true;
        SandboxNpcHitbox marker = zone.AddComponent<SandboxNpcHitbox>(); marker.Initialize(this, headZone);
    }

    private void BuildCharacter()
    {
        Material jacket = Mat("NPC olive field jacket", new Color(.20f, .25f, .17f));
        Material vest = Mat("NPC plate carrier", new Color(.10f, .13f, .10f));
        Material trousers = Mat("NPC field trousers", new Color(.24f, .25f, .20f));
        Material dark = Mat("NPC boots and gloves", new Color(.055f, .06f, .055f));
        Material skin = Mat("NPC skin", new Color(.48f, .32f, .23f));
        Material metal = Mat("NPC equipment", new Color(.18f, .19f, .16f), .35f);

        torso = Part(PrimitiveType.Capsule, "Field jacket", new Vector3(0f, .96f, 0f), new Vector3(.54f, .67f, .34f), jacket);
        bodyRenderer = torso.GetComponent<Renderer>();
        Part(PrimitiveType.Cube, "Plate carrier", new Vector3(0f, 1.00f, .17f), new Vector3(.46f, .44f, .13f), vest);
        head = Part(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(.27f, .34f, .25f), skin);
        Part(PrimitiveType.Sphere, "Tactical helmet", new Vector3(0f, 1.96f, -.015f), new Vector3(.30f, .16f, .28f), dark);
        Part(PrimitiveType.Cube, "Helmet mount", new Vector3(0f, 1.94f, .24f), new Vector3(.20f, .055f, .045f), metal);
        leftArm = Part(PrimitiveType.Capsule, "Left sleeve", new Vector3(-.39f, 1.05f, 0f), new Vector3(.20f, .53f, .21f), jacket);
        rightArm = Part(PrimitiveType.Capsule, "Right sleeve", new Vector3(.39f, 1.05f, 0f), new Vector3(.20f, .53f, .21f), jacket);
        leftLeg = Part(PrimitiveType.Capsule, "Left trouser leg", new Vector3(-.15f, .40f, 0f), new Vector3(.23f, .68f, .25f), trousers);
        rightLeg = Part(PrimitiveType.Capsule, "Right trouser leg", new Vector3(.15f, .40f, 0f), new Vector3(.23f, .68f, .25f), trousers);
        Part(PrimitiveType.Cube, "Left boot", new Vector3(-.15f, .09f, .08f), new Vector3(.24f, .16f, .36f), dark);
        Part(PrimitiveType.Cube, "Right boot", new Vector3(.15f, .09f, .08f), new Vector3(.24f, .16f, .36f), dark);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Cube, "Shoulder pad", new Vector3(side * .40f, 1.27f, .02f), new Vector3(.24f, .20f, .25f), vest);
            Part(PrimitiveType.Cube, "Magazine pouch", new Vector3(side * .12f, .90f, .25f), new Vector3(.11f, .18f, .06f), dark);
            Part(PrimitiveType.Cube, "Knee pad", new Vector3(side * .15f, .43f, .13f), new Vector3(.17f, .16f, .07f), vest);
        }
        Part(PrimitiveType.Cube, "Chest strap", new Vector3(0f, 1.08f, .25f), new Vector3(.39f, .05f, .03f), metal);

        // Dedicated trigger hitboxes sit in front of the controller capsule and include head and limbs.
        AddHurtbox("Head", new Vector3(0f, 1.73f, .015f), new Vector3(.32f, .38f, .32f), true);
        AddHurtbox("Torso", new Vector3(0f, 1.02f, .015f), new Vector3(.56f, .78f, .52f));
        AddHurtbox("Left arm", new Vector3(-.40f, 1.05f, 0f), new Vector3(.25f, .60f, .26f));
        AddHurtbox("Right arm", new Vector3(.40f, 1.05f, 0f), new Vector3(.25f, .60f, .26f));
        AddHurtbox("Legs", new Vector3(0f, .40f, 0f), new Vector3(.48f, .74f, .40f));
    }

    private void Update()
    {
        if (IsDead) return;
        if (player == null && SandboxGame.Instance != null && SandboxGame.Instance.Player != null) player = SandboxGame.Instance.Player.transform;
        if (player == null) return;
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance < 18f && !handsUp && !fleeing && Random.value < Time.deltaTime * .10f) OnThreat();
        if (fleeing && Time.time > fleeTime) fleeing = false;

        Vector3 direction = Vector3.zero;
        if (fleeing && distance > .1f) { direction = (transform.position - player.position).normalized; movementSpeed = 4.2f; }
        else if (following && distance > 2f) { direction = (player.position - transform.position).normalized; movementSpeed = 2.4f; }
        else movementSpeed = 2.6f;

        bool moving = direction.sqrMagnitude > .01f;
        if (moving)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 6f);
            controller.Move(direction * movementSpeed * Time.deltaTime);
            gait += Time.deltaTime * (fleeing ? 13f : 8f);
        }
        else idlePhase += Time.deltaTime;
        controller.Move(Vector3.down * 2f * Time.deltaTime);
        Animate(moving);
    }

    private void Animate(bool moving)
    {
        float walk = moving ? Mathf.Sin(gait) : 0f;
        float breath = Mathf.Sin(idlePhase * 2.1f) * .012f;
        if (torso != null) torso.localPosition = new Vector3(0f, .96f + Mathf.Abs(walk) * .025f + breath, 0f);
        if (head != null) head.localRotation = Quaternion.Euler(Mathf.Sin(idlePhase * 1.3f) * 1.8f, Mathf.Sin(idlePhase * .7f) * 2.5f, 0f);
        if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(walk * (fleeing ? 30f : 18f), 0f, 0f);
        if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-walk * (fleeing ? 30f : 18f), 0f, 0f);
        if (handsUp)
        {
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(0f, 0f, -145f), Time.deltaTime * 5f);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(0f, 0f, 145f), Time.deltaTime * 5f);
            leftArm.localPosition = Vector3.Lerp(leftArm.localPosition, new Vector3(-.36f, 1.42f, .04f), Time.deltaTime * 5f);
            rightArm.localPosition = Vector3.Lerp(rightArm.localPosition, new Vector3(.36f, 1.42f, .04f), Time.deltaTime * 5f);
        }
        else
        {
            float armSwing = moving ? walk * 12f : Mathf.Sin(idlePhase * 2f) * 1.5f;
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(armSwing, 0f, 0f), Time.deltaTime * 8f);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(-armSwing, 0f, 0f), Time.deltaTime * 8f);
            leftArm.localPosition = Vector3.Lerp(leftArm.localPosition, new Vector3(-.39f, 1.05f, 0f), Time.deltaTime * 8f);
            rightArm.localPosition = Vector3.Lerp(rightArm.localPosition, new Vector3(.39f, 1.05f, 0f), Time.deltaTime * 8f);
        }
    }

    public void OnThreat()
    {
        if (IsDead) return;
        if (Random.value < .58f) { fleeing = true; fleeTime = Time.time + 6f; handsUp = false; }
        else { handsUp = true; fleeing = false; }
    }

    public void TryCommand(int command)
    {
        if (Random.value > .9f) return;
        handsUp = false;
        switch (command)
        {
            case 0: following = true; fleeing = false; break;
            case 1: following = false; fleeing = false; break;
            case 2: following = false; fleeing = false; if (player != null) transform.position = player.position + player.forward * 2f; break;
            case 3: following = false; fleeing = false; handsUp = true; break;
            case 4: following = false; fleeing = false; break;
        }
    }

    public void TakeDamage(float amount, string source, Collider hitCollider = null)
    {
        if (IsDead) return;
        SandboxNpcHitbox hitbox = hitCollider != null ? hitCollider.GetComponent<SandboxNpcHitbox>() : null;
        float multiplier = hitbox != null && hitbox.IsHead ? 2.5f : 1f;
        Health = Mathf.Max(0f, Health - amount * multiplier);
        if (source != "explosion") OnThreat();
        if (Health <= 0f) Die();
    }

    private void Die()
    {
        IsDead = true; handsUp = false; following = false;
        if (controller != null) controller.enabled = false;
        transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.up * .25f;
        if (bodyRenderer != null) bodyRenderer.material.color = new Color(.25f, .25f, .25f);
    }
}

public sealed class SandboxNpcHitbox : MonoBehaviour
{
    public bool IsHead { get; private set; }
    private SandboxNpc owner;
    public void Initialize(SandboxNpc npc, bool head) { owner = npc; IsHead = head; }
}

public sealed class SandboxNpcHealthTag : MonoBehaviour
{
    private SandboxNpc npc;
    private GUIStyle labelStyle;
    private void Awake() { npc = GetComponent<SandboxNpc>(); }
    private void OnGUI()
    {
        if (npc == null || Camera.main == null || SandboxGame.Instance == null || SandboxGame.Instance.CurrentScreen != SandboxGame.Screen.Playing) return;
        Vector3 projected = Camera.main.WorldToScreenPoint(npc.transform.position + Vector3.up * (npc.IsDead ? .45f : 2.25f));
        if (projected.z <= 0f) return;
        float x = projected.x, y = UnityEngine.Screen.height - projected.y;
        Color status = npc.IsDead ? Color.gray : npc.Health > 66f ? new Color(.2f,.95f,.28f) : npc.Health > 30f ? new Color(1f,.72f,.12f) : new Color(.95f,.16f,.13f);
        GUI.color = new Color(.02f,.025f,.03f,.9f); GUI.DrawTexture(new Rect(x-44f,y-5f,88f,32f),Texture2D.whiteTexture);
        GUI.color = new Color(.12f,.12f,.12f,1f); GUI.DrawTexture(new Rect(x-35f,y+17f,70f,6f),Texture2D.whiteTexture);
        GUI.color = status;
        float fill = npc.IsDead ? 0f : Mathf.Clamp01(npc.Health/100f);
        if (fill > 0f) GUI.DrawTexture(new Rect(x-35f,y+17f,70f*fill,6f),Texture2D.whiteTexture);
        if (labelStyle == null) { labelStyle = new GUIStyle(GUI.skin.label); labelStyle.alignment = TextAnchor.MiddleCenter; labelStyle.fontSize = 13; labelStyle.fontStyle = FontStyle.Bold; }
        labelStyle.normal.textColor = status;
        GUI.Label(new Rect(x-42f,y-5f,84f,20f),npc.IsDead ? "#"+npc.Id+" DEAD" : "#"+npc.Id+"  "+Mathf.CeilToInt(npc.Health)+" HP",labelStyle);
        GUI.color = Color.white;
    }
}
