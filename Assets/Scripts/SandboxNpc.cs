using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxNpc : MonoBehaviour
{
    public int Id { get; private set; }
    public float Health { get; private set; } = 100f;
    public bool IsDead { get; private set; }
    public bool InteractionOpen { get; set; }

    private CharacterController controller;
    private Transform player;
    private Transform leftArm, rightArm;
    private bool handsUp, following, fleeing;
    private float fleeTime, movementSpeed = 2.6f;
    private Renderer bodyRenderer;

    public void Initialize(int id, Material sharedBodyMaterial)
    {
        Id = id;
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = .32f;
        controller.center = new Vector3(0f, .9f, 0f);
        BuildCharacter();
        if (GetComponent<SandboxNpcHealthTag>() == null) gameObject.AddComponent<SandboxNpcHealthTag>();
        player = SandboxGame.Instance != null && SandboxGame.Instance.Player != null ? SandboxGame.Instance.Player.transform : null;
    }

    private static Material MakeMaterial(string name, Color color, float metallic = 0f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader);
        material.name = name;
        material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        return material;
    }

    private void BuildCharacter()
    {
        Material jacket = MakeMaterial("NPC olive field jacket", new Color(.20f, .25f, .17f));
        Material vest = MakeMaterial("NPC plate carrier", new Color(.10f, .13f, .10f));
        Material trousers = MakeMaterial("NPC field trousers", new Color(.24f, .25f, .20f));
        Material dark = MakeMaterial("NPC boots and gloves", new Color(.055f, .06f, .055f));
        Material skin = MakeMaterial("NPC skin", new Color(.48f, .32f, .23f));
        Material metal = MakeMaterial("NPC equipment metal", new Color(.18f, .19f, .16f), .4f);

        // Local meshes are created on the spawned NPC; no Blender export or missing Resources folder required.
        AddPart(PrimitiveType.Capsule, "Field jacket", new Vector3(0f, .96f, 0f), new Vector3(.57f, .66f, .34f), jacket, out bodyRenderer);
        AddPart(PrimitiveType.Cube, "Plate carrier", new Vector3(0f, 1.00f, .18f), new Vector3(.47f, .46f, .13f), vest, out _);
        AddPart(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.79f, 0f), new Vector3(.25f, .31f, .24f), skin, out _);
        AddPart(PrimitiveType.Sphere, "Tactical helmet", new Vector3(0f, 2.02f, -.015f), new Vector3(.29f, .16f, .27f), dark, out _);
        AddPart(PrimitiveType.Cube, "Helmet mount", new Vector3(0f, 1.99f, .24f), new Vector3(.21f, .055f, .045f), metal, out _);
        leftArm = AddPart(PrimitiveType.Capsule, "Left sleeve", new Vector3(-.43f, 1.06f, 0f), new Vector3(.20f, .56f, .21f), jacket, out _);
        rightArm = AddPart(PrimitiveType.Capsule, "Right sleeve", new Vector3(.43f, 1.06f, 0f), new Vector3(.20f, .56f, .21f), jacket, out _);
        AddPart(PrimitiveType.Capsule, "Left trouser leg", new Vector3(-.16f, .40f, 0f), new Vector3(.22f, .68f, .25f), trousers, out _);
        AddPart(PrimitiveType.Capsule, "Right trouser leg", new Vector3(.16f, .40f, 0f), new Vector3(.22f, .68f, .25f), trousers, out _);
        AddPart(PrimitiveType.Cube, "Left boot", new Vector3(-.16f, .09f, .08f), new Vector3(.24f, .16f, .37f), dark, out _);
        AddPart(PrimitiveType.Cube, "Right boot", new Vector3(.16f, .09f, .08f), new Vector3(.24f, .16f, .37f), dark, out _);
        for (int side = -1; side <= 1; side += 2)
        {
            AddPart(PrimitiveType.Cube, "Shoulder pad", new Vector3(side * .43f, 1.29f, .02f), new Vector3(.25f, .22f, .27f), vest, out _);
            AddPart(PrimitiveType.Cube, "Magazine pouch", new Vector3(side * .12f, .91f, .265f), new Vector3(.12f, .20f, .055f), dark, out _);
            AddPart(PrimitiveType.Cube, "Knee pad", new Vector3(side * .16f, .43f, .13f), new Vector3(.18f, .17f, .07f), vest, out _);
        }
        AddPart(PrimitiveType.Cube, "Chest strap", new Vector3(0f, 1.08f, .255f), new Vector3(.40f, .055f, .028f), metal, out _);
    }

    private Transform AddPart(PrimitiveType type, string partName, Vector3 localPosition, Vector3 scale, Material material, out Renderer renderer)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        renderer = part.GetComponent<Renderer>();
        renderer.material = material;
        return part.transform;
    }

    private void Update()
    {
        if (IsDead) return;
        if (player == null && SandboxGame.Instance != null && SandboxGame.Instance.Player != null)
            player = SandboxGame.Instance.Player.transform;
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance < 18f && !handsUp && Random.value < Time.deltaTime * .12f) OnThreat();
        if (fleeing && Time.time > fleeTime) fleeing = false;

        Vector3 direction = Vector3.zero;
        if (fleeing && distance > .1f) { direction = (transform.position - player.position).normalized; movementSpeed = 4.2f; }
        else if (following && distance > 2f) { direction = (player.position - transform.position).normalized; movementSpeed = 2.4f; }
        else movementSpeed = 2.6f;

        if (direction.sqrMagnitude > .01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 6f);
            controller.Move(direction * movementSpeed * Time.deltaTime);
        }
        controller.Move(Vector3.down * 2f * Time.deltaTime);
        UpdatePose();
    }

    private void UpdatePose()
    {
        if (leftArm == null || rightArm == null) return;
        leftArm.localRotation = Quaternion.Euler(handsUp ? -145f : 0f, 0f, 0f);
        rightArm.localRotation = Quaternion.Euler(handsUp ? -145f : 0f, 0f, 0f);
        leftArm.localPosition = handsUp ? new Vector3(-.32f, 1.40f, .10f) : new Vector3(-.43f, 1.06f, 0f);
        rightArm.localPosition = handsUp ? new Vector3(.32f, 1.40f, .10f) : new Vector3(.43f, 1.06f, 0f);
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
            case 2:
                following = false;
                fleeing = false;
                if (player != null) transform.position = player.position + player.forward * 2f;
                break;
            case 3: following = false; fleeing = false; handsUp = true; break;
            case 4: following = false; fleeing = false; break;
        }
    }

    public void TakeDamage(float amount, string source)
    {
        if (IsDead) return;
        Health = Mathf.Max(0f, Health - amount);
        if (source != "explosion") OnThreat();
        if (Health <= 0f) Die();
    }

    private void Die()
    {
        IsDead = true;
        handsUp = false;
        following = false;
        if (controller != null) controller.enabled = false;
        transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.up * .25f;
        if (bodyRenderer != null) bodyRenderer.material.color = new Color(.25f, .25f, .25f);
    }
}

public sealed class SandboxNpcHealthTag : MonoBehaviour
{
    private SandboxNpc npc;
    private GUIStyle labelStyle;

    private void Awake() { npc = GetComponent<SandboxNpc>(); }

    private void OnGUI()
    {
        if (npc == null || Camera.main == null || SandboxGame.Instance == null || SandboxGame.Instance.CurrentScreen != SandboxGame.Screen.Playing) return;
        Vector3 worldPosition = npc.transform.position + Vector3.up * (npc.IsDead ? .45f : 2.25f);
        Vector3 projected = Camera.main.WorldToScreenPoint(worldPosition);
        if (projected.z <= 0f) return;

        float x = projected.x;
        float y = UnityEngine.Screen.height - projected.y;
        GUI.color = new Color(.02f, .025f, .03f, .9f);
        GUI.DrawTexture(new Rect(x - 43f, y - 5f, 86f, 32f), Texture2D.whiteTexture);

        Color status = npc.IsDead ? Color.gray : npc.Health > 66f ? new Color(.2f, .95f, .28f) : npc.Health > 30f ? new Color(1f, .72f, .12f) : new Color(.95f, .16f, .13f);
        GUI.color = new Color(.12f, .12f, .12f, 1f);
        GUI.DrawTexture(new Rect(x - 35f, y + 17f, 70f, 6f), Texture2D.whiteTexture);
        GUI.color = status;
        float fill = npc.IsDead ? 0f : Mathf.Clamp01(npc.Health / 100f);
        if (fill > 0f) GUI.DrawTexture(new Rect(x - 35f, y + 17f, 70f * fill, 6f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontSize = 13;
            labelStyle.fontStyle = FontStyle.Bold;
        }
        labelStyle.normal.textColor = status;
        GUI.Label(new Rect(x - 41f, y - 5f, 82f, 20f), npc.IsDead ? "#" + npc.Id + "  DEAD" : "#" + npc.Id + "  " + Mathf.CeilToInt(npc.Health) + " HP", labelStyle);
        GUI.color = Color.white;
    }
}
