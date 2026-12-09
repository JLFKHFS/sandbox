using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxPlayer : MonoBehaviour
{
    public string WeaponName { get; private set; } = "AK-47";
    public string AmmoText { get { return ammo + " / " + magazineSize; } }

    private readonly string[] weapons = { "AK-47", "Glock", "Desert Eagle", "Sniper Rifle", "RPG", "Minigun", "Shotgun" };
    private readonly string[] modelKeys = { "AK_47", "Glock", "Desert_Eagle", "Sniper_Rifle", "RPG", "Minigun", "Shotgun" };
    private readonly int[] damage = { 24, 20, 42, 90, 120, 12, 55 };
    private readonly float[] cooldown = { .12f, .25f, .42f, .8f, 1.1f, .055f, .65f };

    private CharacterController controller;
    private Camera view;
    private Transform viewModelRoot;
    private GameObject currentViewModel;
    private float pitch, verticalVelocity, nextShot;
    private float recoilPitch, recoilYaw, walkPhase;
    private int weaponIndex, ammo = 30, magazineSize = 30;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = .34f;
        controller.center = new Vector3(0, .9f, 0);

        var cam = new GameObject("Player Camera");
        cam.transform.SetParent(transform);
        cam.transform.localPosition = new Vector3(0, 1.62f, 0);
        view = cam.AddComponent<Camera>();
        view.fieldOfView = 78;
        view.tag = "MainCamera";
        viewModelRoot = new GameObject("First Person Viewmodel").transform;
        viewModelRoot.SetParent(view.transform, false);
        BuildViewModel();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (SandboxGame.Instance == null || SandboxGame.Instance.CurrentScreen != SandboxGame.Screen.Playing) return;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * 2.2f, 0);
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2.2f, -82, 82);
            Move();
            if (Input.GetMouseButton(0)) Fire();
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if (Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
            for (int i = 0; i < weapons.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Equip(i);
        }
        UpdateCameraAndViewmodel();
    }

    private void Move()
    {
        float speed = Input.GetKey(KeyCode.LeftShift) ? 8f : 5f;
        Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        Vector3 move = transform.right * input.x + transform.forward * input.z;
        if (move.sqrMagnitude > 1) move.Normalize();
        if (controller.isGrounded)
        {
            verticalVelocity = -1f;
            if (Input.GetKeyDown(KeyCode.Space)) verticalVelocity = 7f;
        }
        verticalVelocity -= 20f * Time.deltaTime;
        controller.Move((move * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
        walkPhase += input.sqrMagnitude * Time.deltaTime * (Input.GetKey(KeyCode.LeftShift) ? 13f : 9f);
    }

    private void UpdateCameraAndViewmodel()
    {
        recoilPitch = Mathf.Lerp(recoilPitch, 0, Time.deltaTime * 8f);
        recoilYaw = Mathf.Lerp(recoilYaw, 0, Time.deltaTime * 10f);
        view.transform.localRotation = Quaternion.Euler(pitch + recoilPitch, recoilYaw, 0);
        if (viewModelRoot == null) return;

        float moving = Mathf.Clamp01(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).magnitude);
        float bob = moving * Mathf.Sin(walkPhase) * .012f;
        float side = moving * Mathf.Cos(walkPhase * .5f) * .009f;
        Vector3 targetPosition = new Vector3(.24f + side, -.22f + bob, .48f);
        Quaternion targetRotation = Quaternion.Euler(-bob * 90f, side * 110f, -side * 100f);
        viewModelRoot.localPosition = Vector3.Lerp(viewModelRoot.localPosition, targetPosition, Time.deltaTime * 12f);
        viewModelRoot.localRotation = Quaternion.Slerp(viewModelRoot.localRotation, targetRotation, Time.deltaTime * 12f);
    }

    private void Fire()
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + cooldown[weaponIndex];
        if (weaponIndex != 4 && ammo <= 0) { Reload(); return; }
        if (weaponIndex != 4) ammo--;

        float strength = weaponIndex == 3 ? 2.6f : weaponIndex == 4 ? 3f : weaponIndex == 5 ? .22f : .8f;
        recoilPitch += strength;
        recoilYaw += UnityEngine.Random.Range(-strength * .28f, strength * .28f);
        int pellets = weaponIndex == 6 ? 8 : 1;
        for (int i = 0; i < pellets; i++)
        {
            Vector3 direction = view.transform.forward;
            if (weaponIndex == 6)
                direction = Quaternion.Euler(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-4f, 4f), 0) * direction;
            float distance = weaponIndex == 3 ? 180f : 100f;
            if (Physics.Raycast(view.transform.position, direction, out RaycastHit hit, distance))
            {
                var npc = hit.collider.GetComponentInParent<SandboxNpc>();
                if (npc != null) npc.TakeDamage(damage[weaponIndex], weaponIndex == 3 ? "sniper" : "gun");
                if (weaponIndex == 4) Explode(hit.point, 8f, damage[weaponIndex]);
            }
            else if (weaponIndex == 4) Explode(view.transform.position + direction * 45f, 8f, damage[weaponIndex]);
        }
    }

    private void BuildViewModel()
    {
        if (currentViewModel != null) Destroy(currentViewModel);
        GameObject asset = Resources.Load<GameObject>("Generated/ViewModel_" + modelKeys[weaponIndex]);
        // The procedural Blender exports supply detailed arms and weapon meshes. Gameplay still works before assets are generated.
        if (asset != null) currentViewModel = Instantiate(asset, viewModelRoot, false);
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
        if (Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 80f))
            return hit.collider.GetComponentInParent<SandboxNpc>();
        return null;
    }

    private void ThrowGrenade()
    {
        var grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "Grenade";
        grenade.transform.position = view.transform.position + view.transform.forward * .8f;
        grenade.transform.localScale = Vector3.one * .25f;
        grenade.GetComponent<Renderer>().material.color = new Color(.2f, .25f, .16f);
        var body = grenade.AddComponent<Rigidbody>();
        body.mass = .5f;
        body.AddForce(view.transform.forward * 9f + Vector3.up * 4f, ForceMode.VelocityChange);
        grenade.AddComponent<SandboxGrenade>();
    }

    public static void Explode(Vector3 pos, float radius, float damageAmount)
    {
        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Explosion";
        flash.transform.position = pos;
        flash.transform.localScale = Vector3.one * .3f;
        flash.GetComponent<Renderer>().material.color = new Color(1f, .42f, .08f);
        Destroy(flash, .25f);
        foreach (var col in Physics.OverlapSphere(pos, radius))
        {
            var npc = col.GetComponentInParent<SandboxNpc>();
            if (npc == null) continue;
            float d = Vector3.Distance(pos, npc.transform.position);
            npc.TakeDamage(Mathf.RoundToInt(damageAmount * (1 - Mathf.Clamp01(d / radius))), "explosion");
        }
    }
}

public sealed class SandboxGrenade : MonoBehaviour
{
    private float fuse = 2.2f;
    private void Update()
    {
        fuse -= Time.deltaTime;
        if (fuse <= 0)
        {
            SandboxPlayer.Explode(transform.position, 9f, 100);
            Destroy(gameObject);
        }
    }
}
