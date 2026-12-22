// FILE: Assets/Scripts/ARAlatMusikManager.cs
// CONTOH PROJEK NO. 42 — AR ALAT MUSIK TRADISIONAL (GAMELAN SLENDRO & ANGKLUNG BAMBU)
// Menggunakan sintesis audio prosedural murni (AudioClip.Create) -> suara asli tanpa file MP3 besar!
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class ARAlatMusikManager : MonoBehaviour
{
    public string namaMahasiswa = "Rosidin, S.Kom., M.Kom.";
    public string nimMahasiswa = "DOSEN-RPL";

    private struct NoteDef
    {
        public string label;
        public float freq;
        public Color color;
        public NoteDef(string l, float f, Color c) { label = l; freq = f; color = c; }
    }

    private class BarItem
    {
        public GameObject go;
        public Vector3 baseLocalPos;
        public Material mat;
        public Color baseColor;
        public float shake;
        public int index;
    }

    private readonly NoteDef[] _gamelanNotes = new[]
    {
        new NoteDef("1 (Ji)",  261.63f, new Color(0.85f, 0.65f, 0.18f)),
        new NoteDef("2 (Ro)",  300.00f, new Color(0.88f, 0.68f, 0.20f)),
        new NoteDef("3 (Lu)",  344.00f, new Color(0.90f, 0.72f, 0.22f)),
        new NoteDef("5 (Ma)",  396.00f, new Color(0.92f, 0.75f, 0.24f)),
        new NoteDef("6 (Nem)", 454.00f, new Color(0.95f, 0.78f, 0.26f)),
    };

    private readonly NoteDef[] _angklungNotes = new[]
    {
        new NoteDef("Do (C4)",  261.63f, new Color(0.76f, 0.58f, 0.34f)),
        new NoteDef("Re (D4)",  293.66f, new Color(0.79f, 0.61f, 0.36f)),
        new NoteDef("Mi (E4)",  329.63f, new Color(0.82f, 0.64f, 0.38f)),
        new NoteDef("Sol (G4)", 392.00f, new Color(0.85f, 0.67f, 0.40f)),
        new NoteDef("La (A4)",  440.00f, new Color(0.88f, 0.70f, 0.42f)),
        new NoteDef("Do (C5)",  523.25f, new Color(0.91f, 0.73f, 0.45f)),
    };

    private AudioSource _audio;
    private AudioClip[] _gamelanClips;
    private AudioClip[] _angklungClips;
    private bool _isGamelan = true;
    private GameObject _rootInst;
    private readonly List<BarItem> _bars = new List<BarItem>();
    private Text _hudText;
    private Text _toggleBtnText;
    private GameObject _noteButtonsPanel;
    private string _statusLine = "Ketuk bilah/tabung 3D atau tombol nada!";
    private Coroutine _melodyCo;

    void Awake()
    {
        _audio = GetComponent<AudioSource>();
        _audio.playOnAwake = false;
        _gamelanClips = BuildClips(_gamelanNotes, true);
        _angklungClips = BuildClips(_angklungNotes, false);
    }

    void Start()
    {
        BuildUi();
        BuildInstrument3D(new Vector3(0f, -0.35f, 1.35f));
        RefreshHud();
    }

    private AudioClip[] BuildClips(NoteDef[] notes, bool metallic)
    {
        const int sampleRate = 22050;
        float dur = metallic ? 1.45f : 0.95f;
        int len = Mathf.RoundToInt(sampleRate * dur);
        AudioClip[] clips = new AudioClip[notes.Length];

        for (int n = 0; n < notes.Length; n++)
        {
            float[] data = new float[len];
            float f = notes[n].freq;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sampleRate;
                float s;
                if (metallic)
                {
                    // Sintesis perunggu metalik gamelan (fundamental + overtone inharmonik)
                    float env = Mathf.Exp(-t * 2.8f) * Mathf.Clamp01(t / 0.008f);
                    s = (0.65f * Mathf.Sin(2f * Mathf.PI * f * t)
                       + 0.24f * Mathf.Sin(2f * Mathf.PI * (f * 2.02f) * t)
                       + 0.11f * Mathf.Sin(2f * Mathf.PI * (f * 2.76f) * t)) * env;
                }
                else
                {
                    // Sintesis bambu angklung dengan tremolo getaran 14 Hz
                    float env = Mathf.Exp(-t * 1.9f) * Mathf.Clamp01(t / 0.015f);
                    float tremolo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 14f * t);
                    s = (0.72f * Mathf.Sin(2f * Mathf.PI * f * t)
                       + 0.28f * Mathf.Sin(2f * Mathf.PI * (f * 2.0f) * t)) * env * tremolo;
                }
                data[i] = Mathf.Clamp(s * 0.75f, -1f, 1f);
            }
            var clip = AudioClip.Create((metallic ? "Gamelan_" : "Angklung_") + n, len, 1, sampleRate, false);
            clip.SetData(data, 0);
            clips[n] = clip;
        }
        return clips;
    }

    private Material CreateMat(Color col, bool metal)
    {
        Shader sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var mat = new Material(sh);
        mat.color = col;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metal ? 0.65f : 0.08f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", metal ? 0.68f : 0.35f);
        return mat;
    }

    private void BuildInstrument3D(Vector3 worldPos)
    {
        if (_rootInst != null) Destroy(_rootInst);
        _bars.Clear();

        _rootInst = new GameObject("InstrumentRoot");
        _rootInst.transform.position = worldPos;

        // Rancak kayu dasar
        GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseGo.name = "RancakKayu";
        baseGo.transform.SetParent(_rootInst.transform, false);
        baseGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        baseGo.transform.localScale = new Vector3(0.95f, 0.08f, 0.30f);
        baseGo.GetComponent<MeshRenderer>().sharedMaterial = CreateMat(new Color(0.32f, 0.16f, 0.07f), false);

        NoteDef[] list = _isGamelan ? _gamelanNotes : _angklungNotes;
        int count = list.Length;
        float spacing = 0.80f / Mathf.Max(1, count - 1);

        for (int i = 0; i < count; i++)
        {
            float x = -0.40f + i * spacing;
            GameObject go = GameObject.CreatePrimitive(_isGamelan ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            go.name = "NoteBar_" + i;
            go.transform.SetParent(_rootInst.transform, false);
            if (_isGamelan)
            {
                float lenZ = 0.25f - i * 0.018f;
                go.transform.localPosition = new Vector3(x, 0.11f, 0f);
                go.transform.localScale = new Vector3(0.12f, 0.035f, lenZ);
            }
            else
            {
                float h = 0.38f - i * 0.035f;
                go.transform.localPosition = new Vector3(x, 0.08f + h * 0.5f, 0f);
                go.transform.localScale = new Vector3(0.07f, h * 0.5f, 0.07f);
            }
            var mat = CreateMat(list[i].color, _isGamelan);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            _bars.Add(new BarItem
            {
                go = go,
                baseLocalPos = go.transform.localPosition,
                mat = mat,
                baseColor = list[i].color,
                shake = 0f,
                index = i
            });
        }

        RebuildNoteButtons();
    }

    public void PlayNote(int idx)
    {
        NoteDef[] list = _isGamelan ? _gamelanNotes : _angklungNotes;
        AudioClip[] clips = _isGamelan ? _gamelanClips : _angklungClips;
        if (idx < 0 || idx >= list.Length) return;

        _audio.PlayOneShot(clips[idx], 1.0f);
        if (idx < _bars.Count) _bars[idx].shake = 1.0f;

        string instName = _isGamelan ? "GAMELAN SARON" : "ANGKLUNG BAMBU";
        _statusLine = $"{instName} — Nada {list[idx].label} ({list[idx].freq:F1} Hz)";
        RefreshHud();
    }

    public void ToggleInstrument()
    {
        if (_melodyCo != null) { StopCoroutine(_melodyCo); _melodyCo = null; }
        _isGamelan = !_isGamelan;
        Vector3 pos = _rootInst != null ? _rootInst.transform.position : new Vector3(0f, -0.35f, 1.35f);
        BuildInstrument3D(pos);
        if (_toggleBtnText != null)
            _toggleBtnText.text = _isGamelan ? "Ubah: Angklung" : "Ubah: Gamelan";
        _statusLine = _isGamelan ? "Alat aktif: Gamelan Saron Slendro" : "Alat aktif: Angklung Bambu Diatonis";
        RefreshHud();
    }

    public void PlayDemoMelody()
    {
        if (_melodyCo != null) StopCoroutine(_melodyCo);
        _melodyCo = StartCoroutine(DemoMelodyRoutine());
    }

    private IEnumerator DemoMelodyRoutine()
    {
        int[] seq = _isGamelan
            ? new[] { 0, 1, 2, 1, 0, 2, 3, 4, 3, 2, 0 }
            : new[] { 0, 1, 2, 3, 4, 5, 4, 3, 2, 0 };
        for (int i = 0; i < seq.Length; i++)
        {
            PlayNote(seq[i]);
            yield return new WaitForSeconds(0.42f);
        }
        _melodyCo = null;
    }

    public void ResetPositionFront()
    {
        Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
        if (cam == null || _rootInst == null) return;
        _rootInst.transform.position = cam.transform.position + cam.transform.forward * 1.25f + Vector3.down * 0.25f;
        _rootInst.transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
        _statusLine = "Posisi instrumen direset 1.25 m di depan kamera";
        RefreshHud();
    }

    private void BuildUi()
    {
        var canvasGo = new GameObject("MP42_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);

        // HUD Atas
        var hudPanel = new GameObject("HUD_Panel", typeof(RectTransform), typeof(Image));
        hudPanel.transform.SetParent(canvasGo.transform, false);
        var hRt = hudPanel.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = new Vector2(0f, -60f);
        hRt.sizeDelta = new Vector2(-48f, 200f);
        hudPanel.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.16f, 0.84f);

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

        // Bar Tombol Nada (di atas bar aksi bawah)
        _noteButtonsPanel = new GameObject("Notes_Panel", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        _noteButtonsPanel.transform.SetParent(canvasGo.transform, false);
        var nRt = _noteButtonsPanel.GetComponent<RectTransform>();
        nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(1f, 0f);
        nRt.pivot = new Vector2(0.5f, 0f);
        nRt.anchoredPosition = new Vector2(0f, 185f);
        nRt.sizeDelta = new Vector2(-36f, 100f);
        var nLayout = _noteButtonsPanel.GetComponent<HorizontalLayoutGroup>();
        nLayout.spacing = 10f; nLayout.childControlWidth = true; nLayout.childForceExpandWidth = true;
        nLayout.childControlHeight = true; nLayout.childForceExpandHeight = true;

        // Bar Tombol Aksi Bawah (Thumb Zone)
        var actionPanel = new GameObject("Action_Panel", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        actionPanel.transform.SetParent(canvasGo.transform, false);
        var aRt = actionPanel.GetComponent<RectTransform>();
        aRt.anchorMin = new Vector2(0f, 0f); aRt.anchorMax = new Vector2(1f, 0f);
        aRt.pivot = new Vector2(0.5f, 0f);
        aRt.anchoredPosition = new Vector2(0f, 55f);
        aRt.sizeDelta = new Vector2(-36f, 110f);
        var aLayout = actionPanel.GetComponent<HorizontalLayoutGroup>();
        aLayout.spacing = 12f; aLayout.childControlWidth = true; aLayout.childForceExpandWidth = true;
        aLayout.childControlHeight = true; aLayout.childForceExpandHeight = true;

        _toggleBtnText = MakeButton(actionPanel.transform, "Ubah: Angklung", new Color(0.71f, 0.33f, 0.04f), ToggleInstrument);
        MakeButton(actionPanel.transform, "Putar Demo Lagu", new Color(0.09f, 0.64f, 0.29f), PlayDemoMelody);
        MakeButton(actionPanel.transform, "Reset Posisi", new Color(0.01f, 0.52f, 0.78f), ResetPositionFront);
    }

    private void RebuildNoteButtons()
    {
        if (_noteButtonsPanel == null) return;
        foreach (Transform ch in _noteButtonsPanel.transform) Destroy(ch.gameObject);
        NoteDef[] list = _isGamelan ? _gamelanNotes : _angklungNotes;
        for (int i = 0; i < list.Length; i++)
        {
            int captured = i;
            MakeButton(_noteButtonsPanel.transform, list[i].label, new Color(0.47f, 0.21f, 0.06f), () => PlayNote(captured));
        }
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
        txt.fontSize = 26; txt.fontStyle = FontStyle.Bold;
        txt.resizeTextForBestFit = true; txt.resizeTextMinSize = 16; txt.resizeTextMaxSize = 28;
        txt.alignment = TextAnchor.MiddleCenter;
        return txt;
    }

    private void RefreshHud()
    {
        if (_hudText == null) return;
        string instName = _isGamelan ? "GAMELAN SARON SLENDRO" : "ANGKLUNG BAMBU";
        _hudText.text =
            $"NO.42 AR ALAT MUSIK | {namaMahasiswa} ({nimMahasiswa})\n" +
            $"Mode: {ARNonARCoreFallback.FallbackModeLabel} | Alat: {instName}\n" +
            $"Status: {_statusLine}";
    }

    void Update()
    {
        // Sentuh langsung bilah/tabung 3D
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId);
            if (!overUi && t.phase == TouchPhase.Began)
            {
                Camera cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
                if (cam != null && Physics.Raycast(cam.ScreenPointToRay(t.position), out RaycastHit hit, 20f))
                {
                    if (hit.collider.gameObject.name.StartsWith("NoteBar_"))
                    {
                        if (int.TryParse(hit.collider.gameObject.name.Replace("NoteBar_", ""), out int idx))
                        {
                            PlayNote(idx);
                        }
                    }
                }
            }
        }

        // Animasi getar & kilau emas saat nada berbunyi
        for (int i = 0; i < _bars.Count; i++)
        {
            BarItem b = _bars[i];
            if (b.shake > 0.01f)
            {
                b.shake = Mathf.Max(0f, b.shake - Time.deltaTime * 2.4f);
                float off = Mathf.Sin(b.shake * 35f) * 0.012f * b.shake;
                b.go.transform.localPosition = b.baseLocalPos + new Vector3(off, 0f, 0f);
                b.mat.color = Color.Lerp(b.baseColor, new Color(1.0f, 0.92f, 0.35f), b.shake * 0.7f);
            }
        }
    }
}
