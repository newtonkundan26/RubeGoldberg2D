using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the 2D Rube Goldberg scene (Tools > Build Rube Goldberg Scene).
// ONE chain, left to right. Only Ball 1 moves at the start; everything else starts asleep
// and is woken by the object before it:
//  Ball 1 > ramp > dominoes > Ball 2 (player) > SEESAW (Hinge) > SPRING pad > ramp
//  > PENDULUM (Distance) > CRATE (Fixed + Friction) > CART (Wheel) > BLOCK (Slider)
//  > FOLLOWER (Relative) > BALLOON (Target)
public static class RubeGoldbergBuilder
{
    const string ScenePath = "Assets/Scenes/RubeGoldberg2D.unity";
    const float Depth = 0.8f; // z thickness of the meshes (looks only)

    // On first open, build (or reopen) the scene if Unity is showing an empty untitled one
    [InitializeOnLoadMethod]
    static void OpenOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("RubeGoldberg2DOpened", false)) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("RubeGoldberg2DOpened", true);
            if (!string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path)) return;

            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Build();
        };
    }

    [MenuItem("Tools/Build Rube Goldberg Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Camera and light ----------
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.transform.position = new Vector3(2.5f, 4.5f, -15f);
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.17f);

        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        var gray = new Color(0.45f, 0.47f, 0.5f);
        var blue = new Color(0.3f, 0.7f, 0.9f);

        // ---------- World ----------
        Box("Ground", new Vector2(6.5f, -0.5f), new Vector2(36f, 1f), 0f, gray, 0f);
        Box("Wall Left", new Vector2(-11.75f, 5f), new Vector2(0.5f, 10f), 0f, gray, 0f);
        Box("Wall Right", new Vector2(24.75f, 5f), new Vector2(0.5f, 10f), 0f, gray, 0f);

        // ================= 1. Start: Ball 1, ramp, dominoes =================
        Box("Ramp", new Vector2(-5.556f, 6.436f), new Vector2(5.385f, 0.3f), -21.8f, blue, 0f);
        Box("Platform", new Vector2(-0.05f, 5.35f), new Vector2(6.1f, 0.3f), 0f, blue, 0f);
        Ball("Ball 1 (start)", new Vector2(-7.3f, 9.5f), 1f, 2f, new Color(0.95f, 0.25f, 0.25f), true, false);
        for (int i = 0; i < 6; i++)
            Box("Domino " + (i + 1), new Vector2(-1.4f + i * 0.6f, 6.1f), new Vector2(0.2f, 1.2f), 0f, Color.white, 0.3f);

        // ================= 2. Ball 2 = player ball =================
        var ball2 = Ball("Ball 2 (player)", new Vector2(2.8f, 5.9f), 0.8f, 2f, new Color(1f, 0.85f, 0.2f));
        var rb2 = ball2.GetComponent<Rigidbody2D>();
        var move = ball2.AddComponent<PlayerMove>();
        move.rb = rb2;
        move.moveForce = 10f;   // heavier ball, so more force
        move.jumpForce = 10f;
        move.maxSpeed = 8f;
        var push = ball2.AddComponent<AddForce>();
        push.rigidbody = rb2;
        push.force = 0f;        // keep 0 or the ball leaves before the dominoes arrive
        push.direction = new Vector2(1f, 0f);
        camGo.AddComponent<CameraFollow>().target = ball2.transform;

        // ================= 3. HINGE JOINT: seesaw chute =================
        const float px = 2.6f, py = 3.6f, half = 2f, tilt = 12f;
        float ca = Mathf.Cos(tilt * Mathf.Deg2Rad), sa = Mathf.Sin(tilt * Mathf.Deg2Rad);
        float stopTop = py - half * sa - 0.1f / ca;            // underside of a plank end at 12 degrees
        float stopH = stopTop;                                  // pillars go down to the ground
        Box("Seesaw Stop Left", new Vector2(px - half * ca + 0.35f * ca, stopH / 2f), new Vector2(0.3f, stopH), 0f, gray, 0f);
        Box("Seesaw Stop Right", new Vector2(px + half * ca - 0.35f * ca, stopH / 2f), new Vector2(0.3f, stopH), 0f, gray, 0f);
        var plank = Box("Seesaw (Hinge)", new Vector2(px, py), new Vector2(4f, 0.2f), tilt, new Color(0.3f, 0.85f, 0.4f), 1f);
        var hinge = plank.AddComponent<HingeJoint2D>();
        hinge.anchor = Vector2.zero;

        // ================= 4. SPRING JOINT: bouncy pad =================
        var pad = Box("Spring Pad (Spring)", new Vector2(5.4f, 2.85f), new Vector2(1.4f, 0.2f), 0f, new Color(1f, 0.55f, 0.1f), 1f);
        pad.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeRotation;
        var spring = pad.AddComponent<SpringJoint2D>();
        spring.anchor = Vector2.zero;
        spring.autoConfigureConnectedAnchor = false;
        spring.connectedAnchor = new Vector2(5.4f, 1.6f);
        spring.autoConfigureDistance = false;
        spring.distance = 1.25f;
        spring.frequency = 2.5f;
        spring.dampingRatio = 0.2f;
        var springAnchor = new GameObject("Spring Anchor").transform;
        springAnchor.position = new Vector3(5.4f, 1.6f, 0f);
        Rope("Spring Line", springAnchor, pad.transform, Color.white);

        // Ramp down to the shelf
        Vector2 r0 = new Vector2(6.5f, 2.95f), r1 = new Vector2(10.4f, 1f);
        Vector2 rd = r1 - r0;
        float rAng = Mathf.Atan2(rd.y, rd.x);
        Vector2 rNormal = new Vector2(-Mathf.Sin(rAng), Mathf.Cos(rAng));
        Vector2 rCenter = (r0 + r1) / 2f - rNormal * 0.15f;
        Box("Ramp 2", rCenter, new Vector2(rd.magnitude, 0.3f), rAng * Mathf.Rad2Deg, blue, 0f);
        Box("Shelf", new Vector2(14.8f, 0.5f), new Vector2(8.8f, 1f), 0f, blue, 0f); // top at y = 1

        // ================= 5. DISTANCE JOINT: pendulum on a rope =================
        var mount = Box("Pendulum Mount", new Vector2(11.6f, 4.9f), new Vector2(0.5f, 0.3f), 0f, gray, 0f);
        mount.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        var bob = Ball("Pendulum Bob (Distance)", new Vector2(11.6f, 1.4f), 0.7f, 0.25f, new Color(0.2f, 0.9f, 0.9f), false);
        var dist = bob.AddComponent<DistanceJoint2D>();
        dist.connectedBody = mount.GetComponent<Rigidbody2D>();
        dist.autoConfigureDistance = true;
        dist.maxDistanceOnly = true; // rope: can go slack, can't stretch
        Rope("Pendulum Rope", mount.transform, bob.transform, Color.white);

        // ================= 6. FIXED + FRICTION JOINTS: welded crate that drags =================
        var crateA = Box("Crate (Friction)", new Vector2(13.2f, 1.35f), new Vector2(0.7f, 0.7f), 0f, new Color(0.65f, 0.45f, 0.25f), 0.3f);
        var crateB = Box("Crate Top (Fixed)", new Vector2(13.2f, 2f), new Vector2(0.5f, 0.5f), 0f, new Color(0.9f, 0.3f, 0.8f), 0.12f);
        var weld = crateB.AddComponent<FixedJoint2D>();
        weld.connectedBody = crateA.GetComponent<Rigidbody2D>();
        weld.frequency = 0f;
        weld.dampingRatio = 0f;
        var fr = crateA.AddComponent<FrictionJoint2D>();
        fr.maxForce = 0.3f;
        fr.maxTorque = 0.1f;

        // ================= 7. WHEEL JOINT: cart with suspension =================
        var cart = Box("Cart Body (Wheel)", new Vector2(14.9f, 1.77f), new Vector2(1.6f, 0.25f), 0f, new Color(0.15f, 0.6f, 0.55f), 0.3f);
        foreach (float dx in new[] { -0.55f, 0.55f })
        {
            var wheel = Ball("Cart Wheel", new Vector2(14.9f + dx, 1.3f), 0.6f, 0.1f, new Color(0.9f, 0.45f, 0.1f));
            var wj = wheel.AddComponent<WheelJoint2D>();
            wj.connectedBody = cart.GetComponent<Rigidbody2D>();
            wj.anchor = Vector2.zero;
            var s = wj.suspension;
            s.angle = 90f;
            s.frequency = 4f;
            s.dampingRatio = 0.5f;
            wj.suspension = s;
        }

        // ================= 8. SLIDER JOINT: block on a rail =================
        var rail = Box("Rail (look only)", new Vector2(16.8f, 1.5f), new Vector2(4.2f, 0.06f), 0f, new Color(0.7f, 0.7f, 0.75f), 0f);
        Object.DestroyImmediate(rail.GetComponent<BoxCollider2D>());
        rail.transform.position = new Vector3(16.8f, 1.5f, 0.5f);
        var block = Box("Block (Slider)", new Vector2(16.8f, 1.5f), new Vector2(1f, 1f), 0f, new Color(0.35f, 0.4f, 0.95f), 0.5f);
        var slider = block.AddComponent<SliderJoint2D>();
        slider.autoConfigureAngle = false;
        slider.angle = 0f; // horizontal rail
        slider.useLimits = true;
        var lim = slider.limits;
        lim.min = -1f;
        lim.max = 1f;
        slider.limits = lim;

        // ================= 9. RELATIVE JOINT: follower that rides the block =================
        var buddy = Ball("Follower (Relative)", new Vector2(16.8f, 2.7f), 0.5f, 0.2f, new Color(0.7f, 1f, 0.5f), false);
        var rel = buddy.AddComponent<RelativeJoint2D>();
        rel.connectedBody = block.GetComponent<Rigidbody2D>();
        rel.maxForce = 20f;
        rel.maxTorque = 1f;
        rel.correctionScale = 0.3f;

        // ================= 10. TARGET JOINT: balloon at the end =================
        var balloon = Ball("Balloon (Target)", new Vector2(18.2f, 2.7f), 0.8f, 0.2f, new Color(0.95f, 0.2f, 0.35f), false);
        var target = balloon.AddComponent<TargetJoint2D>();
        target.autoConfigureTarget = false;
        target.target = new Vector2(18.2f, 2.7f);
        target.maxForce = 30f;
        target.dampingRatio = 0.5f;
        target.frequency = 1f;

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Scene built. Press Play. Only Ball 1 moves at first. WASD / arrows + Space drive the yellow ball.");
    }

    // mass 0 = static (no Rigidbody2D). Otherwise a dynamic body that starts asleep.
    static GameObject Box(string name, Vector2 pos, Vector2 size, float zAngle, Color color, float mass)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, 0f), Quaternion.Euler(0f, 0f, zAngle));
        go.transform.localScale = new Vector3(size.x, size.y, Depth);
        go.AddComponent<BoxCollider2D>(); // default size 1x1, scaled by the transform
        if (mass > 0f) AddBody(go, mass, true);
        Paint(go, color);
        return go;
    }

    static GameObject Ball(string name, Vector2 pos, float diameter, float mass, Color color,
                           bool stripe = true, bool startAsleep = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(diameter, diameter, Depth);
        go.AddComponent<CircleCollider2D>().radius = 0.5f; // scaled by the transform
        AddBody(go, mass, startAsleep);
        Paint(go, color);

        if (stripe) // dark stripe so you can see the ball roll
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "Stripe";
            Object.DestroyImmediate(s.GetComponent<Collider>());
            s.transform.SetParent(go.transform, false);
            s.transform.localScale = new Vector3(0.9f, 0.14f, 1.05f);
            Paint(s, color * 0.45f);
        }
        return go;
    }

    static void AddBody(GameObject go, float mass, bool startAsleep)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.mass = mass;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // Asleep bodies stay perfectly still until something touches them
        rb.sleepMode = startAsleep ? RigidbodySleepMode2D.StartAsleep : RigidbodySleepMode2D.StartAwake;
    }

    static void Rope(string name, Transform from, Transform to, Color color)
    {
        var go = new GameObject(name);
        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.startWidth = 0.06f;
        lr.endWidth = 0.06f;
        lr.startColor = color;
        lr.endColor = color;
        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        lr.sharedMaterial = new Material(shader) { color = color };
        var jl = go.AddComponent<JointLine>();
        jl.from = from;
        jl.to = to;
        lr.SetPosition(0, from.position + Vector3.back * 0.5f);
        lr.SetPosition(1, to.position + Vector3.back * 0.5f);
    }

    static void Paint(GameObject go, Color color)
    {
        var pipeline = GraphicsSettings.currentRenderPipeline;
        var shader = pipeline ? pipeline.defaultMaterial.shader : Shader.Find("Standard");
        go.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = color };
    }
}
