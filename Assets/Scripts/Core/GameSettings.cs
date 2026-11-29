using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

// Настройки игрока: шрифт, графика, частота кадров, камера. Хранятся в PlayerPrefs, не в сохранении игры.
public static class GameSettings
{
    public static readonly string[] QualityNames = { "Низкая", "Средняя", "Высокая", "Ультра" };
    public static readonly float[] FontScales = { 1f, 1.15f, 1.3f, 1.45f };
    public static readonly string[] FontNames = { "Обычный", "Крупный", "Очень крупный", "Огромный" };
    public static readonly int[] FpsLimits = { 30, 60, 120, 144, 240, 0 };
    public static readonly string[] ShadowNames = { "Выкл", "Низкие", "Средние", "Высокие" };
    public static readonly float[] DrawDistances = { 450f, 700f, 1000f, 1500f };
    public static readonly string[] DrawNames = { "Близко", "Средне", "Далеко", "Максимум" };

    public static int Font = 1;
    public static int Quality = 2;
    public static int Shadows = 2;
    public static int Draw = 2;
    public static int Fps = 3;
    public static bool VSync, Bloom = true, AO = true, Smaa = true, Msaa, ShowFps;
    public static float Fov = 62f, Sensitivity = 3.2f, CameraSmooth = 0.5f;

    // Мелкие предметы (бочки, факелы, кусты) — отдельный слой со своей дальностью прорисовки.
    public const int DetailLayer = 28;

    public static float FontScale => FontScales[Mathf.Clamp(Font, 0, FontScales.Length - 1)];
    public static int Version { get; private set; }

    public static void Load()
    {
        // Автотесты всегда с одинаковыми настройками, независимо от того, что выбрал игрок.
        if (SmokeTest.Requested) { ApplyPreset(2); Font = 1; return; }
        Font = PlayerPrefs.GetInt("hm_font", Font);
        Quality = PlayerPrefs.GetInt("hm_quality", Quality);
        Shadows = PlayerPrefs.GetInt("hm_shadows", Shadows);
        Draw = PlayerPrefs.GetInt("hm_draw", Draw);
        Fps = PlayerPrefs.GetInt("hm_fps", Fps);
        VSync = PlayerPrefs.GetInt("hm_vsync", 0) == 1;
        Bloom = PlayerPrefs.GetInt("hm_bloom", 1) == 1;
        AO = PlayerPrefs.GetInt("hm_ao", 1) == 1;
        Smaa = PlayerPrefs.GetInt("hm_smaa", 1) == 1;
        Msaa = PlayerPrefs.GetInt("hm_msaa", 0) == 1;
        ShowFps = PlayerPrefs.GetInt("hm_showfps", 0) == 1;
        Fov = PlayerPrefs.GetFloat("hm_fov", Fov);
        Sensitivity = PlayerPrefs.GetFloat("hm_sens", Sensitivity);
        CameraSmooth = PlayerPrefs.GetFloat("hm_camsmooth", CameraSmooth);
    }

    public static void Save()
    {
        if (SmokeTest.Requested) return;
        PlayerPrefs.SetInt("hm_font", Font);
        PlayerPrefs.SetInt("hm_quality", Quality);
        PlayerPrefs.SetInt("hm_shadows", Shadows);
        PlayerPrefs.SetInt("hm_draw", Draw);
        PlayerPrefs.SetInt("hm_fps", Fps);
        PlayerPrefs.SetInt("hm_vsync", VSync ? 1 : 0);
        PlayerPrefs.SetInt("hm_bloom", Bloom ? 1 : 0);
        PlayerPrefs.SetInt("hm_ao", AO ? 1 : 0);
        PlayerPrefs.SetInt("hm_smaa", Smaa ? 1 : 0);
        PlayerPrefs.SetInt("hm_msaa", Msaa ? 1 : 0);
        PlayerPrefs.SetInt("hm_showfps", ShowFps ? 1 : 0);
        PlayerPrefs.SetFloat("hm_fov", Fov);
        PlayerPrefs.SetFloat("hm_sens", Sensitivity);
        PlayerPrefs.SetFloat("hm_camsmooth", CameraSmooth);
        PlayerPrefs.Save();
    }

    // Пресет качества выставляет все графические пункты разом; потом их можно менять по одному.
    public static void ApplyPreset(int q)
    {
        Quality = Mathf.Clamp(q, 0, 3);
        Shadows = new[] { 0, 1, 2, 3 }[Quality];
        Draw = new[] { 0, 1, 2, 3 }[Quality];
        Bloom = Quality >= 1;
        AO = Quality >= 2;
        Smaa = Quality >= 1;
        Msaa = Quality >= 3;
    }

    public static void Apply()
    {
        Version++;
        int s = Mathf.Clamp(Shadows, 0, 3);
        QualitySettings.shadows = s == 0 ? ShadowQuality.Disable : s == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
        QualitySettings.shadowResolution = s <= 1 ? ShadowResolution.Low : s == 2 ? ShadowResolution.High : ShadowResolution.VeryHigh;
        QualitySettings.shadowCascades = s <= 1 ? 1 : s == 2 ? 2 : 4;
        QualitySettings.shadowDistance = new[] { 0f, 60f, 110f, 160f }[s];
        QualitySettings.pixelLightCount = new[] { 0, 1, 2, 4 }[Mathf.Clamp(Quality, 0, 3)];
        QualitySettings.antiAliasing = Msaa ? 2 : 0;
        QualitySettings.lodBias = new[] { 0.5f, 0.8f, 1f, 1.5f }[Mathf.Clamp(Quality, 0, 3)];
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : (FpsLimits[Mathf.Clamp(Fps, 0, FpsLimits.Length - 1)] is var f && f > 0 ? f : -1);

        var cam = Camera.main;
        if (cam != null)
        {
            float far = DrawDistances[Mathf.Clamp(Draw, 0, 3)];
            cam.farClipPlane = far;
            var cull = new float[32];
            cull[DetailLayer] = new[] { 70f, 110f, 170f, 260f }[Mathf.Clamp(Draw, 0, 3)];
            cam.layerCullDistances = cull;
            cam.layerCullSpherical = true;
            cam.fieldOfView = Fov;
            var layer = cam.GetComponent<PostProcessLayer>();
            if (layer != null) layer.antialiasingMode = Smaa ? PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing : PostProcessLayer.Antialiasing.None;
            var rig = cam.GetComponent<CameraRig>();
            if (rig != null) rig.sensitivity = Sensitivity;
        }
        if (PostFX.Bloom != null) PostFX.Bloom.active = Bloom;
        if (PostFX.AO != null) PostFX.AO.active = AO;
    }

    // Мелкие статичные предметы мира переводим в слой деталей: вдали они не рисуются, крупные постройки — рисуются.
    public static int TagDetails()
    {
        int n = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var go = r.gameObject;
            if (go.layer != 0 || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<PlayerController>() != null || r.GetComponentInParent<NPC>() != null || r.GetComponentInParent<Enemy>() != null) continue;
            var size = r.bounds.size;
            if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > 3.2f) continue;
            go.layer = DetailLayer;
            n++;
        }
        return n;
    }
}
