using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Scene-local presentation controller. No gameplay damage or scoring is calculated here.
[DefaultExecutionOrder(1000)]
public class JuicePass : MonoBehaviour
{
    public enum Moment { Hit, Pickup, Death, Landing, Win }
    public static JuicePass Instance { get; private set; }
    const int PoolSize = 12;
    const float StopSeconds = 0.05f;
    readonly ParticleSystem[] pool = new ParticleSystem[PoolSize];
    int next;
    Material particleMaterial, flashMaterial;
    Volume volume;
    VolumeProfile profile;
    Camera cam;
    UniversalAdditionalCameraData cameraData;
    Vector3 appliedShake;
    float shakeLeft, shakeStrength, stopUntil;
    bool ownsStop;
    float previousScale;
    Text fpsText;
    RectTransform hud;
    Rect previousSafeArea;
    float fpsElapsed;
    int frames;
    readonly List<FlashState> flashes = new List<FlashState>();
    class FlashState { public SpriteRenderer sprite; public Material original; public float until; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level1" && scene.name != "Level2" && scene.name != "Level3_Boss") return;
        if (Instance == null) new GameObject("Juice Pass (runtime)").AddComponent<JuicePass>();
    }
    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
        cam = Camera.main;
        Shader ps = Resources.Load<Shader>("JuiceParticles");
        if (ps != null) particleMaterial = new Material(ps);
        Shader fs = Resources.Load<Shader>("JuiceHitFlash");
        if (fs != null && fs.isSupported && fs.name != "Hidden/InternalErrorShader") flashMaterial = new Material(fs);
        else Debug.LogWarning("JuiceHitFlash Shader Graph not available; verify Assets/Resources/JuiceHitFlash.shadergraph.");
        MakePool();
        MakeVolume();
        MakeHud();
    }
    void MakePool()
    {
        if (particleMaterial == null) return;
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("Burst " + i);
            go.transform.SetParent(transform);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f;
            main.maxParticles = 36; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true; main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var life = ps.colorOverLifetime; life.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) });
            life.color = gradient;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial; r.sortingOrder = 12;
            pool[i] = ps;
        }
    }
    void MakeVolume()
    {
        if (cam != null)
        {
            cameraData = cam.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
        }
        var go = new GameObject("Juice Global Volume"); go.transform.SetParent(transform);
        if (cameraData != null)
        {
            int mask = cameraData.volumeLayerMask.value;
            for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) { go.layer = i; break; }
        }
        volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 20;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.05f); bloom.intensity.Override(.35f);
        bloom.scatter.Override(.55f); bloom.highQualityFiltering.Override(false);
        var color = profile.Add<ColorAdjustments>(); color.contrast.Override(5); color.saturation.Override(5);
        var vignette = profile.Add<Vignette>(); vignette.intensity.Override(.12f); vignette.smoothness.Override(.35f);
        volume.sharedProfile = profile;
    }
    void MakeHud()
    {
        var go = new GameObject("Juice HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform);
        var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 200;
        var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var panel = new GameObject("Safe area", typeof(RectTransform)); panel.transform.SetParent(go.transform, false);
        hud = panel.GetComponent<RectTransform>(); UpdateSafeArea();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var fps = MakeText("FPS", hud, font, new Vector2(0, -9), new Vector2(126, 30));
        fpsText = fps; fpsText.text = "FPS: ...";
    }
    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1); rt.pivot = new Vector2(.5f, 1);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }
    static void StyleText(Text text, Font font)
    {
        text.font = font; text.fontSize = 17; text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white; text.raycastTarget = false;
    }
    static Text MakeText(string name, Transform parent, Font font, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), pos, size);
        var bg = go.GetComponent<Image>(); bg.color = new Color(.08f,.12f,.18f,.8f); bg.raycastTarget = false;
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)); label.transform.SetParent(go.transform, false);
        var rt = label.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>(); StyleText(text, font); return text;
    }
    void UpdateSafeArea()
    {
        Rect r = Screen.safeArea; previousSafeArea = r;
        hud.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
        hud.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
        hud.offsetMin = hud.offsetMax = Vector2.zero;
    }
    public static void Burst(Moment moment, Vector3 pos) { if (Instance != null) Instance.Emit(moment, pos); }
    void Emit(Moment moment, Vector3 pos)
    {
        var ps = pool[next]; next = (next + 1) % PoolSize;
        if (ps == null) return;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ps.transform.position = pos;
        Color color; int count; float speed, size, duration, gravity;
        switch (moment)
        {
            case Moment.Pickup: color = new Color(1f, .8f, .2f); count = 12; speed = 2.8f; size = .11f; duration = .4f; gravity = .15f; break;
            case Moment.Death: color = new Color(1f, .38f, .18f); count = 24; speed = 4.5f; size = .16f; duration = .55f; gravity = .35f; break;
            case Moment.Landing: color = new Color(.78f,.73f,.62f); count = 9; speed = 1.8f; size = .15f; duration = .3f; gravity = .15f; break;
            case Moment.Win: color = new Color(.4f, 1f, .75f); count = 32; speed = 4f; size = .18f; duration = .8f; gravity = -.15f; break;
            default: color = new Color(1f, .93f, .62f); count = 10; speed = 3.5f; size = .12f; duration = .27f; gravity = .1f; break;
        }
        var main = ps.main; main.startLifetime = new ParticleSystem.MinMaxCurve(duration * .6f, duration);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .55f, size); main.startColor = color; main.gravityModifier = gravity;
        ps.Play();
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2); Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (moment == Moment.Landing) direction.y = Mathf.Abs(direction.y) * .45f;
            var ep = new ParticleSystem.EmitParams { position = pos, velocity = direction * Random.Range(speed * .35f, speed) };
            ps.Emit(ep, 1);
        }
    }
    public static void Impact(SpriteRenderer sprite, Vector3 pos, bool strong)
    {
        if (Instance == null) return;
        var j = Instance; j.Emit(Moment.Hit, pos); j.Flash(sprite);
        if (strong) { j.shakeLeft = .16f; j.shakeStrength = .12f; j.BeginStop(); }
    }
    void Flash(SpriteRenderer sprite)
    {
        if (sprite == null || flashMaterial == null) return;
        foreach (var f in flashes) if (f.sprite == sprite) { f.until = Time.unscaledTime + .11f; return; }
        flashes.Add(new FlashState { sprite = sprite, original = sprite.sharedMaterial, until = Time.unscaledTime + .11f });
        sprite.sharedMaterial = flashMaterial;
    }
    void RestoreFlashes()
    {
        foreach (var f in flashes) if (f.sprite != null) f.sprite.sharedMaterial = f.original;
        flashes.Clear();
    }
    void BeginStop()
    {
        if (!ownsStop && Time.timeScale <= 0) return; // do not take ownership of pause menu
        if (!ownsStop) { previousScale = Time.timeScale; ownsStop = true; Time.timeScale = 0; }
        stopUntil = Time.unscaledTime + StopSeconds;
    }
    public static void CancelHitStop() { if (Instance != null) Instance.CancelStop(); }
    void CancelStop() { if (ownsStop) { ownsStop = false; Time.timeScale = previousScale; } }
    void RemoveShake() { if (cam != null) cam.transform.position -= appliedShake; appliedShake = Vector3.zero; }
    void Update()
    {
        RemoveShake();
        if (ownsStop && Time.unscaledTime >= stopUntil) CancelStop();
        for (int i = flashes.Count - 1; i >= 0; i--)
        {
            var f = flashes[i];
            if (f.sprite == null || Time.unscaledTime >= f.until)
            { if (f.sprite != null) f.sprite.sharedMaterial = f.original; flashes.RemoveAt(i); }
        }
        if (hud != null && previousSafeArea != Screen.safeArea) UpdateSafeArea();
        fpsElapsed += Time.unscaledDeltaTime; frames++;
        if (fpsElapsed >= .5f) { if (fpsText != null) fpsText.text = "FPS: " + Mathf.RoundToInt(frames / fpsElapsed); fpsElapsed = 0; frames = 0; }
    }
    void LateUpdate()
    {
        if (cam == null || shakeLeft <= 0) return;
        float strength = shakeStrength * Mathf.Clamp01(shakeLeft / .16f);
        appliedShake = (Vector3)(Random.insideUnitCircle * strength);
        cam.transform.position += appliedShake; shakeLeft -= Time.unscaledDeltaTime;
    }
    void OnDisable() { CancelStop(); RestoreFlashes(); RemoveShake(); }
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (particleMaterial != null) Destroy(particleMaterial);
        if (flashMaterial != null) Destroy(flashMaterial);
        if (profile != null) Destroy(profile);
    }
}
