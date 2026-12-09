using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxNpc : MonoBehaviour
{
    public int Id { get; private set; }
    public float Health { get; private set; } = 100;
    public bool IsDead { get; private set; }
    public bool InteractionOpen { get; set; }

    private CharacterController controller;
    private Transform player;
    private Transform leftArm, rightArm;
    private bool handsUp, following, fleeing;
    private float fleeTime, movementSpeed = 2.6f;
    private Renderer bodyRenderer;

    public void Initialize(int id, Material bodyMaterial)
    {
        Id = id;
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = .32f;
        controller.center = new Vector3(0, .9f, 0);

        GameObject detailedModel = Resources.Load<GameObject>("Generated/Sandbox_NPC");
        if (detailedModel != null)
        {
            var model = Instantiate(detailedModel, transform, false);
            model.name = "Detailed NPC model";
            bodyRenderer = model.GetComponentInChildren<Renderer>();
        }
        else
        {
            AddPart(PrimitiveType.Capsule, new Vector3(0, .9f, 0), new Vector3(.72f, .9f, .48f), bodyMaterial, out bodyRenderer);
            AddPart(PrimitiveType.Sphere, new Vector3(0, 1.83f, 0), new Vector3(.38f, .38f, .38f), MakeColor(new Color(.76f, .61f, .48f)), out _);
            leftArm = AddPart(PrimitiveType.Capsule, new Vector3(-.48f, 1.12f, 0), new Vector3(.22f, .55f, .22f), bodyMaterial, out _);
            rightArm = AddPart(PrimitiveType.Capsule, new Vector3(.48f, 1.12f, 0), new Vector3(.22f, .55f, .22f), bodyMaterial, out _);
        }

        player = SandboxGame.Instance.Player != null ? SandboxGame.Instance.Player.transform : null;
    }

    private Material MakeColor(Color c)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader);
        material.color = c;
        return material;
    }

    private Transform AddPart(PrimitiveType type, Vector3 localPos, Vector3 scale, Material material, out Renderer renderer)
    {
        var part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = scale;
        var col = part.GetComponent<Collider>();
        if (col != null) Destroy(col);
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
        if (distance < 18f && !handsUp && Random.value < Time.deltaTime * .12f) fleeing = true;
        if (fleeing && Time.time > fleeTime) fleeing = false;

        Vector3 direction = Vector3.zero;
        if (fleeing && distance > .1f) { direction = (transform.position - player.position).normalized; movementSpeed = 4.2f; }
        else if (following && distance > 2f) { direction = (player.position - transform.position).normalized; movementSpeed = 2.4f; }
        else movementSpeed = 2.6f;

        if (direction.sqrMagnitude > .01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 6);
            controller.Move(direction * movementSpeed * Time.deltaTime);
        }
        controller.Move(Vector3.down * 2f * Time.deltaTime);
        UpdatePose();
    }

    private void UpdatePose()
    {
        if (leftArm == null || rightArm == null) return;
        leftArm.localRotation = Quaternion.Euler(handsUp ? -145 : 0, 0, 0);
        rightArm.localRotation = Quaternion.Euler(handsUp ? -145 : 0, 0, 0);
        leftArm.localPosition = handsUp ? new Vector3(-.32f, 1.43f, .12f) : new Vector3(-.48f, 1.12f, 0);
        rightArm.localPosition = handsUp ? new Vector3(.32f, 1.43f, .12f) : new Vector3(.48f, 1.12f, 0);
    }

    public void OnThreat()
    {
        if (IsDead) return;
        if (Random.value < .58f) { fleeing = true; fleeTime = Time.time + 6f; }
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
        Health = Mathf.Max(0, Health - amount);
        if (source != "explosion") OnThreat();
        if (Health <= 0) Die();
    }

    private void Die()
    {
        IsDead = true;
        handsUp = false;
        following = false;
        controller.enabled = false;
        transform.rotation = Quaternion.Euler(90, transform.eulerAngles.y, 0);
        transform.position += Vector3.up * .25f;
        if (bodyRenderer != null) bodyRenderer.material.color = new Color(.25f, .25f, .25f);
    }
}
