#if UNITY_EDITOR
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Management;

// Play WingC_Level3 or the main scene on a laptop with mouse and keyboard, straight in the Game tab. EDITOR ONLY: never part of a build.
// In WingC_Level3 it is on until someone turns it off. In the main scene it is off until someone turns it on, so nobody on the team loses the headset by surprise.
// Turn it off with Chlorova > Wing C > Mouse Mode to use a headset or a VR simulator again.
// It adds itself when Play starts, so nothing is stored in the scene.
[DefaultExecutionOrder(-300)]          // before the XR Interaction Manager, so the ray and what is held follow the mouse at once
// ini buat main di laptop pake mouse + keyboard, cuma di editor, ga ikut ke build
public class NurseryMouseMode : MonoBehaviour
{
    const string SceneName = "WingC_Level3", MainScene = "SWE405_Greenhouse", Simulator = "XR Interaction Simulator", Pref = "WingC.MouseMode", Menu = "Chlorova/Wing C/Mouse Mode", Session = "WingC.MouseMode.Playing";
    // tinggi mata, kecepatan jalan, jarak ambil barang, dll
    const float EyeHeight = 1.6f, Speed = 2.2f, Near = 0.35f, Closest = -0.15f, Far = 8f, ScrollStep = 0.12f, TiltSpeed = 90f, SnapDistance = 0.16f, CanSnap = 0.25f, Reach = 3f, AimHelp = 3.5f;

    // input player: look = liat, move = jalan, tilt = miringin barang, press = klik
    public struct Inputs { public Vector2 look, move; public float scroll, tilt; public bool press; }
    public static System.Func<Inputs> testInput;         // lets a test play without a real mouse

    static bool On { get => EditorPrefs.GetBool(Pref, SceneManager.GetActiveScene().name == SceneName); set => EditorPrefs.SetBool(Pref, value); }

    // menu buat nyalain atau matiin mouse mode
    [MenuItem(Menu)] static void Toggle() => On = !On;
    // centang di menunya
    [MenuItem(Menu, true)] static bool ToggleCheck() { UnityEditor.Menu.SetChecked(Menu, On); return !Application.isPlaying; }

    // pas mau Play, dicek mouse mode nyala ga
    [InitializeOnLoadMethod]
    static void WatchPlay() => EditorApplication.playModeStateChanged += s =>
    {
        if (s == PlayModeStateChange.ExitingEditMode) SessionState.SetBool(Session, On && !Application.isBatchMode && (SceneManager.GetActiveScene().name is SceneName or MainScene));
    };

    // Without this the VR simulator window would open on top. Only changed in memory, and put back right after.
    static bool xrWasOn;
    // headsetnya ditahan dulu biar ga ikut nyala
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void HoldXR()
    {
        testInput = null; xrWasOn = false;
        var xr = XRGeneralSettings.Instance;
        if (!SessionState.GetBool(Session, false) || !xr || !xr.InitManagerOnStart) return;
        xrWasOn = true; xr.InitManagerOnStart = false;
    }

    // buat bikin mouse mode pas game mulai
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (xrWasOn) XRGeneralSettings.Instance.InitManagerOnStart = true;
        if (!SessionState.GetBool(Session, false) || !Camera.main) return;
        // the simulator listens to the same mouse and keys; only while playing, the scene file keeps it on
        foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == Simulator) g.SetActive(false);
        new GameObject("Mouse Mode (editor only)").AddComponent<NurseryMouseMode>();
    }

    public XRRayInteractor Hand { get; private set; }
    Transform cam, visual;
    CharacterController body;
    XRSocketInteractor[] sockets;
    NurseryWater water;
    NurseryLevel level;
    XRBaseInteractable[] things;
    LineRenderer line;
    // yaw = liat kiri kanan, pitch = liat atas bawah, distance = jarak barang, roll = miringnya
    float yaw, pitch, distance = 1f, roll;
    HeadsetPortal room;
    bool help = true, waitRelease, pressed;
    GUIStyle text;
    PlantGrowth[] seedlings;
    readonly System.Collections.Generic.List<Vector3> places = new System.Collections.Generic.List<Vector3>();

    // buat nyiapin player: matiin bagian VR, bikin tangan mouse
    void Awake()
    {
        cam = Camera.main.transform;
        var origin = FindFirstObjectByType<XROrigin>().transform;
        sockets = FindObjectsByType<XRSocketInteractor>(FindObjectsSortMode.None);
        water = FindFirstObjectByType<NurseryWater>();
        level = FindFirstObjectByType<NurseryLevel>();
        // everything that can be used, in every wing, but not the teleport spots
        things = System.Array.FindAll(FindObjectsByType<XRBaseInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None), t => !(t is BaseTeleportationInteractable));

        // the parts of the VR rig that expect a headset step aside while the mouse plays
        foreach (var d in origin.GetComponentsInChildren<TrackedPoseDriver>(true)) d.enabled = false;
        foreach (var i in origin.GetComponentsInChildren<XRBaseInteractor>(true)) i.enabled = false;
        var controller = Find(origin, "Right Controller Visual");
        if (controller) ShowController(controller);
        foreach (var m in FindObjectsByType<XRInputModalityManager>(FindObjectsSortMode.None))
        {
            m.enabled = false;
            foreach (var g in new[] { m.leftHand, m.rightHand, m.leftController, m.rightController }) if (g) g.SetActive(false);
        }
        var locomotion = Find(origin, "Locomotion");
        if (locomotion) locomotion.gameObject.SetActive(false);

        body = origin.GetComponentInChildren<CharacterController>(true);
        if (body) { body.height = 1.7f; body.center = new Vector3(0f, 0.87f, 0f); body.gameObject.layer = 2; }     // Ignore Raycast: the ray starts inside the body
        yaw = cam.eulerAngles.y;
        Look(origin);

        // ini child-nya kamera player, jadi tangannya buat ngambil barang
        var hand = new GameObject("Mouse Hand");
        hand.SetActive(false);
        hand.transform.SetParent(cam, false);
        Hand = hand.AddComponent<XRRayInteractor>();
        Hand.rayOriginTransform = hand.transform;
        Hand.lineType = XRRayInteractor.LineType.StraightLine;
        Hand.maxRaycastDistance = Far;
        Hand.raycastMask = Physics.DefaultRaycastLayers;
        Hand.hitDetectionType = XRRayInteractor.HitDetectionType.Raycast;      // a thick ray gets stuck on the edge of the drawer next to it; Aim() already helps with small things
        Hand.useForceGrab = false;                       // things stay where they are; scroll brings them closer
        Hand.manipulateAttachTransform = false;
        Hand.enableUIInteraction = true;
        Hand.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
        Hand.uiPressInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
        Hand.selectEntered.AddListener(_ => distance = Mathf.Clamp(Vector3.Dot(Hand.attachTransform.position - cam.position, cam.forward), Near, Far));
        hand.SetActive(true);

        // garis dari tangan ke arah yang ditunjuk
        line = new GameObject("Mouse Ray").AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startWidth = 0.003f; line.endWidth = 0.006f; line.positionCount = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // buat nampilin gambar controller di kanan bawah
    void ShowController(Transform source)
    {
        visual = Instantiate(source.gameObject, cam).transform;
        foreach (var b in visual.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
        foreach (var c in visual.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        visual.gameObject.SetActive(true);
        visual.localPosition = new Vector3(0.2f, -0.2f, 0.42f);
        visual.localRotation = Quaternion.Euler(-8f, -6f, 0f);
    }

    // buat nyari child pake nama
    static Transform Find(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    // buat baca mouse sama keyboard
    Inputs Read()
    {
        if (testInput != null) return testInput();
        var now = new Inputs(); var mouse = Mouse.current; var keys = Keyboard.current;
        if (mouse == null || keys == null) return now;
        if (keys.hKey.wasPressedThisFrame) help = !help;
        if (keys.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        bool down = mouse.rightButton.isPressed || mouse.leftButton.isPressed;
        if (Cursor.lockState != CursorLockMode.Locked)   // the first click only catches the mouse
        {
            if (Application.isFocused && (mouse.rightButton.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)) { Cursor.lockState = CursorLockMode.Locked; waitRelease = true; }
            return now;
        }
        if (!down) waitRelease = false;
        now.press = down && !waitRelease;
        // buat gerakin mouse, buat nengok
        now.look = mouse.delta.ReadValue() * 0.1f;
        float s = mouse.scroll.ReadValue().y;
        // scroll buat deketin atau jauhin barang
        now.scroll = Mathf.Clamp(Mathf.Abs(s) >= 10f ? s / 120f : s, -6f, 6f);        // Windows counts 120 for one notch, newer input settings count 1
        // A D gerak ke samping, W S maju mundur
        now.move = new Vector2(Axis(keys.aKey.isPressed, keys.dKey.isPressed), Axis(keys.sKey.isPressed, keys.wKey.isPressed));
        // Q E buat miringin barang, misalnya nuang air
        now.tilt = Axis(keys.eKey.isPressed, keys.qKey.isPressed);
        return now;
    }
    // buat ngubah 2 tombol jadi angka -1, 0, atau 1
    static float Axis(bool minus, bool plus) => (plus ? 1f : 0f) - (minus ? 1f : 0f);

    // ini yang gerakin player tiap frame: nengok, jalan, ambil barang
    void Update()
    {
        var now = Read();
        if (HeadsetPortal.Active != room) { room = HeadsetPortal.Active; if (room && room.roomSpawn) yaw = room.roomSpawn.eulerAngles.y; }     // look into the assembly room
        // nengok kiri kanan
        yaw += now.look.x;
        // nengok atas bawah, dibatesin 80 derajat
        pitch = Mathf.Clamp(pitch - now.look.y, -80f, 80f);
        var root = body ? body.transform : cam.root;
        // arah jalannya ngikutin arah player ngadep
        var walk = Quaternion.Euler(0f, yaw, 0f) * Vector3.ClampMagnitude(new Vector3(now.move.x, 0f, now.move.y), 1f) * Speed;
        // di sini playernya beneran jalan
        if (body && body.enabled) body.SimpleMove(walk); else root.position += walk * Time.deltaTime;
        Look(root);

        // only when the button changes: a queued state starts next frame, so queueing every frame would postpone it forever
        // klik buat ambil atau pencet, dilepas ya jatuh
        if (now.press != pressed)
        {
            pressed = now.press;
            Hand.selectInput.QueueManualState(pressed, pressed ? 1f : 0f, pressed, !pressed);
            Hand.uiPressInput.QueueManualState(pressed, pressed ? 1f : 0f, pressed, !pressed);
        }

        // What is held keeps upright when looking up or down, so the watering can only pours when it is tilted with Q / E
        var held = Hand.hasSelection ? Hand.interactablesSelected[0] as XRGrabInteractable : null;
        if (held) { distance = Mathf.Clamp(distance + now.scroll * ScrollStep, Closest, Far); roll = Mathf.Clamp(roll + now.tilt * TiltSpeed * Time.deltaTime, -110f, 110f); }
        else roll = 0f;
        Hand.transform.rotation = held ? cam.rotation : Aim();
        var attach = Hand.attachTransform;
        var before = attach.position;
        attach.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, roll);
        if (held) attach.position = distance > Near && Snap(held, out var from, out var to) ? before + (to - from) : cam.position + cam.forward * distance;
    }

    // buat naruh kamera di kepala player
    void Look(Transform root) => cam.SetPositionAndRotation(root.position + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0f));

    // Seeds are tiny from a few steps away: when the middle of the screen is close to something usable, the ray bends to it.
    // buat bantu ngarahin ke barang kecil yang deket tengah layar
    Quaternion Aim()
    {
        if (level && level.QuizIsOpen) return cam.rotation;             // the answers need the exact spot
        if (Physics.Raycast(cam.position, cam.forward, out var hit, Far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && (hit.collider.GetComponentInParent<XRBaseInteractable>() || Hand.interactionManager.TryGetInteractableForCollider(hit.collider, out _))) return cam.rotation;
        float best = AimHelp; var aim = cam.rotation;
        foreach (var t in things)
        {
            if (!t || !t.isActiveAndEnabled || t.colliders.Count == 0 || !t.colliders[0]) continue;
            var box = t.colliders[0].bounds;
            var to = box.center - cam.position;
            float angle = Vector3.Angle(cam.forward, to);
            if (angle >= best || to.magnitude > Far) continue;
            if (!Sees(to, t)) { to += Vector3.up * box.extents.y * 0.8f; if (!Sees(to, t)) continue; }     // maybe only its top shows over the drawer
            best = angle; aim = Quaternion.LookRotation(to);
        }
        return aim;
    }

    // barangnya keliatan apa ketutupan
    bool Sees(Vector3 to, Component t) => Physics.Raycast(cam.position, to, out var hit, Far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(t.transform);

    // Depth is hard to judge on a flat screen, so pointing is enough: a seed or pot goes into the free holder,
    // and the can puts its spout over the funnel or its opening under the tap. "from" is on the held thing, "to" is where it belongs.
    // barang yang dipegang nempel sendiri ke tempatnya kalo diarahin ke situ
    bool Snap(XRGrabInteractable held, out Vector3 from, out Vector3 to)
    {
        var pushed = held.TryGetComponent<NurserySolid>(out var solid) ? solid.Pushed : held.TryGetComponent<SolidHold>(out var hold) ? hold.Pushed : Vector3.zero;       // measure from where the hand wants it
        from = held.transform.position - pushed; to = default;
        if (water && held.transform == water.can.transform)
        {
            if (water.can.Fill01 > 0f && Aimed(water.funnel.position, CanSnap) < CanSnap) { from = water.can.spout.position - pushed; to = water.funnel.position + Vector3.up * 0.22f; return true; }
            if (!water.can.IsFull && Aimed(water.tapOutlet.position, CanSnap) < CanSnap) { from = water.can.fillPoint.position - pushed; to = water.tapOutlet.position + Vector3.down * 0.03f; return true; }
            return false;
        }
        float best = SnapDistance; bool found = false;
        if (held.TryGetComponent<WateringCan>(out var wingACan))          // Wing A: the spout goes above the seedling
        {
            if (wingACan.Fill01 <= 0f || !wingACan.spout) return false;
            seedlings ??= FindObjectsByType<PlantGrowth>(FindObjectsSortMode.None);
            from = wingACan.spout.position - pushed; best = 0.3f;
            foreach (var p in seedlings)
            {
                if (!p || p.Grown || !p.countsForWaterTask) continue;
                float off = Aimed(p.transform.position, best);
                if (off < best) { best = off; to = p.transform.position + Vector3.up * 0.4f; found = true; }
            }
            return found;
        }
        if (held.TryGetComponent<NurseryTool>(out var tool))
        {
            places.Clear(); tool.Places(places); from = tool.tip.position - pushed; best = tool.SnapRange;
            foreach (var p in places) { float off = Aimed(p, best); if (off < best) { best = off; to = p; found = true; } }
            return found;
        }
        if (held.TryGetComponent<IHasPlaces>(out var goal))
        {
            places.Clear(); goal.Places(places); best = 0.2f;
            foreach (var p in places) { float off = Aimed(p, best); if (off < best) { best = off; to = p; found = true; } }
            return found;
        }
        bool swaps = held.GetComponent<SlideSample>() || held.GetComponent<LightFilter>();       // these take the place of the one before
        foreach (var s in sockets)
        {
            if (!s || !s.isActiveAndEnabled || !s.socketActive || s.hasSelection && !swaps) continue;
            var f = s.GetComponent<NurserySocketFilter>();
            if (f ? (f.accepts == NurserySocketFilter.Kind.Seed ? !held.GetComponent<NurserySeed>() : !held.GetComponent<NameTag>()) : !FitsWingA(s, held)) continue;
            float off = Aimed(s.attachTransform.position, best);
            if (off < best) { best = off; to = s.attachTransform.position; found = true; }
        }
        return found;
    }
    // Wing A: molecules and model parts go into their boards, slides on the microscope, filters on the lamp
    // sama, tapi buat barang-barang wing A
    static bool FitsWingA(XRSocketInteractor s, XRGrabInteractable held)
    {
        if (held.GetComponent<Molecule>()) return s.GetComponentInParent<AssemblyChecker>();
        if (held.GetComponent<SlideSample>()) return s.name == "StageSocket";
        if (held.GetComponent<LightFilter>()) return s.GetComponent<LampFilterSocket>();
        return false;
    }
    // how far the middle of the screen points past a place; "miss" when it is behind the player or out of reach
    // seberapa jauh tengah layar dari tempat itu
    float Aimed(Vector3 place, float miss)
    {
        var d = place - cam.position; float along = Vector3.Dot(d, cam.forward);
        return along < Near || along > Reach ? miss : Vector3.Cross(cam.forward, d).magnitude;
    }

    // buat gambar garis tangannya, hijau kalo bisa diambil
    void LateUpdate()
    {
        bool hot = Hand.hasSelection || Hand.interactablesHovered.Count > 0 || (Hand.TryGetCurrentUIRaycastResult(out var ui) && ui.isValid);
        var end = Hand.hasSelection ? Hand.attachTransform.position : Hand.TryGetCurrent3DRaycastHit(out var hit) ? hit.point : cam.position + cam.forward * Far;
        line.SetPosition(0, visual ? visual.position + cam.forward * 0.06f : cam.TransformPoint(0.2f, -0.2f, 0.4f));
        line.SetPosition(1, end);
        line.startColor = new Color(1f, 1f, 1f, 0.15f); line.endColor = hot ? new Color(0.5f, 1f, 0.5f, 0.9f) : new Color(1f, 1f, 1f, 0.6f);
    }

    // titik di tengah layar sama kotak bantuan tombol
    void OnGUI()
    {
        if (text == null) text = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, normal = { textColor = Color.white } };
        bool caught = Cursor.lockState == CursorLockMode.Locked || testInput != null;
        bool hot = Hand.hasSelection || Hand.interactablesHovered.Count > 0;
        float size = hot ? 12f : 6f;
        GUI.color = hot ? new Color(0.5f, 1f, 0.5f) : Color.white;
        GUI.DrawTexture(new Rect(Screen.width / 2f - size / 2f, Screen.height / 2f - size / 2f, size, size), Texture2D.whiteTexture, UnityEngine.ScaleMode.StretchToFill, true, 0f, GUI.color, 0f, size / 2f);
        GUI.color = Color.white;
        if (!caught) { Box(new Rect(Screen.width / 2f - 160f, Screen.height / 2f + 24f, 320f, 34f), "   <b>Click here to play with the mouse</b>"); return; }
        if (help) Box(new Rect(12f, Screen.height * 0.16f, 330f, 142f), "<b>Mouse</b>  look around\n<b>Hold right click</b>  take / press\n<b>Scroll</b>  bring closer or push away\n<b>W A S D</b>  walk      <b>Q / E</b>  tilt (pour)\n<b>Esc</b>  free the mouse\n<b>H</b>  hide this help");
    }
    // buat gambar kotak hitam sama tulisannya
    void Box(Rect r, string s) { GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; GUI.Label(new Rect(r.x + 10f, r.y + 7f, r.width - 14f, r.height - 8f), s, text); }

    // mouse dilepas lagi pas selesai
    void OnDestroy() => Cursor.lockState = CursorLockMode.None;
}
#endif
