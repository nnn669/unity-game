using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D 接金币小游戏。
/// 整个游戏在运行时由代码生成（不依赖任何场景对象、预制体或美术资源），
/// 方便在纯文本环境下开发，由 GitHub Actions 构建 WebGL 包。
/// 操作：鼠标/触摸左右拖动，或键盘 ← → / A D 移动。
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    const float PLAY_HALF_W = 2.6f;      // 玩法区域半宽（单位）
    const float POINTER_SPEED = 9f;

    enum State { Playing, GameOver }

    class Item
    {
        public Transform tr;
        public float speed;
        public float half;
        public bool bomb;
    }

    Camera cam;
    SpriteRenderer player;
    Sprite roundedSprite;
    Sprite circleSprite;
    readonly List<Item> items = new List<Item>();
    Transform itemRoot;

    float orthoSize = 5f;
    float targetX;
    float spawnTimer;
    float shakeTime;
    float gameOverTime;

    int score;
    int best;
    int lives;
    State state = State.Playing;

    AudioSource audioSource;
    AudioClip coinClip;
    AudioClip bombClip;

    GUIStyle labelStyle;
    int cachedFontSize;
    int cachedHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindObjectOfType<GameBootstrap>() != null) return;
        GameObject go = new GameObject("Game");
        DontDestroyOnLoad(go);
        go.AddComponent<GameBootstrap>();
    }

    void Awake()
    {
        cam = Camera.main;
        if (cam == null)
        {
            GameObject cgo = new GameObject("Main Camera");
            cgo.tag = "MainCamera";
            cam = cgo.AddComponent<Camera>();
            cgo.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.08f, 0.16f, 1f);
        cam.transform.position = new Vector3(0f, 0f, -10f);

        roundedSprite = CreatePillSprite(16, 5f);
        circleSprite = CreatePillSprite(24, 12f);

        GameObject root = new GameObject("Items");
        itemRoot = root.transform;

        GameObject pgo = new GameObject("Player");
        player = pgo.AddComponent<SpriteRenderer>();
        player.sprite = roundedSprite;
        player.color = new Color(0.98f, 0.80f, 0.35f, 1f);
        player.sortingOrder = 10;
        pgo.transform.localScale = new Vector3(1.5f, 0.34f, 1f);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        coinClip = MakeBeep(880f, 0.08f, 0.30f);
        bombClip = MakeBeep(120f, 0.26f, 0.35f);

        best = PlayerPrefs.GetInt("coin_catcher_best", 0);
        ResetGame();
    }

    void ResetGame()
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].tr != null) Destroy(items[i].tr.gameObject);
        }
        items.Clear();

        score = 0;
        lives = 3;
        spawnTimer = 0.4f;
        shakeTime = 0f;
        targetX = 0f;
        state = State.Playing;
        if (player != null)
        {
            Vector3 p = player.transform.position;
            p.x = 0f;
            player.transform.position = p;
        }
    }

    void Update()
    {
        float aspect = Mathf.Max(0.1f, (float)Screen.width / Mathf.Max(1, Screen.height));
        // 竖屏时自动加大视野，保证玩法区域完整可见
        orthoSize = Mathf.Max(5f, (PLAY_HALF_W + 0.7f) / aspect);
        cam.orthographicSize = orthoSize;

        float halfW = orthoSize * aspect;
        float playerY = -orthoSize + 1.5f;

        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            float s = Mathf.Max(0f, shakeTime) * 0.5f;
            cam.transform.position = new Vector3(Random.Range(-s, s), Random.Range(-s, s), -10f);
        }
        else
        {
            cam.transform.position = new Vector3(0f, 0f, -10f);
        }

        if (state == State.Playing)
        {
            HandleInput(halfW);
            MovePlayer(playerY, halfW);
            UpdateSpawner(halfW);
            UpdateItems(playerY, halfW, true);

            if (lives <= 0)
            {
                state = State.GameOver;
                gameOverTime = Time.time;
                if (score > best)
                {
                    best = score;
                    PlayerPrefs.SetInt("coin_catcher_best", best);
                    PlayerPrefs.Save();
                }
            }
        }
        else
        {
            UpdateItems(playerY, halfW, false);
            if (Time.time - gameOverTime > 0.45f && RestartPressed())
            {
                ResetGame();
            }
        }
    }

    void HandleInput(float halfW)
    {
        float limit = Mathf.Max(0.4f, halfW - 0.85f);
        float axis = Input.GetAxisRaw("Horizontal");
        if (Mathf.Abs(axis) > 0.01f)
        {
            targetX = Mathf.Clamp(targetX + axis * POINTER_SPEED * Time.deltaTime, -limit, limit);
        }

        if (Input.GetMouseButton(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Moved)
            || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            Vector3 wp = cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 10f));
            targetX = Mathf.Clamp(wp.x, -limit, limit);
        }
    }

    void MovePlayer(float playerY, float halfW)
    {
        Vector3 p = player.transform.position;
        float limit = Mathf.Max(0.4f, halfW - 0.85f);
        p.x = Mathf.Lerp(p.x, Mathf.Clamp(targetX, -limit, limit), 1f - Mathf.Exp(-16f * Time.deltaTime));
        p.y = playerY;
        player.transform.position = p;
    }

    void UpdateSpawner(float halfW)
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        float interval = Mathf.Max(0.26f, 0.80f - score * 0.012f);
        spawnTimer = Random.Range(interval * 0.7f, interval * 1.25f);

        int count = score > 12 && Random.value < 0.35f ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            SpawnItem(halfW);
        }
    }

    void SpawnItem(float halfW)
    {
        bool bomb = Random.value < Mathf.Min(0.30f, 0.05f + score * 0.008f);
        float spawnX = Random.Range(-(halfW - 0.5f), halfW - 0.5f);

        GameObject go = new GameObject(bomb ? "Bomb" : "Coin");
        go.transform.SetParent(itemRoot, false);
        go.transform.position = new Vector3(spawnX, orthoSize + 0.7f, 0f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bomb ? roundedSprite : circleSprite;
        sr.sortingOrder = 5;

        Item it = new Item();
        it.tr = go.transform;
        it.bomb = bomb;
        if (bomb)
        {
            sr.color = new Color(0.95f, 0.25f, 0.28f, 1f);
            it.half = 0.27f;
            go.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
        }
        else
        {
            sr.color = new Color(1f, 0.86f, 0.30f, 1f);
            it.half = 0.24f;
            go.transform.localScale = new Vector3(0.48f, 0.48f, 1f);
        }

        it.speed = Mathf.Min(8.5f, Random.Range(2.3f, 3.4f) + score * 0.06f);
        items.Add(it);
    }

    void UpdateItems(float playerY, float halfW, bool checkCollision)
    {
        Vector3 pp = player.transform.position;
        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];
            if (it.tr == null)
            {
                items.RemoveAt(i);
                continue;
            }

            Vector3 pos = it.tr.position;
            pos.y -= it.speed * Time.deltaTime;
            it.tr.position = pos;

            bool remove = false;
            if (pos.y < -orthoSize - 0.9f)
            {
                remove = true;
            }
            else if (checkCollision)
            {
                float dx = Mathf.Abs(pos.x - pp.x);
                float dy = pos.y - pp.y;
                if (dx < 0.72f + it.half && dy > -0.35f && dy < 0.62f)
                {
                    Collect(it);
                    remove = true;
                }
            }

            if (remove)
            {
                Destroy(it.tr.gameObject);
                items.RemoveAt(i);
            }
        }
    }

    void Collect(Item it)
    {
        if (it.bomb)
        {
            lives--;
            shakeTime = 0.35f;
            audioSource.PlayOneShot(bombClip);
        }
        else
        {
            score++;
            audioSource.PlayOneShot(coinClip);
        }
    }

    bool RestartPressed()
    {
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0) return true;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R)) return true;
        return false;
    }

    void EnsureStyles()
    {
        int h = Screen.height;
        int fs = Mathf.Max(16, Mathf.RoundToInt(h * 0.040f));
        if (labelStyle != null && cachedFontSize == fs && cachedHeight == h) return;

        cachedHeight = h;
        cachedFontSize = fs;
        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = fs;
        labelStyle.normal.textColor = Color.white;
        labelStyle.alignment = TextAnchor.UpperLeft;
    }

    void DrawText(string text, float x, float y, int size, TextAnchor anchor, Color color)
    {
        GUIStyle style = new GUIStyle(labelStyle);
        style.fontSize = size;
        style.alignment = anchor;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
        GUI.Label(new Rect(x + 2f, y + 2f, Screen.width, size * 2f), text, style);
        style.normal.textColor = color;
        GUI.Label(new Rect(x, y, Screen.width, size * 2f), text, style);
    }

    void OnGUI()
    {
        if (labelStyle == null) EnsureStyles();

        int pad = Mathf.RoundToInt(Screen.height * 0.03f);
        int fs = cachedFontSize;

        // 顶部信息栏
        DrawText("SCORE " + score, pad, pad, fs, TextAnchor.UpperLeft, Color.white);
        DrawText("BEST " + best, -pad, pad, fs, TextAnchor.UpperRight, new Color(1f, 0.86f, 0.30f, 1f));

        // 生命
        string hearts = "";
        for (int i = 0; i < Mathf.Max(0, lives); i++) hearts += "<3 ";
        if (lives <= 0) hearts = "0";
        DrawText(hearts.Trim(), 0, pad, fs, TextAnchor.UpperCenter, new Color(0.95f, 0.35f, 0.38f, 1f));

        // 操作提示（前几秒）
        if (score == 0 && state == State.Playing)
        {
            int small = Mathf.Max(12, Mathf.RoundToInt(fs * 0.62f));
            DrawText("DRAG / ARROWS TO MOVE", 0, Screen.height - pad - small * 2, small,
                TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.55f));
        }

        // 结束界面
        if (state == State.GameOver)
        {
            Rect box = new Rect(0f, Screen.height * 0.32f, Screen.width, Screen.height * 0.36f);
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.62f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = prev;

            int big = Mathf.RoundToInt(fs * 1.9f);
            int mid = Mathf.RoundToInt(fs * 1.0f);
            DrawText("GAME OVER", 0, Screen.height * 0.35f, big, TextAnchor.UpperCenter, new Color(1f, 0.40f, 0.40f, 1f));
            DrawText("SCORE " + score, 0, Screen.height * 0.45f, mid, TextAnchor.UpperCenter, Color.white);
            DrawText("TAP TO PLAY AGAIN", 0, Screen.height * 0.52f, mid, TextAnchor.UpperCenter, new Color(0.85f, 0.90f, 1f, 0.9f));
        }
    }

    // ---------- 程序化生成资源 ----------

    /// <summary>生成一个圆角矩形（cornerRadius 取一半即圆形）的白色图片，用 SpriteRenderer.color 上色。</summary>
    static Sprite CreatePillSprite(int size, float cornerRadius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float cx = Mathf.Clamp(px, cornerRadius, size - cornerRadius);
                float cy = Mathf.Clamp(py, cornerRadius, size - cornerRadius);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float a = Mathf.Clamp01(cornerRadius - d + 0.5f);
                Color c = Color.white;
                c.a = a;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    /// <summary>程序化生成一声短促的正弦音效。</summary>
    static AudioClip MakeBeep(float freq, float duration, float volume)
    {
        const int rate = 22050;
        int samples = Mathf.CeilToInt(rate * duration);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / rate;
            float env = 1f - (float)i / samples;
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * volume;
        }
        AudioClip clip = AudioClip.Create("beep", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
