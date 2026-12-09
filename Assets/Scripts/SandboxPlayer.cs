using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class SandboxPlayer : MonoBehaviour
{
    public string WeaponName { get; private set; } = "AK-47";
    public string AmmoText { get { return ammo+" / "+magazineSize; } }
    private readonly string[] weapons={"AK-47","Glock","Desert Eagle","Sniper Rifle","RPG","Minigun","Shotgun"};
    private readonly int[] damage={24,20,42,90,120,12,55};
    private readonly float[] cooldown={.12f,.25f,.42f,.8f,1.1f,.055f,.65f};
    private CharacterController controller;
    private Camera view;
    private float pitch, verticalVelocity, nextShot;
    private int weaponIndex, ammo=30, magazineSize=30;
    private AudioSource audioSource;
    private AudioClip shotClip;

    private void Start()
    {
        controller=GetComponent<CharacterController>(); controller.height=1.8f; controller.radius=.34f; controller.center=new Vector3(0,.9f,0);
        var cam=new GameObject("Player Camera"); cam.transform.SetParent(transform); cam.transform.localPosition=new Vector3(0,1.62f,0); view=cam.AddComponent<Camera>(); view.fieldOfView=78; view.tag="MainCamera";
        audioSource=gameObject.AddComponent<AudioSource>(); shotClip=MakeShotClip();
        Cursor.lockState=CursorLockMode.Locked;
    }

    private void Update()
    {
        if(SandboxGame.Instance==null || SandboxGame.Instance.CurrentScreen!=SandboxGame.Screen.Playing) return;
        if(Cursor.lockState==CursorLockMode.Locked)
        {
            float mx=Input.GetAxis("Mouse X")*2.2f, my=Input.GetAxis("Mouse Y")*2.2f;
            transform.Rotate(0,mx,0); pitch=Mathf.Clamp(pitch-my,-82,82); view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            Move();
            if(Input.GetMouseButton(0)) Fire();
            if(Input.GetKeyDown(KeyCode.R)) Reload();
            if(Input.GetKeyDown(KeyCode.G)) ThrowGrenade();
            for(int i=0;i<weapons.Length;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)) Equip(i);
        }
    }

    private void Move()
    {
        float speed=Input.GetKey(KeyCode.LeftShift)?8f:5f;
        Vector3 move=(transform.right*Input.GetAxisRaw("Horizontal")+transform.forward*Input.GetAxisRaw("Vertical"));
        if(move.sqrMagnitude>1) move.Normalize();
        if(controller.isGrounded) { verticalVelocity=-1f; if(Input.GetKeyDown(KeyCode.Space)) verticalVelocity=7f; }
        verticalVelocity-=20f*Time.deltaTime;
        controller.Move((move*speed+Vector3.up*verticalVelocity)*Time.deltaTime);
    }

    private void Fire()
    {
        if(Time.time<nextShot) return;
        nextShot=Time.time+cooldown[weaponIndex];
        if(weaponIndex!=4 && ammo<=0) { Reload(); return; }
        if(weaponIndex!=4) ammo--;
        audioSource.PlayOneShot(shotClip,weaponIndex==4?.9f:.55f);
        int pellets=weaponIndex==6?8:1;
        for(int i=0;i<pellets;i++)
        {
            Vector3 dir=view.transform.forward;
            if(weaponIndex==6) dir=Quaternion.Euler(Random.Range(-4f,4f),Random.Range(-4f,4f),0)*dir;
            if(Physics.Raycast(view.transform.position,dir,out RaycastHit hit,weaponIndex==3?180f:100f))
            {
                var npc=hit.collider.GetComponentInParent<SandboxNpc>();
                if(npc!=null) npc.TakeDamage(damage[weaponIndex],weaponIndex==3?"sniper":"gun");
                if(weaponIndex==4) Explode(hit.point,8f,damage[weaponIndex]);
            }
            else if(weaponIndex==4) Explode(view.transform.position+dir*45f,8f,damage[weaponIndex]);
        }
    }

    private void Equip(int index)
    {
        weaponIndex=index; WeaponName=weapons[index]; magazineSize=index==5?100: index==3?5:index==4?1:index==6?8:30; ammo=magazineSize;
    }
    private void Reload() { magazineSize=weaponIndex==5?100:weaponIndex==3?5:weaponIndex==4?1:weaponIndex==6?8:30; ammo=magazineSize; }

    public SandboxNpc GetAimedNpc()
    {
        if(Physics.Raycast(view.transform.position,view.transform.forward,out RaycastHit hit,80f)) return hit.collider.GetComponentInParent<SandboxNpc>();
        return null;
    }

    private void ThrowGrenade()
    {
        var grenade=GameObject.CreatePrimitive(PrimitiveType.Sphere); grenade.name="Grenade"; grenade.transform.position=view.transform.position+view.transform.forward*.8f; grenade.transform.localScale=Vector3.one*.25f;
        grenade.GetComponent<Renderer>().material.color=new Color(.2f,.25f,.16f);
        var body=grenade.AddComponent<Rigidbody>(); body.mass=.5f; body.AddForce(view.transform.forward*9f+Vector3.up*4f,ForceMode.VelocityChange);
        grenade.AddComponent<SandboxGrenade>();
    }

    public static void Explode(Vector3 pos,float radius,float damageAmount)
    {
        var flash=GameObject.CreatePrimitive(PrimitiveType.Sphere); flash.name="Explosion"; flash.transform.position=pos; flash.transform.localScale=Vector3.one*.3f;
        flash.GetComponent<Renderer>().material.color=new Color(1f,.42f,.08f);
        Destroy(flash,.25f);
        foreach(var col in Physics.OverlapSphere(pos,radius)) { var npc=col.GetComponentInParent<SandboxNpc>(); if(npc!=null) { float d=Vector3.Distance(pos,npc.transform.position); npc.TakeDamage(Mathf.RoundToInt(damageAmount*(1-d/radius)),"explosion"); } }
    }

    private static AudioClip MakeShotClip()
    {
        const int rate=22050, length=5000; float[] samples=new float[length];
        for(int i=0;i<length;i++) { float t=(float)i/length; float env=Mathf.Exp(-t*18f); samples[i]=(Random.value*2-1)*env*.55f + Mathf.Sin(i*.07f)*env*.18f; }
        var clip=AudioClip.Create("Procedural gunshot",length,1,rate,false); clip.SetData(samples,0); return clip;
    }
}

public sealed class SandboxGrenade : MonoBehaviour
{
    private float fuse=2.2f;
    private void Update() { fuse-=Time.deltaTime; if(fuse<=0) { SandboxPlayer.Explode(transform.position,9f,100); Destroy(gameObject); } }
}
