using System;
using UnityEditor;
using UnityEngine;

internal sealed class CombatFeelPreview : EditorWindow
{
    private const string Art = "Assets/Project/Sprite/";
    private const string RunAtlasPath = "Assets/Project/Scripts/Editor/CombatFeel/CapybaraRun.png";
    private const string BlueRunAtlasPath = "Assets/Project/Animation/AnimationPlayer/BlueWizard/BlueWizardRun.png";
    private const string BlueActionAtlasPath = "Assets/Project/Animation/AnimationPlayer/BlueWizard/BlueWizardActions.png";
    private const string BlueWizardPath = Art + "AssetHome/Dot_6/Trang_chu/capy-phap-su-xanh.png";
    private const bool FlipPurpleWizardToFaceRight = true;
    private static readonly string[] Modes = { "Di chuyển", "Trúng đòn", "Match 5", "Match 6", "Tấn công", "Gục" };
    private static readonly string[] WizardStyles = { "Pháp sư xanh", "Pháp sư tím" };
    private static readonly string[] Gaits = { "Chạy bộ", "Bay hiện tại" };
    private static readonly float[] Durations = { 3.4f, 3f, 1.9f, 1.9f, 1.65f, 2.9f };
    private static readonly string[] StoneFiles = { "Fire", "Ice", "Earth", "Wood", "Ligth" };
    private static readonly Color PanelColor = new(.10f, .125f, .17f);
    private static readonly Vector2 RunAtlasSize = new(1536f, 1024f);
    private static readonly RectInt[] RunFrames =
    {
        new(83, 33, 376, 427), new(574, 39, 385, 420), new(1075, 28, 384, 432),
        new(81, 542, 379, 429), new(572, 548, 383, 420), new(1077, 540, 384, 429)
    };
    private static readonly Vector2 BlueRunAtlasSize = new(1341f, 1173f);
    private static readonly RectInt[] BlueRunFrames =
    {
        // Near paw leads in the first pair, far paw leads in the second.
        new(26, 7, 620, 530), new(697, 7, 620, 530),
        new(26, 594, 620, 532), new(697, 594, 620, 532)
    };
    private const float BlueActionHeight = 333f;
    private static readonly Vector2 BlueActionAtlasSize = new(1254f, 1254f);
    private static readonly Vector2 BlueStaffReleaseOffset = new((812f - 580f) / BlueActionHeight, (193f - 373f) / BlueActionHeight);
    private static readonly (RectInt Crop, int Center)[] BlueActionFrames =
    {
        (new RectInt(36, 52, 304, 321), 202), (new RectInt(418, 42, 439, 331), 580), (new RectInt(879, 38, 347, 335), 1040),
        (new RectInt(34, 442, 326, 346), 227), (new RectInt(401, 440, 383, 348), 622), (new RectInt(873, 448, 340, 340), 1047),
        (new RectInt(33, 865, 327, 339), 209), (new RectInt(397, 881, 384, 323), 545), (new RectInt(810, 946, 431, 258), 974)
    };

    [SerializeField] private int mode;
    [SerializeField] private int wizardStyle;
    [SerializeField] private int gait;
    [SerializeField] private bool critical = true;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool slowMotion;
    [SerializeField] private float time = .45f;
    private bool playing;
    private double lastUpdate;

    private Texture2D runAtlas;
    private Texture2D blueRunAtlas;
    private Texture2D blueActionAtlas;
    private Texture2D background;
    private Texture2D shadow;
    private Texture2D spotlight;
    private Texture2D flash;
    private Texture2D bolt;
    private Sprite blueWizard;
    private Sprite purpleWizard;
    private Sprite knight;
    private Sprite[] flying;
    private Sprite[] casting;
    private Sprite[] hurt;
    private Sprite[] defeated;
    private Texture2D[] stones;
    private GUIStyle damageLabel;

    [MenuItem("Tools/FX/Combat Feel Preview")]
    private static void Open()
    {
        var window = GetWindow<CombatFeelPreview>("Combat Feel Preview");
        window.Show();
        window.Play();
    }

    private void OnEnable()
    {
        minSize = new Vector2(540f, 455f);
        runAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(RunAtlasPath);
        blueRunAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(BlueRunAtlasPath);
        blueActionAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(BlueActionAtlasPath);
        background = LoadTexture("AssetHome/BackGroundHome.png");
        blueWizard = AssetDatabase.LoadAssetAtPath<Sprite>(BlueWizardPath);
        purpleWizard = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Player.png");
        knight = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Enemies/Metal/Enemy_KySiSat.png");
        flying = LoadFrames("FlyIdel");
        casting = LoadFrames("Atack");
        hurt = LoadFrames("Hit");
        defeated = LoadFrames("Died");
        flash = LoadTexture("FireBomb/Fire_03_Flash.png");
        bolt = LoadTexture("FireBomb/Fire_01_Ember.png");
        stones = Array.ConvertAll(StoneFiles, name => LoadTexture(name + ".png"));
        shadow = CreateShadow();
        spotlight = CreateSpotlight();
    }

    private void OnDisable()
    {
        if (shadow) DestroyImmediate(shadow);
        if (spotlight) DestroyImmediate(spotlight);
    }

    private void OnGUI()
    {
        int selectedMode;
        using (new EditorGUILayout.HorizontalScope())
        {
            selectedMode = GUILayout.Toolbar(mode, Modes);
            wizardStyle = EditorGUILayout.Popup(wizardStyle, WizardStyles, GUILayout.Width(115f));
        }
        if (selectedMode != mode)
        {
            mode = selectedMode;
            time = 0f;
            Play();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(playing ? "Tạm dừng" : "Phát", GUILayout.Width(88f)))
            {
                if (playing) playing = false;
                else Play();
            }
            if (GUILayout.Button("Phát lại", GUILayout.Width(76f)))
            {
                time = 0f;
                Play();
            }
            loop = GUILayout.Toggle(loop, "Lặp", GUILayout.Width(46f));
            slowMotion = GUILayout.Toggle(slowMotion, "Nửa tốc độ", GUILayout.Width(87f));
            GUILayout.FlexibleSpace();
            if (mode == 0) gait = GUILayout.Toolbar(gait, Gaits, GUILayout.Width(178f));
            else critical = GUILayout.Toggle(critical, "Player chí mạng", GUILayout.Width(122f));
        }

        EditorGUI.BeginChangeCheck();
        float sample = EditorGUILayout.Slider("Thời gian (giây)", time, 0f, Durations[mode]);
        if (EditorGUI.EndChangeCheck())
        {
            time = sample;
            playing = false;
        }

        bool useBlueWizard = wizardStyle == 0;
        Sprite player = useBlueWizard ? blueWizard : purpleWizard;
        if (!player || !knight || !background)
        {
            EditorGUILayout.HelpBox("Thiếu sprite Player, Kỵ Sĩ Sắt hoặc nền trận đấu.", MessageType.Error);
            return;
        }
        if (mode == 0 && gait == 0 && !(useBlueWizard ? blueRunAtlas : runAtlas))
            EditorGUILayout.HelpBox("Đang dùng tư thế đứng để minh họa nhịp nhún. Atlas bước chạy chưa sẵn sàng.", MessageType.Info);

        Rect area = GUILayoutUtility.GetRect(1f, 10000f, 300f, 10000f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type != EventType.Repaint || area.width < 1f || area.height < 1f) return;
        damageLabel ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
        EditorGUI.DrawRect(area, PanelColor);
        if (mode != 2 && mode != 3)
        {
            DrawArena(area, player, useBlueWizard);
            return;
        }

        float boardSize = Mathf.Clamp(area.height * .44f, 132f, 260f);
        var arena = new Rect(area.x, area.y, area.width, area.height - boardSize - 18f);
        DrawArena(arena, player, useBlueWizard);
        DrawBoard(new Rect(area.center.x - boardSize * .5f, arena.yMax + 8f, boardSize, boardSize), mode == 3 ? 6 : 5);
    }

    private void Play()
    {
        if (time >= Durations[mode]) time = 0f;
        lastUpdate = EditorApplication.timeSinceStartup;
        playing = true;
        Repaint();
    }

    private void Update()
    {
        if (!playing) return;
        double now = EditorApplication.timeSinceStartup;
        time += (float)(now - lastUpdate) * (slowMotion ? .5f : 1f);
        lastUpdate = now;
        if (time >= Durations[mode])
        {
            time = loop ? Mathf.Repeat(time, Durations[mode]) : Durations[mode];
            playing = loop;
        }
        Repaint();
    }

    private void DrawArena(Rect area, Sprite player, bool useBlueWizard)
    {
        GUI.BeginGroup(area);
        float w = area.width, h = area.height;
        Vector2 center = area.size * .5f;
        bool marching = mode == 0;
        bool duel = mode == 1;
        bool defeat = mode == 5;
        bool playerAttacks = !marching && !defeat;
        float launch = duel || mode == 4 ? .74f : .97f;
        float firstHit = launch + .26f;
        float enemyHit = defeat ? 1.08f : 2.06f;
        float contact = playerAttacks ? time - firstHit : -1f;
        float counterContact = duel || defeat ? time - enemyHit : -1f;
        float zoomAmount = mode == 3 ? Ramp(.81f, .95f, time) * (1f - Ramp(1.26f, 1.44f, time)) : 0f;
        float zoom = 1f + .14f * zoomAmount;
        float shake = critical && contact is >= 0f and < .13f
            ? Mathf.Sin(contact * 133f) * (1f - contact / .13f) * 3.2f : 0f;
        Vector2 pivot = center + new Vector2(-w * .055f, h * .07f) * zoomAmount;
        Vector2 Project(Vector2 p) => center + (p - pivot) * zoom + new Vector2(shake, 0f);

        float scroll = marching ? Mathf.Min(time, 2.55f) * w * .14f : 0f;
        Vector2 backdrop = Project(new Vector2(-w * .12f - scroll, 0f));
        GUI.DrawTextureWithTexCoords(new Rect(backdrop.x, backdrop.y - (zoom - 1f) * h * .5f, w * 1.60f * zoom, h * zoom * 1.25f),
            background, new Rect(0f, .36f, 1f, .38f));

        float playerX = marching ? Mathf.Lerp(.16f, .34f, Ramp(0f, .88f, time)) : .30f;
        float knightX = marching ? Mathf.Lerp(1.12f, .74f, Ramp(1.55f, 2.66f, time)) : .72f;
        if (duel || defeat)
            knightX -= .31f * Ramp(enemyHit - .30f, enemyHit, time) * (1f - Ramp(enemyHit + .04f, enemyHit + .39f, time));
        bool running = marching && time < (useBlueWizard && gait == 0 ? 2.50f : 2.52f);
        bool knightSteps = marching && time is > 1.55f and < 2.66f
            || (duel || defeat) && time > enemyHit - .30f && time < enemyHit;
        float phase = Mathf.Repeat(time / (useBlueWizard && gait == 0 ? .50f : .54f), 1f);
        float lift = StepLift(phase);
        float bounce = running ? (gait == 0 ? (useBlueWizard ? 0f : lift * .045f) : .15f + Mathf.Sin(time * 9f) * .025f) : 0f;
        float knightBounce = knightSteps ? .043f * StepLift(Mathf.Repeat((time + .08f) / .48f, 1f)) : 0f;
        float playerSize = Mathf.Min(h * .55f, w * .24f) * zoom;
        float knightSize = playerSize * 1.04f;
        Vector2 playerGround = Project(new Vector2(w * playerX, h * .82f));
        Vector2 knightGround = Project(new Vector2(w * knightX, h * .82f));
        if (zoomAmount > 0f)
        {
            EditorGUI.DrawRect(new Rect(0f, 0f, w, h), new Color(.04f, .06f, .12f, .54f * zoomAmount));
            DrawSpotlightGround(playerGround, playerSize, zoomAmount);
        }
        DrawPawnShadow(playerGround, playerSize, bounce);
        DrawPawnShadow(knightGround, knightSize, knightBounce);
        if (running && gait == 0) DrawStepDust(playerGround, playerSize, phase);
        if (knightSteps) DrawStepDust(knightGround, knightSize, Mathf.Repeat(time / .48f, 1f));

        float playerRecoil = defeat ? Ramp(0f, .16f, counterContact) : Recoil(counterContact, useBlueWizard ? .37f : .19f);
        float knightRecoil = Recoil(contact, critical ? .22f : .17f);
        Vector2 playerFeet = playerGround + new Vector2(-playerRecoil * playerSize * .10f, -playerSize * (bounce + playerRecoil * .028f));
        Vector2 knightFeet = knightGround + new Vector2(knightRecoil * knightSize * (critical ? .15f : .082f), -knightSize * (knightBounce + knightRecoil * .04f));
        float squash = 0f;
        if (running && gait == 0)
            squash = useBlueWizard ? .027f * Mathf.Max(0f, -Mathf.Sin(phase * Mathf.PI * 4f)) : .05f * (1f - lift);
        float poseHeight = playerSize * (1f - squash - (useBlueWizard ? 0f : playerRecoil * .065f));
        float attackAge = playerAttacks ? time - launch : float.NegativeInfinity;
        Vector2 boltOrigin = playerGround + new Vector2(playerSize * .29f, -playerSize * .43f);
        if (running && gait == 0 && (useBlueWizard ? blueRunAtlas : runAtlas))
        {
            if (useBlueWizard)
                DrawRunFrame(blueRunAtlas, BlueRunAtlasSize, BlueRunFrames[(int)(phase * BlueRunFrames.Length)], 525f,
                    playerFeet, poseHeight, false);
            else
                DrawRunFrame(runAtlas, RunAtlasSize, RunFrames[(int)(phase * RunFrames.Length)], 432f,
                    playerFeet, poseHeight, FlipPurpleWizardToFaceRight);
        }
        else if (useBlueWizard)
        {
            DrawBlueAction(player, playerFeet, poseHeight, attackAge, counterContact, defeat);
            boltOrigin = playerGround + BlueStaffReleaseOffset * playerSize;
        }
        else
        {
            bool attacking = attackAge is >= -.08f and < .20f;
            Sprite pose = running && gait == 1 ? Frame(flying, time * 6f, player)
                : defeat && counterContact >= 0f ? HoldFrame(defeated, counterContact * 8f, player)
                : playerRecoil > .12f ? Frame(hurt, 0f, player)
                : attacking ? Frame(casting, (attackAge + .08f) * 11f, player) : player;
            DrawActor(pose, playerFeet, poseHeight, FlipPurpleWizardToFaceRight, -playerRecoil * 13f);
        }
        DrawActor(knight, knightFeet, knightSize * (1f - knightRecoil * .065f), true,
            knightRecoil * (critical ? 17f : 10f) - (knightSteps ? 5f : 0f));

        if (zoomAmount > 0f) DrawSpotlightBeam(playerGround, playerSize, zoomAmount);
        float flight = (time - launch) / (firstHit - launch);
        if (playerAttacks && flight is >= 0f and < 1f)
            DrawBolt(boltOrigin, knightGround, playerSize, flight);
        if (contact >= 0f) DrawImpact(knightGround, knightSize, contact, critical, critical ? "CRIT!  −128" : "−64");
        if (counterContact >= 0f) DrawImpact(playerGround, playerSize, counterContact, false, "−48");
        GUI.EndGroup();
    }

    private void DrawBlueAction(Sprite player, Vector2 feet, float height, float attackAge, float hitAge, bool defeat)
    {
        int frame = -1;
        if (hitAge >= 0f && defeat)
            frame = hitAge < .085f ? 3 : hitAge < .25f ? 6 : hitAge < .45f ? 7 : 8;
        else if (hitAge is >= 0f and < .36f)
            frame = hitAge < .075f ? 3 : hitAge < .20f ? 4 : 5;
        else if (attackAge is >= -.24f and < .29f)
            frame = attackAge < 0f ? 0 : attackAge < .115f ? 1 : 2;

        if (frame < 0 || !blueActionAtlas)
        {
            DrawActor(player, feet, height, false, 0f);
            return;
        }

        var (crop, center) = BlueActionFrames[frame];
        DrawRunFrame(blueActionAtlas, BlueActionAtlasSize, crop, BlueActionHeight,
            feet + Vector2.right * ((crop.center.x - center) * height / BlueActionHeight), height, false);
    }

    private static void DrawRunFrame(Texture2D atlas, Vector2 atlasSize, RectInt pixels, float referenceHeight,
        Vector2 feet, float height, bool flip)
    {
        float scale = height / referenceHeight;
        float width = pixels.width * scale;
        float visibleHeight = pixels.height * scale;
        var uv = new Rect(pixels.x / atlasSize.x, 1f - pixels.yMax / atlasSize.y,
            pixels.width / atlasSize.x, pixels.height / atlasSize.y);
        uv = FaceDirection(uv, flip);
        DrawTexture(atlas, new Rect(feet.x - width * .5f, feet.y - visibleHeight, width, visibleHeight), uv, Color.white);
    }

    private void DrawSpotlightGround(Vector2 feet, float height, float strength)
    {
        DrawTexture(shadow, new Rect(feet.x - height * .69f, feet.y - height * .22f, height * 1.38f, height * .42f),
            new Rect(0f, 0f, 1f, 1f), new Color(1f, .64f, .16f, .65f * strength));
        DrawTexture(shadow, new Rect(feet.x - height * .48f, feet.y - height * .105f, height * .96f, height * .21f),
            new Rect(0f, 0f, 1f, 1f), new Color(1f, .91f, .42f, .90f * strength));
    }

    private void DrawSpotlightBeam(Vector2 feet, float height, float strength)
    {
        float width = height * 1.42f;
        DrawTexture(spotlight, new Rect(feet.x - width * .5f, -5f, width, feet.y + height * .05f + 5f),
            new Rect(0f, 0f, 1f, 1f), new Color(1f, .84f, .29f, .78f * strength));

        for (int i = 0; i < 6; i++)
        {
            float rise = Mathf.Repeat(time * .9f + i * .38f, 1f);
            float x = Mathf.Sin(i * 5.9f + time * 2f) * height * .35f;
            float y = rise * height * .75f;
            float size = height * (.018f + (i % 3) * .007f);
            DrawTexture(shadow, new Rect(feet.x + x - size * .5f, feet.y - y, size, size * 1.5f),
                new Rect(0f, 0f, 1f, 1f), new Color(1f, .91f, .40f, Mathf.Sin(rise * Mathf.PI) * strength));
        }
    }

    private void DrawPawnShadow(Vector2 feet, float height, float lift)
    {
        float width = height * (.61f - lift * .8f);
        DrawTexture(shadow, new Rect(feet.x - width * .5f, feet.y - height * .069f, width, height * .146f),
            new Rect(0f, 0f, 1f, 1f), new Color(.22f, .15f, .10f, .34f - lift * .50f));
    }

    private void DrawStepDust(Vector2 feet, float height, float phase)
    {
        float step = Mathf.Repeat(phase * 2f, 1f);
        float size = height * Mathf.Lerp(.14f, .28f, step);
        var center = feet + new Vector2(-height * (.16f + .42f * step), -height * .04f * step);
        DrawTexture(shadow, new Rect(center.x - size * .5f, center.y - size * .23f, size, size * .46f),
            new Rect(0f, 0f, 1f, 1f), new Color(.88f, .68f, .38f, .45f * (1f - step)));
    }

    private void DrawBolt(Vector2 origin, Vector2 to, float height, float t)
    {
        Vector2 target = to - Vector2.up * (height * .47f);
        for (int i = 3; i >= 0; i--)
        {
            float progress = Mathf.Clamp01(t - i * .095f);
            Vector2 p = Vector2.Lerp(origin, target, progress) - Vector2.up * (Mathf.Sin(progress * Mathf.PI) * height * .16f);
            float size = height * (.34f - i * .051f);
            DrawTexture(bolt, new Rect(p.x - size * .5f, p.y - size * .5f, size, size),
                new Rect(0f, 0f, 1f, 1f), new Color(1f, 1f, 1f, 1f - i * .22f));
        }
    }

    private void DrawImpact(Vector2 feet, float height, float age, bool crit, string label)
    {
        if (age > .52f) return;
        float glow = 1f - Ramp(.025f, .20f, age);
        float size = height * Mathf.Lerp(.39f, crit ? 1.05f : .70f, Ramp(0f, .12f, age));
        Vector2 p = feet - Vector2.up * (height * .52f);
        DrawTexture(flash, new Rect(p.x - size * .5f, p.y - size * .5f, size, size), new Rect(0f, 0f, 1f, 1f),
            new Color(1f, crit ? .88f : 1f, crit ? .64f : 1f, glow));

        float opacity = 1f - Ramp(.25f, .52f, age);
        var labelRect = new Rect(feet.x - 82f, feet.y - height * (.77f + .30f * Ramp(0f, .24f, age)), 164f, 29f);
        damageLabel.fontSize = Mathf.Clamp(Mathf.RoundToInt(height * (crit ? .17f : .14f)), 12, 26);
        damageLabel.normal.textColor = new Color(.16f, .10f, .08f, opacity);
        GUI.Label(new Rect(labelRect.position + Vector2.one * 1.5f, labelRect.size), label, damageLabel);
        damageLabel.normal.textColor = crit ? new Color(1f, .80f, .28f, opacity) : new Color(1f, .98f, .88f, opacity);
        GUI.Label(labelRect, label, damageLabel);
    }

    private void DrawBoard(Rect board, int matched)
    {
        EditorGUI.DrawRect(board, new Color(.225f, .29f, .37f));
        float cell = board.width / 6f;
        for (int row = 0; row < 6; row++)
        for (int col = 0; col < 6; col++)
        {
            var tile = new Rect(board.x + col * cell + 1.5f, board.y + row * cell + 1.5f, cell - 3f, cell - 3f);
            bool selected = row == 2 && col < matched;
            float progress = selected ? Ramp(.38f, .61f, time) : 0f;
            Color border = selected && time < .54f ? new Color(.82f, .54f, .20f) : new Color(.16f, .208f, .27f);
            EditorGUI.DrawRect(tile, border);
            tile = new Rect(tile.position + Vector2.one * 2f, tile.size - Vector2.one * 4f);
            EditorGUI.DrawRect(tile, new Color(.125f, .161f, .22f));
            int stone = selected && time < .61f ? 0 : 1 + (row * 3 + col + (selected ? 1 : 0)) % 4;
            Rect stoneRect = new(tile.position + Vector2.one * 2f, tile.size - Vector2.one * 4f);
            if (selected && time >= .61f) stoneRect.y -= (1f - Ramp(.61f, .82f, time)) * cell * .85f;
            DrawTexture(stones[stone], stoneRect, new Rect(0f, 0f, 1f, 1f),
                new Color(1f, 1f, 1f, selected && time < .61f ? 1f - progress : 1f));
        }
    }

    private static void DrawActor(Sprite sprite, Vector2 feet, float height, bool flip, float angle)
    {
        Rect pixels = sprite.rect;
        float width = height * pixels.width / pixels.height;
        var uv = new Rect(pixels.x / sprite.texture.width, pixels.y / sprite.texture.height,
            pixels.width / sprite.texture.width, pixels.height / sprite.texture.height);
        uv = FaceDirection(uv, flip);
        Matrix4x4 original = GUI.matrix;
        if (angle != 0f) GUIUtility.RotateAroundPivot(angle, feet);
        DrawTexture(sprite.texture, new Rect(feet.x - width * .5f, feet.y - height, width, height), uv, Color.white);
        GUI.matrix = original;
    }

    private static Rect FaceDirection(Rect uv, bool flip)
    {
        return flip ? new Rect(uv.xMax, uv.y, -uv.width, uv.height) : uv;
    }

    private static void DrawTexture(Texture texture, Rect rect, Rect uv, Color color)
    {
        if (!texture || color.a <= .001f) return;
        Color before = GUI.color;
        GUI.color = color;
        GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
        GUI.color = before;
    }

    private static Sprite[] LoadFrames(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"Assets/Project/Animation/AnimationPlayer/{name}.anim");
        if (!clip) return Array.Empty<Sprite>();
        foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            if (binding.propertyName == "m_Sprite")
                return Array.ConvertAll(AnimationUtility.GetObjectReferenceCurve(clip, binding), key => (Sprite)key.value);
        }
        return Array.Empty<Sprite>();
    }

    private static Texture2D CreateShadow()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 point = new((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
            float alpha = 1f - Ramp(.12f, 1f, point.sqrMagnitude);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D CreateSpotlight()
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float distanceFromFloor = y / (size - 1f);
            float halfWidth = Mathf.Lerp(.36f, .10f, distanceFromFloor);
            float intensity = Mathf.Lerp(.31f, .78f, distanceFromFloor) * Ramp(0f, .045f, distanceFromFloor);
            for (int x = 0; x < size; x++)
            {
                float distanceFromCenter = Mathf.Abs(x / (size - 1f) - .5f);
                float edge = 1f - Ramp(halfWidth * .83f, halfWidth * 1.10f, distanceFromCenter);
                float halo = 1f - Ramp(halfWidth * .55f, halfWidth * 1.37f, distanceFromCenter);
                float alpha = (edge * .82f + halo * .18f) * intensity;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Sprite Frame(Sprite[] frames, float index, Sprite fallback) => frames.Length == 0
        ? fallback : frames[Mathf.FloorToInt(Mathf.Max(0f, index)) % frames.Length] ?? fallback;
    private static Sprite HoldFrame(Sprite[] frames, float index, Sprite fallback) => frames.Length == 0
        ? fallback : frames[Mathf.Clamp(Mathf.FloorToInt(index), 0, frames.Length - 1)] ?? fallback;
    private static Texture2D LoadTexture(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    private static float Ramp(float start, float end, float t) => Mathf.SmoothStep(0f, 1f, (t - start) / (end - start));
    private static float StepLift(float phase) => Mathf.Pow(Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)), 1.5f);
    private static float Recoil(float age, float duration) => age < 0f ? 0f : Ramp(0f, .038f, age) * (1f - Ramp(.038f, duration, age));
}
