using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxPlayer : MonoBehaviour
{
    public string WeaponName { get; private set; } = "AK-47";
    public string AmmoText { get { return ammo + " / " + magazineSize; } }

    private readonly string[] weapons = { "AK-47", "Glock", "Desert Eagle", "Sniper Rifle", "RPG", "Minigun", "Shotgun" };
    private readonly int[] damage = { 24, 20, 42, 90, 120, 12, 55 };
    private readonly float[] cooldown = { .12f, .25f, .42f, .8f, 1.1f, .055f, .65f };
    private CharacterController controller;
    private Camera view;
    private Transform viewModelRoot, gunRoot, leftArm, rightArm, leftHand, rightHand;
    private AudioSource audioSource;
    private AudioClip gunshotClip;
    private float pitch, verticalVelocity, nextShot, recoil, walkPhase, shotKick, reloadTimer;
    private int weaponIndex, ammo = 30, magazineSize = 30;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = .34f; controller.center = new Vector3(0f, .9f, 0f);
        GameObject cameraObject = new GameObject("Player Camera");
        cameraObject.transform.SetParent(transform, false); cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        view = cameraObject.AddComponent<Camera>(); view.fieldOfView = 78f; view.nearClipPlane = .03f; view.tag = "MainCamera";
        viewModelRoot = new GameObject("First Person Arms and Weapon").transform;
        viewModelRoot.SetParent(view.transform, false);
        BuildViewModel();
        audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false; audioSource.spatialBlend = 0f; audioSource.volume = .8f;
        gunshotClip = CreateGunshotClip();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    private void Update()
    {
        if (SandboxGame.Instance == null || SandboxGame.Instance.CurrentScreen != SandboxGame.Screen.Playing) return;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0f, Input.GetAxis("Mouse X") * 2.2f, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.2f, -82f, 82f);
            Move();
            if (Input.GetMouseButton(0)) Fire();
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if (Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
            for (int i = 0; i < weapons.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Equip(i);
        }
        UpdateMotion();
    }

    private void Move()
    {
        float speed = Input.GetKey(KeyCode.LeftShift) ? 8f : 5f;
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        Vector3 movement = transform.right * input.x + transform.forward * input.z;
        if (movement.sqrMagnitude > 1f) movement.Normalize();
        if (controller.isGrounded) { verticalVelocity = -1f; if (Input.GetKeyDown(KeyCode.Space)) verticalVelocity = 7f; }
        verticalVelocity -= 20f * Time.deltaTime;
        controller.Move((movement * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        walkPhase += input.sqrMagnitude * Time.deltaTime * (Input.GetKey(KeyCode.LeftShift) ? 13f : 9f);
    }

    private void UpdateMotion()
    {
        recoil = Mathf.Lerp(recoil, 0f, Time.deltaTime * 8f);
        shotKick = Mathf.Lerp(shotKick, 0f, Time.deltaTime * 14f);
        reloadTimer = Mathf.Max(0f, reloadTimer - Time.deltaTime);
        float moving = Mathf.Clamp01(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).magnitude);
        float bob = moving * Mathf.Sin(walkPhase) * .014f;
        float sway = moving * Mathf.Cos(walkPhase * .5f) * .01f;
        view.transform.localRotation = Quaternion.Euler(pitch + recoil + Mathf.Sin(Time.time * 17f) * moving * .1f, 0f, 0f);
        if (viewModelRoot != null)
        {
            Vector3 position = new Vector3(.20f + sway, -.20f + bob - shotKick * .008f, .52f - shotKick * .015f);
            viewModelRoot.localPosition = Vector3.Lerp(viewModelRoot.localPosition, position, Time.deltaTime * 14f);
            viewModelRoot.localRotation = Quaternion.Slerp(viewModelRoot.localRotation, Quaternion.Euler(-bob * 90f - shotKick * 3f, sway * 100f, -sway * 100f), Time.deltaTime * 12f);
        }
        if (gunRoot != null && reloadTimer > 0f)
        {
            float phase = 1f - reloadTimer / .65f;
            gunRoot.localRotation = Quaternion.Euler(Mathf.Sin(phase * Mathf.PI) * 55f, 0f, Mathf.Sin(phase * Mathf.PI) * 8f);
        }
        else if (gunRoot != null) gunRoot.localRotation = Quaternion.Slerp(gunRoot.localRotation, Quaternion.identity, Time.deltaTime * 14f);
    }

    private static Material Mat(string name, Color color, float metallic = 0f)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        Material material = new Material(shader); material.name = name; material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        return material;
    }

    private static GameObject Part(Transform parent, PrimitiveType shape, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(shape); part.name = name; part.transform.SetParent(parent, false);
        part.transform.localPosition = pos; part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>(); if (collider != null) Destroy(collider);
        part.GetComponent<Renderer>().material = mat; return part;
    }

    private void BuildViewModel()
    {
        if (viewModelRoot == null) return;
        for (int i = viewModelRoot.childCount - 1; i >= 0; i--) Destroy(viewModelRoot.GetChild(i).gameObject);
        Material sleeve = Mat("Olive uniform", new Color(.20f, .24f, .16f));
        Material glove = Mat("Black gloves", new Color(.055f, .065f, .06f));
        Material metal = Mat("Gun steel", new Color(.13f, .15f, .16f), .68f);
        Material polymer = Mat("Gun polymer", new Color(.07f, .08f, .07f));
        Material wood = Mat("Rifle wood", new Color(.27f, .13f, .06f));
        Material brass = Mat("Brass", new Color(.55f, .36f, .12f), .48f);

        // The forearms end directly inside the palms; palms grip the fore-end and pistol grip.
        leftArm = Part(viewModelRoot, PrimitiveType.Capsule, "Left forearm", new Vector3(-.34f, -.34f, .02f), new Vector3(.17f, .18f, .42f), sleeve).transform;
        rightArm = Part(viewModelRoot, PrimitiveType.Capsule, "Right forearm", new Vector3(.34f, -.30f, .02f), new Vector3(.17f, .18f, .42f), sleeve).transform;
        leftHand = Part(viewModelRoot, PrimitiveType.Sphere, "Left glove palm", new Vector3(-.20f, -.22f, .24f), new Vector3(.13f, .085f, .16f), glove).transform;
        rightHand = Part(viewModelRoot, PrimitiveType.Sphere, "Right glove palm", new Vector3(.20f, -.20f, .19f), new Vector3(.13f, .085f, .16f), glove).transform;
        for (int f = 0; f < 4; f++)
        {
            float x = (f - 1.5f) * .027f;
            Part(leftHand, PrimitiveType.Capsule, "Left finger " + f, new Vector3(x, 0f, .66f), new Vector3(.22f, .30f, .56f), glove);
            Part(rightHand, PrimitiveType.Capsule, "Right finger " + f, new Vector3(x, 0f, .66f), new Vector3(.22f, .30f, .56f), glove);
        }

        gunRoot = new GameObject("Weapon - " + weapons[weaponIndex]).transform;
        gunRoot.SetParent(viewModelRoot, false); gunRoot.localPosition = new Vector3(.08f, -.10f, .36f);
        bool pistol = weaponIndex == 1 || weaponIndex == 2;
        float size = weaponIndex == 4 || weaponIndex == 5 ? 1.22f : pistol ? .76f : 1f;
        gunRoot.localScale = Vector3.one * size;
        if (pistol)
        {
            Part(gunRoot, PrimitiveType.Cube, "Pistol slide", new Vector3(0, .04f, .04f), new Vector3(.17f, .13f, .31f), metal);
            Part(gunRoot, PrimitiveType.Cube, "Pistol grip", new Vector3(0, -.10f, -.08f), new Vector3(.13f, .19f, .12f), polymer);
            Part(gunRoot, PrimitiveType.Cylinder, "Pistol barrel", new Vector3(0, .04f, .23f), new Vector3(.045f, .045f, .25f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else if (weaponIndex == 4)
        {
            Part(gunRoot, PrimitiveType.Cylinder, "Launcher tube", new Vector3(0, 0f, .20f), new Vector3(.23f, .23f, .78f), polymer).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(gunRoot, PrimitiveType.Cylinder, "Rocket nose", new Vector3(0, 0f, .63f), new Vector3(.16f, .16f, .24f), brass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else
        {
            Part(gunRoot, PrimitiveType.Cube, "Receiver", Vector3.zero, new Vector3(.20f, .15f, .39f), metal);
            Part(gunRoot, PrimitiveType.Cube, "Top cover", new Vector3(0, .082f, -.015f), new Vector3(.18f, .035f, .29f), weaponIndex == 0 ? wood : polymer);
            Part(gunRoot, PrimitiveType.Cylinder, "Barrel", new Vector3(0, .01f, .35f), new Vector3(.045f, .045f, .58f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Part(gunRoot, PrimitiveType.Cube, "Handguard", new Vector3(0, -.015f, .22f), new Vector3(.16f, .105f, .22f), weaponIndex == 0 ? wood : polymer);
            Part(gunRoot, PrimitiveType.Cube, "Stock", new Vector3(0, .01f, -.34f), new Vector3(.13f, .13f, .27f), weaponIndex == 0 ? wood : polymer);
            Part(gunRoot, PrimitiveType.Cube, "Grip", new Vector3(0, -.14f, -.06f), new Vector3(.09f, .19f, .10f), polymer);
            Part(gunRoot, PrimitiveType.Cube, "Magazine", new Vector3(0, -.17f, .08f), new Vector3(.115f, .24f, .10f), polymer);
            Part(gunRoot, PrimitiveType.Cube, "Front sight", new Vector3(0, .13f, .32f), new Vector3(.03f, .07f, .03f), brass);
            if (weaponIndex == 3) Part(gunRoot, PrimitiveType.Cylinder, "Scope", new Vector3(0, .19f, -.01f), new Vector3(.075f, .075f, .27f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (weaponIndex == 5)
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Part(gunRoot, PrimitiveType.Cylinder, "Minigun barrel " + i, new Vector3(Mathf.Cos(a) * .07f, Mathf.Sin(a) * .07f, .52f), new Vector3(.025f, .025f, .60f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
        }
        // Move the support hand to the front grip and firing hand to the stock grip for consistent alignment.
        leftHand.localPosition = new Vector3(-.20f, -.22f, .24f);
        rightHand.localPosition = new Vector3(.20f, -.20f, .19f);
    }

    private static AudioClip CreateGunshotClip()
    {
        const int rate = 22050, count = 6600;
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate, envelope = Mathf.Exp(-t * 35f);
            samples[i] = (Mathf.Sin(2f * Mathf.PI * (95f - t * 38f) * t) * .45f + (Random.value * 2f - 1f) * .42f) * envelope;
        }
        AudioClip clip = AudioClip.Create("Procedural gunshot", count, 1, rate, false); clip.SetData(samples, 0); return clip;
    }

    private void Fire()
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + cooldown[weaponIndex];
        if (weaponIndex != 4 && ammo <= 0) { Reload(); return; }
        if (weaponIndex != 4) ammo--;
        if (audioSource != null && gunshotClip != null) audioSource.PlayOneShot(gunshotClip, weaponIndex == 4 ? .95f : .65f);
        float kick = weaponIndex == 3 ? 2.8f : weaponIndex == 4 ? 3.5f : .8f;
        recoil += kick; shotKick = 1f;

        int pellets = weaponIndex == 6 ? 8 : 1;
        for (int i = 0; i < pellets; i++)
        {
            Vector3 dir = view.transform.forward;
            if (weaponIndex == 6) dir = Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(-4f, 4f), 0f) * dir;
            if (Physics.Raycast(view.transform.position, dir, out RaycastHit hit, weaponIndex == 3 ? 180f : 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                SandboxNpc npc = hit.collider.GetComponentInParent<SandboxNpc>();
                if (npc != null) npc.TakeDamage(damage[weaponIndex], weaponIndex == 3 ? "sniper" : "gun", hit.collider);
                if (weaponIndex == 4) Explode(hit.point, 8f, damage[weaponIndex]);
            }
            else if (weaponIndex == 4) Explode(view.transform.position + dir * 45f, 8f, damage[weaponIndex]);
        }
    }

    private void Equip(int index)
    {
        weaponIndex = index; WeaponName = weapons[index];
        magazineSize = index == 5 ? 100 : index == 3 ? 5 : index == 4 ? 1 : index == 6 ? 8 : 30;
        ammo = magazineSize; BuildViewModel();
    }

    private void Reload()
    {
        magazineSize = weaponIndex == 5 ? 100 : weaponIndex == 3 ? 5 : weaponIndex == 4 ? 1 : weaponIndex == 6 ? 8 : 30;
        ammo = magazineSize; reloadTimer = .65f;
    }

    public SandboxNpc GetAimedNpc()
    {
        if (view != null && Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            return hit.collider.GetComponentInParent<SandboxNpc>();
        return null;
    }

    private void ThrowGrenade()
    {
        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere); grenade.name = "Grenade";
        grenade.transform.position = view.transform.position + view.transform.forward * .8f; grenade.transform.localScale = Vector3.one * .25f;
        grenade.GetComponent<Renderer>().material.color = new Color(.2f, .25f, .16f);
        Rigidbody body = grenade.AddComponent<Rigidbody>(); body.mass = .5f;
        body.AddForce(view.transform.forward * 9f + Vector3.up * 4f, ForceMode.VelocityChange); grenade.AddComponent<SandboxGrenade>();
    }

    public static void Explode(Vector3 pos, float radius, float damageAmount)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere); flash.name = "Explosion";
        flash.transform.position = pos; flash.transform.localScale = Vector3.one * .3f;
        flash.GetComponent<Renderer>().material.color = new Color(1f, .42f, .08f); Destroy(flash, .25f);
        foreach (Collider col in Physics.OverlapSphere(pos, radius))
        {
            SandboxNpc npc = col.GetComponentInParent<SandboxNpc>();
            if (npc == null) continue;
            float d = Vector3.Distance(pos, npc.transform.position);
            npc.TakeDamage(Mathf.RoundToInt(damageAmount * (1f - Mathf.Clamp01(d / radius))), "explosion", col);
        }
    }
}

public sealed class SandboxGrenade : MonoBehaviour
{
    private float fuse = 2.2f;
    private void Update() { fuse -= Time.deltaTime; if (fuse <= 0f) { SandboxPlayer.Explode(transform.position, 9f, 100f); Destroy(gameObject); } }
}
