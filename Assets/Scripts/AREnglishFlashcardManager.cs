// FILE: Assets/Scripts/AREnglishFlashcardManager.cs
// CONTOH PROJEK NO. 43 — AR FLASHCARD BAHASA INGGRIS 3D (AUDIO NATIVE EN-US / EN-GB!)
// Menggunakan Android Native TextToSpeech (Locale.US / Locale.UK) untuk pengucapan Inggris akurat
// tanpa file MP3 eksternal besar + SFX kuis prosedural AudioClip.Create!
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class AREnglishFlashcardManager : MonoBehaviour
{
    public string namaMahasiswa = "Rosidin, S.Kom., M.Kom.";
    public string nimMahasiswa = "DOSEN-RPL";

    private struct FlashcardData
    {
        public string word;
        public string ipa;
        public string arti;
        public Color color;
        public string shapeType;
        public FlashcardData(string w, string i, string a, Color c, string s)
        { word = w; ipa = i; arti = a; color = c; shapeType = s; }
    }

    private readonly FlashcardData[] _cards = new[]
    {
        new FlashcardData("APPLE",  "/ˈæp.əl/",   "Apel",   new Color(0.88f, 0.14f, 0.18f), "apple"),
        new FlashcardData("CAR",    "/kɑːr/",     "Mobil",  new Color(0.12f, 0.45f, 0.90f), "car"),
        new FlashcardData("ROCKET", "/ˈrɒk.ɪt/",  "Roket",  new Color(0.92f, 0.94f, 0.97f), "rocket"),
        new FlashcardData("HOUSE",  "/haʊs/",     "Rumah",  new Color(0.95f, 0.85f, 0.65f), "house"),
        new FlashcardData("ROBOT",  "/ˈroʊ.bɒt/", "Robot",  new Color(0.22f, 0.68f, 0.88f), "robot"),
        new FlashcardData("PLANET", "/ˈplæn.ɪt/", "Planet", new Color(0.18f, 0.56f, 0.92f), "planet"),
    };

    private int _idx = 0;
    private bool _useUkAccent = false;
    private bool _quizMode = false;
    private int _quizTarget = 0;
    private int _score = 0;
    private float _yawDeg = 20f;
    private GameObject _modelRoot;
    private Text _hudText;
    private Text _accentBtnText;
    private GameObject _quizPanel;
    private AudioSource _audio;
    private AudioClip _sfxCorrect;
    private AudioClip _sfxWrong;
    private int _utterCounter = 0;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _tts;
    private bool _ttsReady = false;

    private class TtsInitListener : AndroidJavaProxy
    {
        private readonly AREnglishFlashcardManager _owner;
        public TtsInitListener(AREnglishFlashcardManager owner)
            : base("android.speech.tts.TextToSpeech$OnInitListener")
        {
            _owner = owner;
        }
        public void onInit(int status)
        {
            if (status == 0) // TextToSpeech.SUCCESS
            {
                _owner._ttsReady = true;
                _owner.ApplyTtsLocale();
            }
        }
    }
#endif

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
        _audio.playOnAwake = false;
        _sfxCorrect = MakeChime(true);
        _sfxWrong = MakeChime(false);
        InitNativeTts();
    }

    void Start()
    {
        BuildUi();
        BuildCardModel(new Vector3(0f, -0.28f, 1.15f));
        RefreshHud();
    }

    private void InitNativeTts()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new TtsInitListener(this));
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[TTS] Init gagal: " + e.Message);
        }
#endif
    }

    private void ApplyTtsLocale()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_tts == null || !_ttsReady) return;
        try
        {
            var locale = new AndroidJavaObject("java.util.Locale", "en", _useUkAccent ? "GB" : "US");
            _tts.Call<int>("setLanguage", locale);
            _tts.Call<int>("setSpeechRate", 0.88f);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[TTS] Locale gagal: " + e.Message);
        }
#endif
    }

    public void SpeakWord(string textOverride = null)
    {
        string text = string.IsNullOrEmpty(textOverride) ? _cards[_idx].word : textOverride;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_tts != null && _ttsReady)
        {
            try
            {
                ApplyTtsLocale();
                _utterCounter++;
                _tts.Call<int>("speak", text, 0, null, "ar_fc_" + _utterCounter);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[TTS] Speak error: " + e.Message);
            }
        }
#else
        Debug.Log($"[TTS {(_useUkAccent ? "en-GB" : "en-US")}]: {text}");
#endif
    }

    private AudioClip MakeChime(bool correct)
    {
        const int sr = 22050;
        int len = Mathf.RoundToInt(sr * (correct ? 0.45f : 0.28f));
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * (correct ? 5.5f : 7.0f));
            float f = correct ? (t < 0.14f ? 523.25f : (t < 0.26f ? 659.25f : 783.99f)) : 210f;
            data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.55f;
        }
        var clip = AudioClip.Create(correct ? "SfxCorrect" : "SfxWrong", len, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private Material CreateMat(Color c, bool metal = false)
    {
        Shader sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal ? 0.55f : 0.08f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", metal ? 0.65f : 0.35f);
        return m;
    }

    private GameObject AddPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color col, Vector3 euler = default, bool metal = false)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = "CardPart_" + type;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localEulerAngles = euler;
        g.GetComponent<MeshRenderer>().sharedMaterial = CreateMat(col, metal);
        return g;
    }

    private void BuildCardModel(Vector3 worldPos)
    {
        if (_modelRoot != null) Destroy(_modelRoot);
        FlashcardData c = _cards[_idx];

        _modelRoot = new GameObject("CardModel");
        _modelRoot.transform.position = worldPos;
        _modelRoot.transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);

        // Podium kartu flashcard tipis
        AddPart(_modelRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f), new Vector3(0.46f, 0.015f, 0.46f), new Color(0.95f, 0.96f, 0.98f));

        if (c.shapeType == "apple")
        {
            AddPart(_modelRoot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.22f, 0.24f), c.color);
            AddPart(_modelRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.022f, 0.04f, 0.022f), new Color(0.38f, 0.22f, 0.10f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0.06f, 0.27f, 0f), new Vector3(0.09f, 0.02f, 0.04f), new Color(0.16f, 0.72f, 0.26f), new Vector3(0f, 0f, 22f));
        }
        else if (c.shapeType == "car")
        {
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.09f, 0f), new Vector3(0.22f, 0.08f, 0.42f), c.color, default, true);
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.02f), new Vector3(0.18f, 0.08f, 0.22f), new Color(0.78f, 0.88f, 0.98f), default, true);
            Vector3[] wpos = {
                new Vector3(-0.12f, 0.05f, 0.12f), new Vector3(0.12f, 0.05f, 0.12f),
                new Vector3(-0.12f, 0.05f, -0.12f), new Vector3(0.12f, 0.05f, -0.12f)
            };
            foreach (var wp in wpos)
                AddPart(_modelRoot.transform, PrimitiveType.Cylinder, wp, new Vector3(0.08f, 0.02f, 0.08f), new Color(0.12f, 0.12f, 0.14f), new Vector3(0f, 0f, 90f));
        }
        else if (c.shapeType == "rocket")
        {
            AddPart(_modelRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.19f, 0f), new Vector3(0.12f, 0.14f, 0.12f), c.color, default, true);
            AddPart(_modelRoot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0f), new Vector3(0.12f, 0.13f, 0.12f), new Color(0.90f, 0.18f, 0.18f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0.09f, 0.08f, 0f), new Vector3(0.08f, 0.10f, 0.02f), new Color(0.90f, 0.18f, 0.18f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(-0.09f, 0.08f, 0f), new Vector3(0.08f, 0.10f, 0.02f), new Color(0.90f, 0.18f, 0.18f));
            AddPart(_modelRoot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.21f, 0.06f), new Vector3(0.05f, 0.05f, 0.02f), new Color(0.18f, 0.65f, 0.95f));
        }
        else if (c.shapeType == "house")
        {
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.28f, 0.20f, 0.24f), c.color);
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.28f, 0.12f, 0.28f), new Color(0.76f, 0.26f, 0.18f), new Vector3(0f, 45f, 0f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.125f), new Vector3(0.07f, 0.11f, 0.02f), new Color(0.36f, 0.20f, 0.10f));
        }
        else if (c.shapeType == "robot")
        {
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.19f, 0.18f, 0.13f), c.color, default, true);
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.27f, 0f), new Vector3(0.15f, 0.12f, 0.13f), new Color(0.80f, 0.85f, 0.92f), default, true);
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0f, 0.27f, 0.068f), new Vector3(0.10f, 0.04f, 0.015f), new Color(0.10f, 0.95f, 0.85f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(-0.13f, 0.13f, 0f), new Vector3(0.05f, 0.14f, 0.05f), new Color(0.65f, 0.72f, 0.82f));
            AddPart(_modelRoot.transform, PrimitiveType.Cube, new Vector3(0.13f, 0.13f, 0f), new Vector3(0.05f, 0.14f, 0.05f), new Color(0.65f, 0.72f, 0.82f));
        }
        else // planet
        {
            AddPart(_modelRoot.transform, PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.22f, 0.22f, 0.22f), c.color);
            AddPart(_modelRoot.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.005f, 0.36f), new Color(0.95f, 0.80f, 0.42f), new Vector3(18f, 0f, 22f));
        }
    }

    public void StepCard(int delta)
    {
        _quizMode = false;
        ClearQuizButtons();
        _idx = (_idx + delta + _cards.Length) % _cards.Length;
        Vector3 pos = _modelRoot != null ? _modelRoot.transform.position : new Vector3(0f, -0.28f, 1.15f);
        BuildCardModel(pos);
        RefreshHud();
        SpeakWord();
    }

    public void ToggleAccent()
    {
        _useUkAccent = !_useUkAccent;
        if (_accentBtnText != null) _accentBtnText.text = _useUkAccent ? "en-GB" : "en-US";
        SpeakWord();
        RefreshHud();
    }

    public void ToggleQuiz()
    {
        _quizMode = !_quizMode;
        ClearQuizButtons();
        if (!_quizMode) { RefreshHud(); return; }

        _quizTarget = Random.Range(0, _cards.Length);
        _idx = _quizTarget;
        Vector3 pos = _modelRoot != null ? _modelRoot.transform.position : new Vector3(0f, -0.28f, 1.15f);
        BuildCardModel(pos);
        SpeakWord(_cards[_quizTarget].word);

        for (int i = 0; i < _cards.Length; i++)
        {
            int captured = i;
            MakeButton(_quizPanel.transform, _cards[i].word, new Color(0.06f, 0.14f, 0.28f), () => AnswerQuiz(captured));
        }
        RefreshHud();
    }

    private void AnswerQuiz(int choice)
    {
        if (choice == _quizTarget)
        {
            _score += 10;
            _audio.PlayOneShot(_sfxCorrect, 0.9f);
            SpeakWord("Correct! " + _cards[_quizTarget].word);
            _quizMode = false;
            ClearQuizButtons();
        }
        else
        {
            _audio.PlayOneShot(_sfxWrong, 0.9f);
            SpeakWord("Try again");
        }
        RefreshHud();
    }

    public void ResetFront()
    {
        Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
        if (cam == null || _modelRoot == null) return;
        _modelRoot.transform.position = cam.transform.position + cam.transform.forward * 1.15f + Vector3.down * 0.18f;
    }

    private void ClearQuizButtons()
    {
        if (_quizPanel == null) return;
        foreach (Transform ch in _quizPanel.transform) Destroy(ch.gameObject);
    }

    private void BuildUi()
    {
        var canvasGo = new GameObject("MP43_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        // HUD Atas
        var hudPanel = new GameObject("HUD_Panel", typeof(RectTransform), typeof(Image));
        hudPanel.transform.SetParent(canvasGo.transform, false);
        var hRt = hudPanel.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = new Vector2(0f, -60f);
        hRt.sizeDelta = new Vector2(-48f, 220f);
        hudPanel.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.85f);

        var tGo = new GameObject("HUD_Text", typeof(RectTransform), typeof(Text));
        tGo.transform.SetParent(hudPanel.transform, false);
        var tRt = tGo.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(20f, 12f); tRt.offsetMax = new Vector2(-20f, -12f);
        _hudText = tGo.GetComponent<Text>();
        _hudText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        _hudText.fontSize = 28; _hudText.resizeTextForBestFit = true;
        _hudText.resizeTextMinSize = 18; _hudText.resizeTextMaxSize = 30;
        _hudText.color = Color.white; _hudText.alignment = TextAnchor.UpperLeft;

        // Quiz Bar
        _quizPanel = new GameObject("Quiz_Panel", typeof(RectTransform), typeof(GridLayoutGroup));
        _quizPanel.transform.SetParent(canvasGo.transform, false);
        var qRt = _quizPanel.GetComponent<RectTransform>();
        qRt.anchorMin = new Vector2(0f, 0f); qRt.anchorMax = new Vector2(1f, 0f);
        qRt.pivot = new Vector2(0.5f, 0f);
        qRt.anchoredPosition = new Vector2(0f, 280f);
        qRt.sizeDelta = new Vector2(-48f, 190f);
        var gl = _quizPanel.GetComponent<GridLayoutGroup>();
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 3;
        gl.cellSize = new Vector2(320f, 82f);
        gl.spacing = new Vector2(14f, 14f);
        gl.childAlignment = TextAnchor.MiddleCenter;

        // Bar Aksi Bawah (2 baris × 3 tombol Thumb Zone)
        var actionPanel = new GameObject("Action_Panel", typeof(RectTransform), typeof(GridLayoutGroup));
        actionPanel.transform.SetParent(canvasGo.transform, false);
        var aRt = actionPanel.GetComponent<RectTransform>();
        aRt.anchorMin = new Vector2(0f, 0f); aRt.anchorMax = new Vector2(1f, 0f);
        aRt.pivot = new Vector2(0.5f, 0f);
        aRt.anchoredPosition = new Vector2(0f, 52f);
        aRt.sizeDelta = new Vector2(-48f, 205f);
        var al = actionPanel.GetComponent<GridLayoutGroup>();
        al.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        al.constraintCount = 3;
        al.cellSize = new Vector2(325f, 92f);
        al.spacing = new Vector2(14f, 14f);
        al.childAlignment = TextAnchor.MiddleCenter;

        MakeButton(actionPanel.transform, "Prev", new Color(0.28f, 0.34f, 0.41f), () => StepCard(-1));
        MakeButton(actionPanel.transform, "Speak", new Color(0.01f, 0.52f, 0.78f), () => SpeakWord());
        MakeButton(actionPanel.transform, "Next", new Color(0.28f, 0.34f, 0.41f), () => StepCard(1));
        _accentBtnText = MakeButton(actionPanel.transform, "en-US", new Color(0.49f, 0.23f, 0.93f), ToggleAccent);
        MakeButton(actionPanel.transform, "Mini Quiz", new Color(0.85f, 0.47f, 0.02f), ToggleQuiz);
        MakeButton(actionPanel.transform, "Reset Posisi", new Color(0.05f, 0.58f, 0.53f), ResetFront);
    }

    private Text MakeButton(Transform parent, string label, Color bg, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bg;
        go.GetComponent<Button>().onClick.AddListener(onClick);

        var tGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        tGo.transform.SetParent(go.transform, false);
        var rt = tGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8f, 4f); rt.offsetMax = new Vector2(-8f, -4f);
        var txt = tGo.GetComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.text = label; txt.color = Color.white;
        txt.fontSize = 28; txt.fontStyle = FontStyle.Bold;
        txt.resizeTextForBestFit = true; txt.resizeTextMinSize = 18; txt.resizeTextMaxSize = 30;
        txt.alignment = TextAnchor.MiddleCenter;
        return txt;
    }

    private void RefreshHud()
    {
        if (_hudText == null) return;
        FlashcardData c = _cards[_idx];
        string wordLine = _quizMode
            ? $"? TEBAK KATA YANG DIUCAPKAN! (Skor: {_score})"
            : $"{c.word}  {c.ipa}  —  {c.arti}  (Skor: {_score})";
        _hudText.text =
            $"NO.43 AR FLASHCARD INGGRIS 3D | {namaMahasiswa} ({nimMahasiswa})\n" +
            $"{wordLine}\n" +
            $"Aksen: {(_useUkAccent ? "en-GB (UK)" : "en-US (US)")} | Mode: {ARNonARCoreFallback.FallbackModeLabel}";
    }

    void Update()
    {
        _yawDeg += Time.deltaTime * 20f;
        if (_modelRoot != null) _modelRoot.transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);

        // Tap langsung objek 3D untuk mengucapkan kata
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
            if (!overUi && t.phase == TouchPhase.Began)
            {
                Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
                if (cam != null && Physics.Raycast(cam.ScreenPointToRay(t.position), out RaycastHit hit, 20f))
                {
                    if (hit.collider.gameObject.name.StartsWith("CardPart_"))
                    {
                        SpeakWord();
                    }
                }
            }
        }
    }

    void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (_tts != null)
        {
            try { _tts.Call("stop"); _tts.Call("shutdown"); } catch { }
            _tts.Dispose();
            _tts = null;
        }
#endif
    }
}
