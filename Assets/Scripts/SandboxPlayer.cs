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
    private Transform viewModelRoot;
    private AudioSource audioSource;
    private AudioClip gunshotClip;
    private float pitch, verticalVelocity, nextShot, recoil, walkPhase;
    private int weaponIndex, ammo = 30, magazineSize = 30;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = .34f;
        controller.center = new Vector3(0f, .9f, 0f);

        GameObject cameraObject = new GameObject("Player Camera");
        cameraObject.transform.SetParent(transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        view = cameraObject.AddComponent<Camera>();
        view.fieldOfView = 78f;
        view.nearClipPlane = .03f;
        view.tag = "MainCamera";

        viewModelRoot = new GameObject("First Person Arms and Weapon").transform;
        viewModelRoot.SetParent(view.transform, false);
        BuildViewModel();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = .8f;
        gunshotClip = CreateGunshotClip();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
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
            for (int i = 0; i < weapons.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Equip(i);
        }
        UpdateCameraMotion();
    }

    private void Move()
    {
        float speed = Input.GetKey(KeyCode.LeftShift) ? 8f : 5f;
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        Vector3 movement = transform.right * input.x + transform.forward * input.z;
        if (movement.sqrMagnitude > 1f) movement.Normalize();
        if (controller.isGrounded)
        {
            verticalVelocity = -1f;
            if (Input.GetKeyDown(KeyCode.Space)) verticalVelocity = 7f;
        }
        verticalVelocity -= 20f * Time.deltaTime;
        controller.Move((movement * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        walkPhase += input.sqrMagnitude * Time.deltaTime * (Input.GetKey(KeyCode.LeftShift) ? 13f : 9f);
    }

    private void UpdateCameraMotion()
    {
        if (view == null) return;
        recoil = Mathf.Lerp(recoil, 0f, Time.deltaTime * 8f);
        float moving = Mathf.Clamp01(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).magnitude);
        float bob = moving * Mathf.Sin(walkPhase) * .014f;
        float sway = moving * Mathf.Cos(walkPhase * .5f) * .01f;
        view.transform.localRotation = Quaternion.Euler(pitch + recoil + Mathf.Sin(Time.time * 17f) * moving * .10f, 0f, 0f);
        if (viewModelRoot == null) return;
        Vector3 wantedPosition = new Vector3(.26f + sway, -.23f + bob, .55f);
        viewModelRoot.localPosition = Vector3.Lerp(viewModelRoot.localPosition, wantedPosition, Time.deltaTime * 12f);
        viewModelRoot.localRotation = Quaternion.Slerp(viewModelRoot.localRotation, Quaternion.Euler(-bob * 90f, sway * 100f, -sway * 100f), Time.deltaTime * 12f);
    }

    private static Material CreateMaterial(string name, Color color, float metallic = 0f)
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

    private static GameObject AddViewPart(Transform parent, PrimitiveType shape, string partName, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        part.GetComponent<Renderer>().material = material;
        return part;
    }

    private void BuildViewModel()
    {
        if (viewModelRoot == null) return;
        for (int i = viewModelRoot.childCount - 1; i >= 0; i--) Destroy(viewModelRoot.GetChild(i).gameObject);

        // Built-in mesh parts make this visible immediately; it does not depend on running Blender.
        Material sleeve = CreateMaterial("Viewmodel olive sleeves", new Color(.20f, .24f, .16f));
        Material glove = CreateMaterial("Viewmodel dark gloves", new Color(.055f, .065f, .06f));
        Material metal = CreateMaterial("Viewmodel gun steel", new Color(.13f, .15f, .16f), .68f);
        Material polymer = CreateMaterial("Viewmodel black polymer", new Color(.07f, .08f, .07f));
        Material wood = CreateMaterial("Viewmodel walnut", new Color(.27f, .13f, .06f));
        Material brass = CreateMaterial("Viewmodel brass", new Color(.55f, .36f, .12f), .48f);

        AddViewPart(viewModelRoot, PrimitiveType.Capsule, "Left sleeve", new Vector3(-.39f, -.34f, -.08f), new Vector3(.19f, .20f, .50f), sleeve);
        AddViewPart(viewModelRoot, PrimitiveType.Capsule, "Right sleeve", new Vector3(.39f, -.31f, .02f), new Vector3(.19f, .20f, .50f), sleeve);
        AddViewPart(viewModelRoot, PrimitiveType.Cube, "Left glove palm", new Vector3(-.24f, -.23f, .19f), new Vector3(.16f, .10f, .19f), glove);
        AddViewPart(viewModelRoot, PrimitiveType.Cube, "Right glove palm", new Vector3(.24f, -.21f, .25f), new Vector3(.16f, .10f, .19f), glove);
        for (int finger = 0; finger < 4; finger++)
        {
            float offset = (finger - 1.5f) * .034f;
            AddViewPart(viewModelRoot, PrimitiveType.Capsule, "Left glove finger " + finger, new Vector3(-.24f + offset, -.23f, .30f), new Vector3(.035f, .035f, .11f), glove);
            AddViewPart(viewModelRoot, PrimitiveType.Capsule, "Right glove finger " + finger, new Vector3(.24f + offset, -.21f, .36f), new Vector3(.035f, .035f, .11f), glove);
        }

        Transform gun = new GameObject("Visible " + weapons[weaponIndex]).transform;
        gun.SetParent(viewModelRoot, false);
        gun.localPosition = new Vector3(.06f, -.13f, .38f);
        bool pistol = weaponIndex == 1 || weaponIndex == 2;
        float size = weaponIndex == 4 || weaponIndex == 5 ? 1.25f : pistol ? .72f : 1f;
        gun.localScale = Vector3.one * size;

        if (pistol)
        {
            AddViewPart(gun, PrimitiveType.Cube, "Pistol slide", new Vector3(0, .04f, .04f), new Vector3(.17f, .13f, .31f), metal);
            AddViewPart(gun, PrimitiveType.Cube, "Pistol grip", new Vector3(0, -.10f, -.08f), new Vector3(.13f, .19f, .12f), polymer);
            GameObject pistolBarrel = AddViewPart(gun, PrimitiveType.Cylinder, "Pistol barrel", new Vector3(0, .04f, .23f), new Vector3(.045f, .045f, .25f), metal);
            pistolBarrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddViewPart(gun, PrimitiveType.Cube, "Pistol front sight", new Vector3(0, .12f, .17f), new Vector3(.025f, .04f, .025f), brass);
        }
        else if (weaponIndex == 4)
        {
            GameObject tube = AddViewPart(gun, PrimitiveType.Cylinder, "Rocket launcher tube", new Vector3(0, 0f, .18f), new Vector3(.23f, .23f, .78f), polymer);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddViewPart(gun, PrimitiveType.Cylinder, "Rocket nose", new Vector3(0, 0f, .62f), new Vector3(.17f, .17f, .24f), brass).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddViewPart(gun, PrimitiveType.Cube, "Launcher grip", new Vector3(0, -.18f, -.12f), new Vector3(.11f, .18f, .12f), polymer);
        }
        else
        {
            AddViewPart(gun, PrimitiveType.Cube, "Rifle receiver", Vector3.zero, new Vector3(.20f, .15f, .39f), metal);
            AddViewPart(gun, PrimitiveType.Cube, "Top cover", new Vector3(0, .082f, -.015f), new Vector3(.18f, .035f, .29f), weaponIndex == 0 ? wood : polymer);
            GameObject barrel = AddViewPart(gun, PrimitiveType.Cylinder, "Rifle barrel", new Vector3(0, .01f, .35f), new Vector3(.045f, .045f, .58f), metal);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            AddViewPart(gun, PrimitiveType.Cube, "Handguard", new Vector3(0, -.015f, .22f), new Vector3(.16f, .105f, .22f), weaponIndex == 0 ? wood : polymer);
            AddViewPart(gun, PrimitiveType.Cube, "Stock", new Vector3(0, .01f, -.34f), new Vector3(.13f, .13f, .27f), weaponIndex == 0 ? wood : polymer);
            AddViewPart(gun, PrimitiveType.Cube, "Grip", new Vector3(0, -.14f, -.06f), new Vector3(.09f, .19f, .10f), polymer);
            AddViewPart(gun, PrimitiveType.Cube, "Magazine", new Vector3(0, -.17f, .08f), new Vector3(.115f, .24f, .10f), polymer);
            AddViewPart(gun, PrimitiveType.Cube, "Rear sight", new Vector3(0, .13f, -.19f), new Vector3(.045f, .06f, .03f), brass);
            if (weaponIndex == 3)
                AddViewPart(gun, PrimitiveType.Cylinder, "Sniper scope", new Vector3(0, .19f, -.01f), new Vector3(.075f, .075f, .27f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            if (weaponIndex == 5)
            {
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    GameObject rotary = AddViewPart(gun, PrimitiveType.Cylinder, "Minigun barrel " + i, new Vector3(Mathf.Cos(angle) * .07f, Mathf.Sin(angle) * .07f, .52f), new Vector3(.025f, .025f, .60f), metal);
                    rotary.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            if (weaponIndex == 6)
                AddViewPart(gun, PrimitiveType.Cube, "Shotgun pump", new Vector3(0, -.07f, .22f), new Vector3(.18f, .08f, .20f), polymer);
        }
    }

    private static AudioClip CreateGunshotClip()
    {
        const int sampleRate = 22050;
        const int sampleCount = 6600;
        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Exp(-t * 35f);
            float low = Mathf.Sin(2f * Mathf.PI * (95f - t * 38f) * t) * .45f;
            float crack = (Random.value * 2f - 1f) * .42f;
            samples[i] = (low + crack) * envelope;
        }
        AudioClip clip = AudioClip.Create("Procedural gunshot", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void Fire()
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + cooldown[weaponIndex];
        if (weaponIndex != 4 && ammo <= 0) { Reload(); return; }
        if (weaponIndex != 4) ammo--;
        if (audioSource != null && gunshotClip != null) audioSource.PlayOneShot(gunshotClip, weaponIndex == 4 ? .95f : .65f);
        recoil += weaponIndex == 3 ? 2.8f : weaponIndex == 4 ? 3.5f : .8f;

        int pellets = weaponIndex == 6 ? 8 : 1;
        for (int i = 0; i < pellets; i++)
        {
            Vector3 direction = view.transform.forward;
            if (weaponIndex == 6) direction = Quaternion.Euler(Random.Range(-4f, 4f), Random.Range(-4f, 4f), 0f) * direction;
            float range = weaponIndex == 3 ? 180f : 100f;
            if (Physics.Raycast(view.transform.position, direction, out RaycastHit hit, range))
            {
                SandboxNpc npc = hit.collider.GetComponentInParent<SandboxNpc>();
                if (npc != null) npc.TakeDamage(damage[weaponIndex], weaponIndex == 3 ? "sniper" : "gun");
                if (weaponIndex == 4) Explode(hit.point, 8f, damage[weaponIndex]);
            }
            else if (weaponIndex == 4) Explode(view.transform.position + direction * 45f, 8f, damage[weaponIndex]);
        }
    }

    private void Equip(int index)
    {
        weaponIndex = index;
        WeaponName = weapons[index];
        magazineSize = index == 5 ? 100 : index == 3 ? 5 : index == 4 ? 1 : index == 6 ? 8 : 30;
        ammo = magazineSize;
        BuildViewModel();
    }

    private void Reload()
    {
        magazineSize = weaponIndex == 5 ? 100 : weaponIndex == 3 ? 5 : weaponIndex == 4 ? 1 : weaponIndex == 6 ? 8 : 30;
        ammo = magazineSize;
    }

    public SandboxNpc GetAimedNpc()
    {
        if (view != null && Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 80f))
            return hit.collider.GetComponentInParent<SandboxNpc>();
        return null;
    }

    private void ThrowGrenade()
    {
        GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "Grenade";
        grenade.transform.position = view.transform.position + view.transform.forward * .8f;
        grenade.transform.localScale = Vector3.one * .25f;
        grenade.GetComponent<Renderer>().material.color = new Color(.2f, .25f, .16f);
        Rigidbody body = grenade.AddComponent<Rigidbody>();
        body.mass = .5f;
        body.AddForce(view.transform.forward * 9f + Vector3.up * 4f, ForceMode.VelocityChange);
        grenade.AddComponent<SandboxGrenade>();
    }

    public static void Explode(Vector3 position, float radius, float damageAmount)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Explosion";
        flash.transform.position = position;
        flash.transform.localScale = Vector3.one * .3f;
        flash.GetComponent<Renderer>().material.color = new Color(1f, .42f, .08f);
        Destroy(flash, .25f);
        foreach (Collider col in Physics.OverlapSphere(position, radius))
        {
            SandboxNpc npc = col.GetComponentInParent<SandboxNpc>();
            if (npc == null) continue;
            float distance = Vector3.Distance(position, npc.transform.position);
            npc.TakeDamage(Mathf.RoundToInt(damageAmount * (1f - Mathf.Clamp01(distance / radius))), "explosion");
        }
    }
}

public sealed class SandboxGrenade : MonoBehaviour
{
    private float fuse = 2.2f;
    private void Update()
    {
        fuse -= Time.deltaTime;
        if (fuse <= 0f)
        {
            SandboxPlayer.Explode(transform.position, 9f, 100f);
            Destroy(gameObject);
        }
    }
}
