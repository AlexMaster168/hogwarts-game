using System.Collections;
using UnityEngine;

// Замер производительности: несколько ракурсов и бой, без вертикальной синхронизации.
// Камера медленно вращается вокруг героя, как при игре мышью.
public partial class SmokeTest
{
    IEnumerator FpsTest()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        GameState.Set(GameMode.Play);
        p.health.invulnerable = true;
        DayNight.I.raining = false;
        DayNight.I.SetHour(13f);
        q.SetStep(QuestManager.Step.Free, false);
        var rig = Camera.main.GetComponent<CameraRig>();
        var sites = new (string name, Vector3 at, bool fight)[]
        {
            ("courtyard", WorldBuilder.Courtyard + Vector3.up * 0.3f, false),
            ("hall", new Vector3(0, 0.3f, 75), false),
            ("bridge", new Vector3(0, 0.3f, -40), false),
            ("forest", WorldBuilder.ForestCenter + Vector3.up * 0.3f, false),
            ("hogsmeade", WorldBuilder.HogsmeadeCenter + Vector3.up * 0.3f, false),
            ("lake", WorldBuilder.LakeCenter + new Vector3(0, 0.3f, -60), false),
            ("fight", new Vector3(60, 0.3f, -60), true),
        };
        float total = 0; int n = 0;
        foreach (var s in sites)
        {
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
            p.Teleport(s.at);
            if (s.fight)
                for (int i = 0; i < 8; i++)
                    Enemy.Spawn(i % 2 == 0 ? EnemyKind.DarkWizard : EnemyKind.Goblin, s.at + new Vector3(Mathf.Cos(i) * 9, 0, Mathf.Sin(i) * 9), true);
            yield return Frames(60);
            var times = new System.Collections.Generic.List<float>();
            int gc0 = System.GC.CollectionCount(0);
            float t0 = Time.realtimeSinceStartup;
            for (int f = 0; f < 300; f++)
            {
                rig.yaw += 1.2f;
                if (s.fight && f % 20 == 0) p.caster.DebugCast(SpellType.Basic);
                float a = Time.realtimeSinceStartup;
                yield return null;
                times.Add((Time.realtimeSinceStartup - a) * 1000f);
            }
            float dur = Time.realtimeSinceStartup - t0;
            times.Sort();
            float avg = dur * 1000f / times.Count;
            float p99 = times[(int)(times.Count * 0.99f)];
            int renderers = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.isVisible) renderers++;
            Debug.Log($"HM_FPS site={s.name} fps={1000f / avg:0} avg={avg:0.00}ms p99={p99:0.00}ms gc={System.GC.CollectionCount(0) - gc0} visible={renderers}");
            total += 1000f / avg; n++;
        }
        Debug.Log($"HM_FPS_RESULT mean_fps={total / n:0} sites={n} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-hmFpsBreakdown") >= 0) yield return FpsBreakdown(rig);
    }

    // Что съедает кадр: по очереди отключаем крупные системы во дворе.
    IEnumerator FpsBreakdown(CameraRig rig)
    {
        foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
        p.Teleport(WorldBuilder.Courtyard + Vector3.up * 0.3f);
        var cam = Camera.main;
        var counts = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!mb.isActiveAndEnabled) continue;
            var t = mb.GetType();
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            if (t.GetMethod("Update", flags) == null && t.GetMethod("LateUpdate", flags) == null && t.GetMethod("FixedUpdate", flags) == null) continue;
            counts.TryGetValue(t.Name, out var c); counts[t.Name] = c + 1;
        }
        foreach (var kv in counts) if (kv.Value >= 3) Debug.Log($"HM_FPS_UPDATERS {kv.Key}={kv.Value}");
        Debug.Log($"HM_FPS_OBJECTS renderers={FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length} colliders={FindObjectsByType<Collider>(FindObjectsSortMode.None).Length} lights={FindObjectsByType<Light>(FindObjectsSortMode.None).Length} particles={FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length}");
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled && l.shadows != LightShadows.None) Debug.Log($"HM_FPS_SHADOWLIGHT {l.name} {l.type}");
        var post = cam.GetComponent<UnityEngine.Rendering.PostProcessing.PostProcessLayer>();
        var steps = new (string name, System.Action on, System.Action off)[]
        {
            ("none", () => { }, () => { }),
            ("no_postfx", () => { if (post) post.enabled = false; }, () => { if (post) post.enabled = true; }),
            ("no_shadows", () => QualitySettings.shadows = ShadowQuality.Disable, () => QualitySettings.shadows = ShadowQuality.All),
            ("no_msaa", () => QualitySettings.antiAliasing = 0, () => QualitySettings.antiAliasing = 2),
            ("no_hud", () => { HUD.I.enabled = false; CastleMap.I.enabled = false; }, () => { HUD.I.enabled = true; CastleMap.I.enabled = true; }),
            ("no_npc_enemy_scripts", () => { foreach (var x in FindObjectsByType<NPC>(FindObjectsSortMode.None)) x.enabled = false; }, () => { foreach (var x in FindObjectsByType<NPC>(FindObjectsSortMode.None)) x.enabled = true; }),
            ("far400", () => cam.farClipPlane = 400, () => cam.farClipPlane = 1500),
            ("tiny", () => { cam.rect = new Rect(0, 0, 0.1f, 0.1f); }, () => { cam.rect = new Rect(0, 0, 1, 1); }),
            ("no_layer_cull", () => cam.layerCullDistances = new float[32], () => GameSettings.Apply()),
            ("untag_details", () => { foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.gameObject.layer == GameSettings.DetailLayer) r.gameObject.layer = 0; }, () => GameSettings.TagDetails()),
            ("preset_low", () => { GameSettings.ApplyPreset(0); GameSettings.Apply(); }, () => { GameSettings.ApplyPreset(2); GameSettings.Apply(); }),
            ("preset_med", () => { GameSettings.ApplyPreset(1); GameSettings.Apply(); }, () => { GameSettings.ApplyPreset(2); GameSettings.Apply(); }),
            ("preset_ultra", () => { GameSettings.ApplyPreset(3); GameSettings.Apply(); }, () => { GameSettings.ApplyPreset(2); GameSettings.Apply(); }),
            ("none_again", () => { }, () => { }),
        };
        Application.targetFrameRate = -1;
        foreach (var st in steps)
        {
            st.on();
            yield return Frames(30);
            int gc0 = System.GC.CollectionCount(0);
            long mem0 = System.GC.GetTotalMemory(false);
            float t0 = Time.realtimeSinceStartup;
            for (int f = 0; f < 200; f++) { rig.yaw += 1.2f; yield return null; }
            float avg = (Time.realtimeSinceStartup - t0) * 1000f / 200f;
            Debug.Log($"HM_FPS_PART {st.name} fps={1000f / avg:0} avg={avg:0.00}ms gc={System.GC.CollectionCount(0) - gc0}");
            st.off();
        }
    }
}
