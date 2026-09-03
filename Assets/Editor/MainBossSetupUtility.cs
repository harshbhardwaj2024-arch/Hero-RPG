using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

internal static class MainBossSetupUtility
{
    private const string BossControllerPath = "Assets/Character/Boss/Boss.controller";
    private const string SpellPrefabPath = "Assets/Eric VFX Studio/Free Game VFX/Prefab/FX_Fireball.prefab";

    [InitializeOnLoadMethod]
    private static void QueueAutomaticSetup()
    {
        EditorApplication.delayCall += SetupOpenBossSceneIfNeeded;
    }

    [MenuItem("Tools/Hero RPG/Setup Main Boss")]
    private static void SetupFromMenu()
    {
        SetupActiveScene(logWhenNoBossExists: false, saveScene: true);
    }

    private static void SetupOpenBossSceneIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        if (scene.name != "FINALBOSS" && scene.name != "Main Boss")
        {
            return;
        }

        SetupActiveScene(logWhenNoBossExists: true, saveScene: true);
    }

    private static void SetupActiveScene(bool logWhenNoBossExists, bool saveScene)
    {
        Scene scene = SceneManager.GetActiveScene();
        MainBossAI boss = FindBossInScene(scene);

        if (boss == null)
        {
            if (logWhenNoBossExists)
            {
                Debug.LogWarning($"[MainBossSetup] No MainBossAI component was found in scene '{scene.name}'.");
            }

            return;
        }

        bool changed = false;
        RuntimeAnimatorController controller =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BossControllerPath);
        GameObject spellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpellPrefabPath);

        if (boss.agent == null)
        {
            boss.agent = boss.GetComponent<NavMeshAgent>();

            if (boss.agent == null)
            {
                boss.agent = Undo.AddComponent<NavMeshAgent>(boss.gameObject);
            }

            changed = true;
        }

        if (boss.animator == null)
        {
            boss.animator = boss.GetComponent<Animator>();

            if (boss.animator == null)
            {
                boss.animator = boss.GetComponentInChildren<Animator>(true);
            }

            changed = true;
        }

        if (boss.animator != null)
        {
            if (controller != null && boss.animator.runtimeAnimatorController != controller)
            {
                Undo.RecordObject(boss.animator, "Assign Main Boss Animator Controller");
                boss.animator.runtimeAnimatorController = controller;
                changed = true;
            }

            if (boss.animator.applyRootMotion)
            {
                Undo.RecordObject(boss.animator, "Disable Main Boss Root Motion");
                boss.animator.applyRootMotion = false;
                changed = true;
            }
        }

        if (boss.player == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                boss.player = player.transform;
                changed = true;
            }
        }

        if (boss.spellPrefab == null && spellPrefab != null)
        {
            boss.spellPrefab = spellPrefab;
            changed = true;
        }

        if (boss.spellSpawnPoint == null)
        {
            Transform parent = GetBestSpellSpawnParent(boss);
            GameObject spawnPoint = new GameObject("Boss Spell Spawn Point");
            Undo.RegisterCreatedObjectUndo(spawnPoint, "Create Boss Spell Spawn Point");
            spawnPoint.transform.SetParent(parent, false);
            spawnPoint.transform.localPosition = parent == boss.transform
                ? new Vector3(0f, 1.5f, 0.8f)
                : Vector3.zero;
            boss.spellSpawnPoint = spawnPoint.transform;
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        EditorUtility.SetDirty(boss);

        if (boss.agent != null)
        {
            EditorUtility.SetDirty(boss.agent);
        }

        if (boss.animator != null)
        {
            EditorUtility.SetDirty(boss.animator);
        }

        EditorSceneManager.MarkSceneDirty(scene);

        if (saveScene && !string.IsNullOrEmpty(scene.path))
        {
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log(
            $"[MainBossSetup] Configured '{boss.name}' in '{scene.name}': player, NavMeshAgent, " +
            "Animator Controller, root motion, fireball prefab, and spell spawn point are ready.",
            boss);
    }

    private static MainBossAI FindBossInScene(Scene scene)
    {
        MainBossAI[] bosses = Object.FindObjectsByType<MainBossAI>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (MainBossAI boss in bosses)
        {
            if (boss.gameObject.scene == scene)
            {
                return boss;
            }
        }

        return null;
    }

    private static Transform GetBestSpellSpawnParent(MainBossAI boss)
    {
        if (boss.animator != null && boss.animator.isHuman)
        {
            Transform rightHand = boss.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand != null)
            {
                return rightHand;
            }
        }

        return boss.transform;
    }
}
