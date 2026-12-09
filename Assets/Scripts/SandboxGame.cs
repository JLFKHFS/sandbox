using System.Collections.Generic;
using UnityEngine;

public sealed class SandboxGame : MonoBehaviour
{
    public enum Screen { MainMenu, Maps, Playing }
    public static SandboxGame Instance { get; private set; }
    public Screen CurrentScreen { get; private set; } = Screen.MainMenu;
    public SandboxPlayer Player { get; private set; }
    public readonly List<SandboxNpc> Npcs = new List<SandboxNpc>();
    public string MapName { get; private set; }
    public int SpawnedCount { get; private set; }
    public SandboxNpc TargetNpc { get; private set; }
    public bool HelpVisible { get; private set; }

    private readonly string[] maps = { "Green Hills", "Desert Outpost", "Snowfield", "Harbor", "Old Town" };
    private readonly Color[] mapColors = { new Color(.28f,.48f,.25f), new Color(.66f,.49f,.28f), new Color(.72f,.82f,.9f), new Color(.25f,.39f,.32f), new Color(.45f,.39f,.32f) };
    private Material groundMaterial, propMaterial, npcMaterial;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        groundMaterial = MakeMaterial(new Color(.29f,.38f,.25f));
        propMaterial = MakeMaterial(new Color(.36f,.39f,.42f));
        npcMaterial = MakeMaterial(new Color(.23f,.38f,.65f));
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader);
        material.color = color;
        return material;
    }

    private void Update()
    {
        if (CurrentScreen != Screen.Playing) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; CurrentScreen = Screen.MainMenu; ClearWorld(); }
        if (Input.GetKeyDown(KeyCode.H)) HelpVisible = !HelpVisible;
        if (Input.GetKeyDown(KeyCode.P)) SpawnNpc();
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            TargetNpc = Player != null ? Player.GetAimedNpc() : null;
            if (TargetNpc != null)
            {
                TargetNpc.InteractionOpen = !TargetNpc.InteractionOpen;
                Cursor.lockState = TargetNpc.InteractionOpen ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = TargetNpc.InteractionOpen;
            }
        }
        Npcs.RemoveAll(n => n == null);
    }

    public void StartMap(int index)
    {
        ClearWorld();
        MapName = maps[index];
        RenderSettings.ambientLight = new Color(.62f,.66f,.72f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = mapColors[index];
        RenderSettings.fogDensity = .008f;

        var sunObject = new GameObject("Sun");
        var sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(48, -32, 0);

        CreateBlock("Terrain", new Vector3(0,-.55f,0), new Vector3(180,1,180), mapColors[index]);
        BuildMapProps(index);

        var playerObject = new GameObject("Player");
        playerObject.transform.position = new Vector3(0, .1f, -5);
        Player = playerObject.AddComponent<SandboxPlayer>();
        CurrentScreen = Screen.Playing;
        HelpVisible = false;
        SpawnedCount = 0;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void BuildMapProps(int map)
    {
        Random.InitState(108 + map);
        for (int i=0; i<36; i++)
        {
            float x=Random.Range(-38f,38f), z=Random.Range(-35f,40f);
            if (Mathf.Abs(x)<5 && z<2) continue;
            float h=Random.Range(2f,7f);
            CreateBlock("Map prop", new Vector3(x,h*.5f-.05f,z), new Vector3(Random.Range(2f,6f),h,Random.Range(2f,6f)), map==1 ? new Color(.48f,.35f,.22f) : propMaterial.color);
        }
        for(int i=0;i<24;i++)
        {
            float x=Random.Range(-45f,45f), z=Random.Range(-45f,45f);
            if(Mathf.Abs(x)<7 && z<3) continue;
            CreatePrimitiveVisual("Tree trunk", PrimitiveType.Cylinder, new Vector3(x,1.5f,z), new Vector3(.65f,1.5f,.65f), propMaterial);
            CreatePrimitiveVisual("Tree canopy", PrimitiveType.Sphere, new Vector3(x,4f,z), Vector3.one*3.1f, groundMaterial);
        }
    }

    private void CreatePrimitiveVisual(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var obj=GameObject.CreatePrimitive(type);
        obj.name=name;
        obj.transform.position=position;
        obj.transform.localScale=scale;
        obj.GetComponent<Renderer>().material=material;
    }

    private void CreateBlock(string name, Vector3 position, Vector3 scale, Color color)
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name=name;
        block.transform.position=position;
        block.transform.localScale=scale;
        block.GetComponent<Renderer>().material=MakeMaterial(color);
    }

    public void SpawnNpc()
    {
        if(Player==null) return;
        Vector3 p=Player.transform.position + Player.transform.forward*Random.Range(8f,13f) + Player.transform.right*Random.Range(-5f,5f);
        p.y=0;
        var go=new GameObject("NPC #"+(++SpawnedCount));
        go.transform.position=p;
        var npc=go.AddComponent<SandboxNpc>();
        npc.Initialize(SpawnedCount,npcMaterial);
        Npcs.Add(npc);
    }

    private void ClearWorld()
    {
        foreach(var npc in Npcs) if(npc!=null) Destroy(npc.gameObject);
        Npcs.Clear();
        if(Player!=null) Destroy(Player.gameObject);
        Player=null;
        foreach(var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if(go.name=="Sun" || go.name=="Terrain" || go.name=="Map prop" || go.name=="Tree trunk" || go.name=="Tree canopy" || go.name=="Grenade" || go.name=="Explosion") Destroy(go);
        }
    }

    private void OnGUI()
    {
        GUI.skin.label.fontSize=18;
        GUI.skin.button.fontSize=20;
        int sw=UnityEngine.Screen.width, sh=UnityEngine.Screen.height;

        if(CurrentScreen==Screen.MainMenu)
        {
            DrawBackdrop("RAGDOLL SANDBOX", "A self-contained Unity sandbox prototype");
            if(GUI.Button(new Rect(sw/2-130,sh/2+15,260,58),"PLAY")) CurrentScreen=Screen.Maps;
            if(GUI.Button(new Rect(sw/2-130,sh/2+85,260,52),"EXIT")) Application.Quit();
        }
        else if(CurrentScreen==Screen.Maps)
        {
            DrawBackdrop("CHOOSE A MAP", "Five test locations — select one to start");
            for(int i=0;i<maps.Length;i++)
            {
                int col=i%2, row=i/2;
                float x=sw/2-250+col*260, y=sh/2-100+row*78;
                if(GUI.Button(new Rect(x,y,240,60),maps[i])) StartMap(i);
            }
            if(GUI.Button(new Rect(sw/2-100,sh-90,200,48),"BACK")) CurrentScreen=Screen.MainMenu;
        }
        else DrawGameUI();
    }

    private void DrawBackdrop(string title,string subtitle)
    {
        GUI.color=new Color(.035f,.055f,.075f,.96f);
        GUI.DrawTexture(new Rect(0,0,UnityEngine.Screen.width,UnityEngine.Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.skin.label.alignment=TextAnchor.MiddleCenter;
        GUI.skin.label.fontSize=40;
        GUI.Label(new Rect(0,UnityEngine.Screen.height/2-160,UnityEngine.Screen.width,65),title);
        GUI.skin.label.fontSize=18;
        GUI.Label(new Rect(0,UnityEngine.Screen.height/2-98,UnityEngine.Screen.width,35),subtitle);
        GUI.skin.label.alignment=TextAnchor.UpperLeft;
    }

    private void DrawGameUI()
    {
        int sw=UnityEngine.Screen.width, sh=UnityEngine.Screen.height;
        GUI.color=new Color(0,0,0,.62f);
        GUI.DrawTexture(new Rect(12,12,300,90),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(24,18,280,28),MapName+"  |  NPCs: "+Npcs.Count);
        GUI.Label(new Rect(24,52,280,28),Player != null ? Player.WeaponName+"  ["+Player.AmmoText+"]" : "");
        GUI.Label(new Rect(sw/2-12,sh/2-20,28,40),"+");

        foreach(var npc in Npcs)
        {
            if(npc==null || Camera.main==null) continue;
            Vector3 screen=Camera.main.WorldToScreenPoint(npc.transform.position+Vector3.up*2.35f);
            if(screen.z<0) continue;
            Color c=npc.IsDead?Color.gray:(npc.Health>66?new Color(.25f,1f,.35f):npc.Health>30?new Color(1f,.78f,.15f):new Color(1f,.18f,.15f));
            GUI.color=c;
            GUI.skin.label.alignment=TextAnchor.MiddleCenter;
            GUI.Label(new Rect(screen.x-60,sh-screen.y-14,120,26),npc.IsDead?"#"+npc.Id+"  DEAD":"#"+npc.Id+"  "+Mathf.CeilToInt(npc.Health)+" HP");
            GUI.color=Color.white;
        }
        GUI.skin.label.alignment=TextAnchor.UpperLeft;

        if(HelpVisible)
        {
            GUI.color=new Color(.02f,.03f,.04f,.93f);
            GUI.DrawTexture(new Rect(sw-360,20,340,290),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(sw-342,32,320,270),"CONTROLS\nWASD — move   Mouse — look\nSpace — jump   Shift — sprint\nLMB — fire   R — reload\n1–7 — change weapon\nG — throw grenade\nP — spawn NPC\nTab — interact with aimed NPC\nH — toggle this help\nEsc — return to menu");
        }

        if(TargetNpc!=null && TargetNpc.InteractionOpen && !TargetNpc.IsDead) DrawInteraction(TargetNpc);
    }

    private void DrawInteraction(SandboxNpc npc)
    {
        int sw=UnityEngine.Screen.width, sh=UnityEngine.Screen.height;
        GUI.color=new Color(0,0,0,.9f);
        GUI.DrawTexture(new Rect(sw/2-170,sh/2+45,340,230),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(sw/2-150,sh/2+52,300,35),"NPC #"+npc.Id+" — INTERACTION");
        string[] commands={"Follow me","Stay here","Move to me","Hands up","Stop / relax"};
        for(int i=0;i<commands.Length;i++)
            if(GUI.Button(new Rect(sw/2-145,sh/2+91+i*35,290,31),commands[i]))
            {
                npc.TryCommand(i);
                npc.InteractionOpen=false;
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
            }
        if(GUI.Button(new Rect(sw/2-70,sh/2+268,140,30),"CLOSE"))
        {
            npc.InteractionOpen=false;
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
    }
}
