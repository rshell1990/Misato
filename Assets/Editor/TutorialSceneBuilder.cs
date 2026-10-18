#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Generates the placeholder first level, <c>Assets/Scenes/TutorialScene.unity</c>,
/// by cloning the playable rig (Player, camera, ground, light) out of
/// SampleScene and attaching a <see cref="TutorialDirector"/> plus simple
/// in-world markers that label each control station.
///
/// Run it from <b>Tools &gt; Misato &gt; Rebuild Tutorial Scene</b>, or in batch
/// mode with <c>-executeMethod TutorialSceneBuilder.Build</c>. It is safe to
/// re-run: the scene is regenerated from scratch each time.
/// </summary>
public static class TutorialSceneBuilder
{
    public const string TutorialScenePath = "Assets/Scenes/TutorialScene.unity";
    private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

    /// <summary>Vertical offset from the player's feet to the control-station labels.</summary>
    private const float StationHeight = 3.2f;

    /// <summary>How far the player may drop below their start before being caught.</summary>
    private const float FallLimitBelowStart = 12f;

    [MenuItem("Tools/Misato/Rebuild Tutorial Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before rebuilding the tutorial scene.");

        Scene previous = SceneManager.GetActiveScene();
        string previousPath = previous.IsValid() && !string.IsNullOrEmpty(previous.path)
            ? previous.path
            : SampleScenePath;
        if (previous.IsValid() && previous.isDirty)
            EditorSceneManager.SaveScene(previous);

        // Start from SampleScene so the Player rig, camera, tilemap and light
        // are exactly the ones the rest of the game already uses.
        Scene source = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

        // Strip gameplay-only content we do not want in the tutorial: the enemy,
        // the training dummy and the attack hit FX are all reachable by name.
        foreach (GameObject root in source.GetRootGameObjects().ToArray())
            RemoveGameplayContent(root);

        Player player = UnityEngine.Object.FindFirstObjectByType<Player>();
        if (player == null)
            throw new InvalidOperationException($"'{SampleScenePath}' has no Player to clone.");

        CameraFollow follow = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
        Camera camera = Camera.main;
        if (camera == null)
            throw new InvalidOperationException($"'{SampleScenePath}' has no Main Camera.");

        ConfigurePlayer(player);
        AddTutorialStations(player.transform);
        AddDirector(player);
        AddExitTrigger(player.transform);
        AlignCamera(camera, follow, player.transform);

        Scene tutorial = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(tutorial);
        EditorSceneManager.SaveScene(tutorial, TutorialScenePath);
        Debug.Log($"Tutorial scene written to {TutorialScenePath}.");
    }

    // ------------------------- Scene editing helpers -------------------------

    private static void RemoveGameplayContent(GameObject gameObject)
    {
        if (gameObject == null)
            return;

        string name = gameObject.name;
        bool isGameplayProp = name == "Enemy" || name == "TrainingDummy" || name == "HitFX" || name == "Enemy Sprite";
        if (isGameplayProp)
        {
            UnityEngine.Object.DestroyImmediate(gameObject);
            return;
        }

        for (int i = gameObject.transform.childCount - 1; i >= 0; i--)
            RemoveGameplayContent(gameObject.transform.GetChild(i).gameObject);
    }

    private static void ConfigurePlayer(Player player)
    {
        // The tutorial reuses the SampleScene floor, so the player keeps the exact
        // position and ground relationship it already has. Only rotation is locked
        // so the character cannot tip over on the flat run.
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // GameFlow owns death/retry; on the tutorial it would fight the director,
        // so leave the Health in place but keep GameFlow from loading SampleScene
        // implicitly by disabling it.
        GameFlow flow = player.GetComponent<GameFlow>();
        if (flow != null)
            flow.enabled = false;

        // The tutorial floor is finite, so a missed jump or a walk off the end
        // would drop the player forever. Catch the fall and put them back.
        PlayerFallGuard guard = player.GetComponent<PlayerFallGuard>();
        if (guard == null)
            guard = player.gameObject.AddComponent<PlayerFallGuard>();
        guard.fallLimitY = player.transform.position.y - FallLimitBelowStart;
        guard.safePoint = null; // fall back to the guard's own spawn position
        guard.damageOnFall = false;
        EditorUtility.SetDirty(guard);

        // Movement feel. These are serialised so the cloned Player never ends up
        // with a zero acceleration, which would freeze the character in place.
        // Kept brisk enough that a full stop or direction reversal still resolves
        // well within a couple of frames of input change.
        player.acceleration = 120f;
        player.deceleration = 120f;
        player.airControl = 0.65f;
        EditorUtility.SetDirty(player);
    }

    private static void AddDirector(Player player)
    {
        TutorialDirector director = player.GetComponent<TutorialDirector>();
        if (director == null)
            director = player.gameObject.AddComponent<TutorialDirector>();

        // Bake the default tour into the serialized component so the steps are
        // visible and editable in the Inspector instead of only existing at runtime.
        director.steps = TutorialDirector.CreateDefaultSteps();
        director.nextScene = System.IO.Path.GetFileNameWithoutExtension(SampleScenePath);
        EditorUtility.SetDirty(director);
    }

    /// <summary>
    /// Places a labelled marker roughly above each station along the flat run so
    /// the player can associate the on-screen prompt with a place in the level.
    /// </summary>
    private static void AddTutorialStations(Transform player)
    {
        // Spread the labels along the walkable run, starting at the player's own spot.
        float[] offsets = { 0f, 4f, 8f, 12f, 16f };
        string[] labels = { "MOVE", "SPRINT", "JUMP", "ATTACK", "SLIDE" };

        GameObject stations = new GameObject("Tutorial Stations");
        for (int i = 0; i < offsets.Length && i < labels.Length; i++)
        {
            GameObject marker = new GameObject($"Station - {labels[i]}");
            marker.transform.SetParent(stations.transform, false);
            marker.transform.position = new Vector3(
                player.position.x + offsets[i],
                player.position.y + StationHeight,
                player.position.z);
        }
    }

    /// <summary>
    /// A trigger volume at the far end of the run: touching it once the director
    /// has finished sends the player on to the next area.
    /// </summary>
    private static void AddExitTrigger(Transform player)
    {
        GameObject exit = new GameObject("Tutorial Exit");
        exit.transform.position = new Vector3(player.position.x + 20f, player.position.y + 1f, player.position.z);
        BoxCollider2D box = exit.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(2f, 4f);
        exit.AddComponent<TutorialExit>();
    }

    private static void AlignCamera(Camera camera, CameraFollow follow, Transform player)
    {
        // Start the camera on the player so the first frame is already framed correctly;
        // CameraFollow takes over from there.
        Vector3 cameraOffset = follow != null ? follow.offset : new Vector3(0f, 0f, -10f);
        camera.transform.position = player.position + cameraOffset;
    }
}
#endif
