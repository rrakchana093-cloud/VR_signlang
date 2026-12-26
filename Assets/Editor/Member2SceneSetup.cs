#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class Member2SceneSetup
{
    private const string ScenePath = "Assets/Scenes/MainVRScene.unity";
    private const string DataFolder = "Assets/Data/ObjectProperties";
    private const string PrefabFolder = "Assets/Data/Prefabs/Objects";
    private const string MaterialFolder = "Assets/Scene/Material";
    private const string BinPhysicsMaterialPath = "Assets/Scene/Material/BinLowBounce.physicsMaterial";
    private const int ExpectedSceneObjectCount = 11;

    private struct LearningObjectMapping
    {
        public string SceneObjectName;
        public string DataAssetName;
        public bool IsMaterialOnlyOrBoth;

        public LearningObjectMapping(string sceneName, string assetName)
        {
            SceneObjectName = sceneName;
            DataAssetName = assetName;
            IsMaterialOnlyOrBoth = true;
        }
    }

    private static readonly LearningObjectMapping[] Mappings =
    {
        new LearningObjectMapping("GlassMarble", "GlassMarbleData.asset"),
        new LearningObjectMapping("Ball", "RubberBallData.asset"),
        new LearningObjectMapping("soccer_ball", "FootballData.asset"),
        new LearningObjectMapping("basketball", "BasketballData.asset"),
        new LearningObjectMapping("Apple", "AppleData.asset"),
        new LearningObjectMapping("Orange", "OrangeData.asset"),
        new LearningObjectMapping("LunchBox", "LunchBoxData.asset"),
        new LearningObjectMapping("Wooden_block", "WoodenBlockData.asset"),
        new LearningObjectMapping("rv_bucket", "PlasticBucketData.asset"),
        new LearningObjectMapping("spoon", "MetalSpoonData.asset"),
        new LearningObjectMapping("1984_book", "BookData.asset"),
    };

    [MenuItem("VR Classroom/Member 2/Apply Complete Setup to MainVRScene")]
    public static void ApplySetup()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            throw new Exception("Failed to open " + ScenePath);
        }

        GameObject envRoot = GameObject.Find("Classroom Environment");
        if (envRoot == null)
        {
            throw new Exception("Could not find 'Classroom Environment' in MainVRScene.");
        }

        // Remove legacy misplaced root labels if we are placing clean labels on containers.
        DisableIfPresent(FindChildRecursive(envRoot.transform, "RoundLabel"));
        DisableIfPresent(FindChildRecursive(envRoot.transform, "CubeLabel"));

        // 1. Setup/Find FeedbackController on FeedbackPanel and fix Blackboard UI.
        Transform canvasTf = FindChildRecursive(envRoot.transform, "Canvas");
        if (canvasTf == null) throw new Exception("Canvas not found.");

        Transform feedbackPanelTf = FindChildRecursive(canvasTf, "FeedbackPanel");
        if (feedbackPanelTf == null) throw new Exception("FeedbackPanel not found.");

        FeedbackController feedbackController = GetOrAdd<FeedbackController>(feedbackPanelTf.gameObject);
        Transform correctTextTf = FindChildRecursive(feedbackPanelTf, "CorrectText");
        Transform tryAgainTextTf = FindChildRecursive(feedbackPanelTf, "TryAgainText");
        if (correctTextTf == null || tryAgainTextTf == null)
        {
            throw new Exception("CorrectText or TryAgainText missing under FeedbackPanel.");
        }

        ConfigureFeedbackText(correctTextTf.GetComponent<TextMeshProUGUI>(), "Correct!\nWell done!", new Color(0.29f, 0.87f, 0.50f, 1f));
        ConfigureFeedbackText(tryAgainTextTf.GetComponent<TextMeshProUGUI>(), "Try again!\nYou can do it!", new Color(0.97f, 0.44f, 0.44f, 1f));
        correctTextTf.gameObject.SetActive(false);
        tryAgainTextTf.gameObject.SetActive(false);

        Transform incompleteTextTf = FindChildRecursive(feedbackPanelTf, "IncompleteText");
        if (incompleteTextTf == null)
        {
            GameObject incompleteGo = UnityEngine.Object.Instantiate(tryAgainTextTf.gameObject, feedbackPanelTf);
            incompleteGo.name = "IncompleteText";
            incompleteTextTf = incompleteGo.transform;
        }
        ConfigureFeedbackText(incompleteTextTf.GetComponent<TextMeshProUGUI>(), "Place the object\nfully inside the box!", new Color(0.98f, 0.80f, 0.08f, 1f));
        incompleteTextTf.gameObject.SetActive(false);

        feedbackController.correctMessage = correctTextTf.gameObject;
        feedbackController.tryAgainMessage = tryAgainTextTf.gameObject;
        feedbackController.incompleteMessage = incompleteTextTf.gameObject;
        feedbackController.displayDuration = 2.5f;
        EditorUtility.SetDirty(feedbackController);

        // 2. Fix Canvas UI layout (ActivitySelectionPanel, MaterialActivityButton text, ActivityControlPanel).
        FixCanvasLayout(canvasTf);

        // 3. Ensure Member2ActivityManager exists under Classroom Environment.
        Transform managerTf = envRoot.transform.Find("Member2ActivityManager");
        GameObject managerGo;
        if (managerTf == null)
        {
            managerGo = new GameObject("Member2ActivityManager");
            managerGo.transform.SetParent(envRoot.transform, false);
        }
        else
        {
            managerGo = managerTf.gameObject;
        }

        ClassificationPropertyController propertyController = GetOrAdd<ClassificationPropertyController>(managerGo);
        LessonFlowController lessonFlowController = GetOrAdd<LessonFlowController>(managerGo);

        // 4. Ensure BasketballData.asset exists and configure all 11 learning objects (preserving 3D meshes & positions).
        EnsureBasketballDataAsset();
        List<ClassifiableObject> configuredObjects = ConfigureLearningObjects(envRoot.transform);
        SyncObjectPrefabs();

        // 5. Prepare clean URP materials and low-bounce physics material for 3D containers.
        PhysicsMaterial binPhysicsMat = GetOrCreateBinPhysicsMaterial();
        Material roundMat = GetOrCreateMaterial("ShapeRoundZoneMat.mat", new Color(0.145f, 0.388f, 0.922f, 1f), 0f, 0.45f, false);
        Material nonRoundMat = GetOrCreateMaterial("ShapeNonRoundZoneMat.mat", new Color(0.851f, 0.467f, 0.024f, 1f), 0f, 0.45f, false);
        Material glassMat = GetOrCreateMaterial("Glasszone_mat.mat", new Color(0.220f, 0.741f, 0.973f, 0.78f), 0f, 0.85f, true);
        Material plasticMat = GetOrCreateMaterial("Plasticzonemat.mat", new Color(0.133f, 0.773f, 0.369f, 1f), 0f, 0.55f, false);
        Material woodMat = GetOrCreateMaterial("woodzonemat.mat", new Color(0.545f, 0.353f, 0.169f, 1f), 0f, 0.25f, false);
        Material metalMat = GetOrCreateMaterial("New Material.mat", new Color(0.690f, 0.722f, 0.757f, 1f), 0.85f, 0.65f, false);
        Material paperMat = GetOrCreateMaterial("PaperZoneMat.mat", new Color(0.961f, 0.933f, 0.839f, 1f), 0f, 0.15f, false);

        // 6. Build ShapeClassificationZones & MaterialClassificationZones 3D containers on RightBench.
        Transform benchTf = envRoot.transform.Find("RightBench");
        float benchTopY = 0.90f;
        float benchCenterZ = -3.25f;
        if (benchTf != null)
        {
            benchTopY = benchTf.position.y + (benchTf.localScale.y * 0.5f);
            benchCenterZ = benchTf.position.z;
        }
        Debug.Log($"[Member2Setup] RightBench top Y={benchTopY:F3}, center Z={benchCenterZ:F3}");

        Transform areaTf = envRoot.transform.Find("MaterialClassificationArea");
        if (areaTf == null)
        {
            GameObject areaGo = new GameObject("MaterialClassificationArea");
            areaGo.transform.SetParent(envRoot.transform, false);
            areaTf = areaGo.transform;
        }
        areaTf.localPosition = Vector3.zero;
        areaTf.localRotation = Quaternion.identity;
        areaTf.localScale = Vector3.one;

        Transform shapeGroupTf = GetOrCreateChild(areaTf, "ShapeClassificationZones");
        Transform materialGroupTf = GetOrCreateChild(areaTf, "MaterialClassificationZones");

        // Locate existing zones anywhere under envRoot (so re-running setup is idempotent).
        GameObject roundZone = FindAndAdoptZone(envRoot.transform, shapeGroupTf, new[] { "RoundZone_Visual", "RoundZone" }, "RoundZone");
        GameObject nonRoundZone = FindAndAdoptZone(envRoot.transform, shapeGroupTf, new[] { "NON_RoundZone", "NonRoundZone" }, "NonRoundZone");

        GameObject glassZone = FindAndAdoptZone(envRoot.transform, materialGroupTf, new[] { "GlassZone" }, "GlassZone");
        GameObject plasticZone = FindAndAdoptZone(envRoot.transform, materialGroupTf, new[] { "PlasticZone" }, "PlasticZone");
        GameObject woodZone = FindAndAdoptZone(envRoot.transform, materialGroupTf, new[] { "WoodZone" }, "WoodZone");
        GameObject metalZone = FindAndAdoptZone(envRoot.transform, materialGroupTf, new[] { "MetalZone" }, "MetalZone");
        GameObject paperZone = FindAndAdoptZone(envRoot.transform, materialGroupTf, new[] { "PaperZone" }, "PaperZone");

        // Shape bins (2 large bins, centered on RightBench X=2.43)
        BuildContainerZone(
            roundZone,
            new Vector3(1.55f, benchTopY, benchCenterZ),
            new Vector3(1.10f, 0.26f, 0.90f),
            0.04f,
            0.03f,
            roundMat,
            binPhysicsMat,
            "ROUND",
            Color.white,
            ClassificationProperty.Shape,
            ShapeCategory.Round,
            MaterialCategory.None,
            feedbackController,
            propertyController,
            lessonFlowController
        );

        BuildContainerZone(
            nonRoundZone,
            new Vector3(3.31f, benchTopY, benchCenterZ),
            new Vector3(1.10f, 0.26f, 0.90f),
            0.04f,
            0.03f,
            nonRoundMat,
            binPhysicsMat,
            "NON-ROUND",
            Color.white,
            ClassificationProperty.Shape,
            ShapeCategory.NonRound,
            MaterialCategory.None,
            feedbackController,
            propertyController,
            lessonFlowController
        );

        // Material bins (5 uniform bins spanning X: [0.08, 4.78] inside RightBench [-0.07, 4.93])
        Vector3 matBinSize = new Vector3(0.82f, 0.26f, 0.90f);
        float startX = 0.49f;
        float pitchX = 0.97f;

        BuildContainerZone(glassZone, new Vector3(startX + pitchX * 0, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, glassMat, binPhysicsMat, "GLASS", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Glass, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(plasticZone, new Vector3(startX + pitchX * 1, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, plasticMat, binPhysicsMat, "PLASTIC", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Plastic, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(woodZone, new Vector3(startX + pitchX * 2, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, woodMat, binPhysicsMat, "WOOD", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Wood, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(metalZone, new Vector3(startX + pitchX * 3, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, metalMat, binPhysicsMat, "METAL", new Color(0.10f, 0.14f, 0.20f, 1f),
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Metal, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(paperZone, new Vector3(startX + pitchX * 4, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, paperMat, binPhysicsMat, "PAPER", new Color(0.12f, 0.16f, 0.23f, 1f),
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Paper, feedbackController, propertyController, lessonFlowController);

        // Default active group: Shape active, Material hidden (consistent with initial ShapeActivity).
        shapeGroupTf.gameObject.SetActive(true);
        materialGroupTf.gameObject.SetActive(false);

        // 7. Wire controllers.
        Transform instructionsTf = FindChildRecursive(envRoot.transform, "ActivityInstructions");
        TMP_Text instructionsTmp = instructionsTf != null ? instructionsTf.GetComponent<TMP_Text>() : null;
        if (instructionsTmp != null)
        {
            instructionsTmp.text = propertyController.shapeInstruction;
            EditorUtility.SetDirty(instructionsTmp);
        }

        propertyController.shapeZonesGroup = shapeGroupTf.gameObject;
        propertyController.materialZonesGroup = materialGroupTf.gameObject;
        propertyController.classifiableObjects = configuredObjects;
        propertyController.instructionText = instructionsTmp;
        propertyController.feedbackController = feedbackController;

        // Ensure serialized private activeProperty is Shape.
        SerializedObject propSo = new SerializedObject(propertyController);
        propSo.FindProperty("activeProperty").enumValueIndex = (int)ClassificationProperty.Shape;
        propSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(propertyController);

        lessonFlowController.propertyController = propertyController;
        lessonFlowController.feedbackController = feedbackController;
        lessonFlowController.startActivityOnLoad = true;
        EditorUtility.SetDirty(lessonFlowController);

        // 8. Wire all 5 UI Button persistent OnClick listeners cleanly (clearing duplicates first).
        WireButton(FindChildRecursive(canvasTf, "ShapeActivityButton"), propertyController.SelectShapeActivity);
        WireButton(FindChildRecursive(canvasTf, "MaterialActivityButton"), propertyController.SelectMaterialActivity);
        WireButton(FindChildRecursive(canvasTf, "StartButton"), lessonFlowController.StartActivity);
        WireButton(FindChildRecursive(canvasTf, "StopButton"), lessonFlowController.StopActivity);
        WireButton(FindChildRecursive(canvasTf, "ReplayButton"), lessonFlowController.ReplayActivity);

        // 9. Save assets and scene.
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Member2Setup] Setup complete and saved to " + ScenePath);

        // Run thorough post-setup audit & pure logic verification.
        VerifySceneAndLogic();
    }

    [MenuItem("VR Classroom/Member 2/Verify MainVRScene Setup")]
    public static void VerifySceneAndLogic()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int errors = 0;

        GameObject envRoot = GameObject.Find("Classroom Environment");
        if (envRoot == null)
        {
            Debug.LogError("[VERIFY] Missing Classroom Environment!");
            return;
        }

        // Check learning objects
        ClassifiableObject[] allClassifiable = UnityEngine.Object.FindObjectsByType<ClassifiableObject>(FindObjectsInactive.Include);
        Debug.Log($"[VERIFY] ClassifiableObject count in scene: {allClassifiable.Length} (expected {ExpectedSceneObjectCount})");
        if (allClassifiable.Length != ExpectedSceneObjectCount) errors++;

        foreach (var m in Mappings)
        {
            Transform tf = FindChildRecursive(envRoot.transform, m.SceneObjectName);
            if (tf == null)
            {
                Debug.LogError($"[VERIFY] Missing object: {m.SceneObjectName}");
                errors++;
                continue;
            }
            if (tf is RectTransform)
            {
                Debug.LogError($"[VERIFY] {m.SceneObjectName} still uses RectTransform instead of Transform!");
                errors++;
            }
            ClassifiableObject co = tf.GetComponent<ClassifiableObject>();
            Rigidbody rb = tf.GetComponent<Rigidbody>();
            XRGrabInteractable grab = tf.GetComponent<XRGrabInteractable>();
            Collider[] cols = tf.GetComponentsInChildren<Collider>(true);
            bool hasSolidCol = false;
            foreach (var c in cols) { if (!c.isTrigger && c.enabled) hasSolidCol = true; }

            if (co == null || co.objectData == null) { Debug.LogError($"[VERIFY] {m.SceneObjectName} missing ClassifiableObject/objectData"); errors++; }
            if (rb == null) { Debug.LogError($"[VERIFY] {m.SceneObjectName} missing Rigidbody"); errors++; }
            if (grab == null) { Debug.LogError($"[VERIFY] {m.SceneObjectName} missing XRGrabInteractable"); errors++; }
            if (!hasSolidCol) { Debug.LogError($"[VERIFY] {m.SceneObjectName} missing enabled non-trigger Collider"); errors++; }
            if (tf.gameObject.layer != 0) { Debug.LogWarning($"[VERIFY] {m.SceneObjectName} layer is {tf.gameObject.layer}, expected 0"); }
            if (grab != null && Mathf.Abs(grab.throwVelocityScale - 0.6f) > 0.001f) { Debug.LogError($"[VERIFY] {m.SceneObjectName} throwVelocityScale={grab.throwVelocityScale}, expected 0.6"); errors++; }
            if (grab != null && grab.movementType != XRBaseInteractable.MovementType.VelocityTracking) { Debug.LogError($"[VERIFY] {m.SceneObjectName} movementType={grab.movementType}, expected VelocityTracking"); errors++; }
            if ((m.SceneObjectName == "spoon" || m.SceneObjectName == "GlassMarble") && rb != null && rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
            {
                Debug.LogError($"[VERIFY] {m.SceneObjectName} colDet={rb.collisionDetectionMode}, expected ContinuousDynamic");
                errors++;
            }
            if ((m.SceneObjectName == "soccer_ball" || m.SceneObjectName == "basketball") && tf.GetComponent<SphereCollider>() == null)
            {
                Debug.LogError($"[VERIFY] {m.SceneObjectName} expected SphereCollider!");
                errors++;
            }

            Debug.Log($"[VERIFY] OBJ '{m.SceneObjectName}' -> data={co?.objectData?.displayName} (Shape={co?.objectData?.shape}, Material={co?.objectData?.material}) layer={tf.gameObject.layer} pos={tf.position} grav={rb?.useGravity} kin={rb?.isKinematic} colDet={rb?.collisionDetectionMode} grabMove={grab?.movementType} throwVel={grab?.throwVelocityScale} trType={tf.GetType().Name}");
        }

        // Check FeedbackController
        FeedbackController fb = UnityEngine.Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
        if (fb == null || fb.correctMessage == null || fb.tryAgainMessage == null || fb.incompleteMessage == null)
        {
            Debug.LogError("[VERIFY] FeedbackController or its text references (correct/tryAgain/incomplete) are missing!");
            errors++;
        }
        else
        {
            if (fb.correctMessage.activeSelf || fb.tryAgainMessage.activeSelf || fb.incompleteMessage.activeSelf)
            {
                Debug.LogError($"[VERIFY] Feedback texts must start hidden! Correct={fb.correctMessage.activeSelf}, TryAgain={fb.tryAgainMessage.activeSelf}, Incomplete={fb.incompleteMessage.activeSelf}");
                errors++;
            }
            else
            {
                Debug.Log("[VERIFY] FeedbackController wired cleanly; CorrectText, TryAgainText, and IncompleteText all start hidden.");
            }
        }

        // Check zones & containers
        ClassificationZone[] zones = UnityEngine.Object.FindObjectsByType<ClassificationZone>(FindObjectsInactive.Include);
        Debug.Log($"[VERIFY] ClassificationZone count: {zones.Length} (expected 7: 2 Shape + 5 Material)");
        if (zones.Length != 7) errors++;

        foreach (ClassificationZone z in zones)
        {
            Transform dropTf = z.transform.Find("DropTrigger");
            Transform binVisual = z.transform.Find("BinVisual");
            BoxCollider trig = dropTf != null ? dropTf.GetComponent<BoxCollider>() : null;
            ObjectDropChecker checker = dropTf != null ? dropTf.GetComponent<ObjectDropChecker>() : null;
            if (binVisual == null || binVisual.childCount < 5) { Debug.LogError($"[VERIFY] {z.name} missing BinVisual bottom+4 walls"); errors++; }
            else
            {
                foreach (Transform wall in binVisual)
                {
                    BoxCollider wc = wall.GetComponent<BoxCollider>();
                    if (wc == null || wc.isTrigger || wc.sharedMaterial == null)
                    {
                        Debug.LogError($"[VERIFY] {z.name}/BinVisual/{wall.name} missing non-trigger BoxCollider or PhysicsMaterial!");
                        errors++;
                    }
                }
            }
            if (trig == null || !trig.isTrigger) { Debug.LogError($"[VERIFY] {z.name} missing DropTrigger IsTrigger BoxCollider"); errors++; }
            else
            {
                float trigTop = trig.center.y + trig.size.y * 0.5f;
                if (dropTf.localPosition != Vector3.zero || trigTop > 0.26f)
                {
                    Debug.LogError($"[VERIFY] {z.name}/DropTrigger invalid offset/height: localPos={dropTf.localPosition} center={trig.center} size={trig.size} top={trigTop:F3}");
                    errors++;
                }
            }
            if (checker == null || checker.classificationZone != z || checker.triggerCollider != trig || checker.feedbackController == null || checker.propertyController == null || checker.lessonFlowController == null)
            {
                Debug.LogError($"[VERIFY] {z.name} DropTrigger ObjectDropChecker missing references!");
                errors++;
            }
            Debug.Log($"[VERIFY] ZONE '{z.name}' prop={z.propertyToCheck} shape={z.acceptedShape} mat={z.acceptedMaterial} pos={z.transform.position} trigCenter={trig?.center} trigSize={trig?.size} activeInHier={z.gameObject.activeInHierarchy}");
        }

        // Check buttons
        string[] btnNames = { "ShapeActivityButton", "MaterialActivityButton", "StartButton", "StopButton", "ReplayButton" };
        foreach (string bn in btnNames)
        {
            Transform bt = FindChildRecursive(envRoot.transform, bn);
            Button btn = bt != null ? bt.GetComponent<Button>() : null;
            if (btn == null || btn.onClick.GetPersistentEventCount() != 1)
            {
                Debug.LogError($"[VERIFY] Button '{bn}' persistent listener count = {(btn == null ? -1 : btn.onClick.GetPersistentEventCount())}");
                errors++;
            }
            else
            {
                Debug.Log($"[VERIFY] BUTTON '{bn}' -> {btn.onClick.GetPersistentTarget(0).GetType().Name}.{btn.onClick.GetPersistentMethodName(0)}()");
            }
        }

        // Test MaterialActivityButton label rect
        Transform matBtnText = FindChildRecursive(envRoot.transform, "MaterialActivityButton")?.Find("Text (TMP)");
        if (matBtnText != null)
        {
            RectTransform rt = matBtnText.GetComponent<RectTransform>();
            Debug.Log($"[VERIFY] MaterialActivityButton/Text (TMP) anchoredPosition={rt.anchoredPosition} sizeDelta={rt.sizeDelta}");
        }

        // Test ActivityControlPanel bounds
        Transform ctrlPanel = FindChildRecursive(envRoot.transform, "ActivityControlPanel");
        if (ctrlPanel != null)
        {
            RectTransform rt = ctrlPanel.GetComponent<RectTransform>();
            Debug.Log($"[VERIFY] ActivityControlPanel anchoredPosition={rt.anchoredPosition} localZ={rt.localPosition.z} sizeDelta={rt.sizeDelta}");
        }

        // Check ClassificationZone.IsCorrect matrix for ALL 10 objects against ALL 7 zones!
        int matrixPass = 0;
        int matrixFail = 0;
        var expectedShape = new Dictionary<string, ShapeCategory>
        {
            { "glass_marble", ShapeCategory.Round },
            { "rubber_ball", ShapeCategory.Round },
            { "football", ShapeCategory.Round },
            { "basketball", ShapeCategory.Round },
            { "apple", ShapeCategory.Round },
            { "orange", ShapeCategory.Round },
            { "lunch_box", ShapeCategory.NonRound },
            { "wooden_block", ShapeCategory.NonRound },
            { "book", ShapeCategory.NonRound },
            { "plastic_bucket", ShapeCategory.None },
            { "metal_spoon", ShapeCategory.None },
        };
        var expectedMat = new Dictionary<string, MaterialCategory>
        {
            { "glass_marble", MaterialCategory.Glass },
            { "rubber_ball", MaterialCategory.None },
            { "football", MaterialCategory.None },
            { "basketball", MaterialCategory.None },
            { "apple", MaterialCategory.None },
            { "orange", MaterialCategory.None },
            { "lunch_box", MaterialCategory.Plastic },
            { "wooden_block", MaterialCategory.Wood },
            { "plastic_bucket", MaterialCategory.Plastic },
            { "metal_spoon", MaterialCategory.Metal },
            { "book", MaterialCategory.Paper },
        };

        foreach (ClassifiableObject obj in allClassifiable)
        {
            string id = obj.objectData.objectId;
            foreach (ClassificationZone z in zones)
            {
                bool actual = z.IsCorrect(obj.objectData);
                bool expected = z.propertyToCheck == ClassificationProperty.Shape
                    ? (expectedShape[id] != ShapeCategory.None && expectedShape[id] == z.acceptedShape)
                    : (expectedMat[id] != MaterialCategory.None && expectedMat[id] == z.acceptedMaterial);

                if (actual == expected)
                {
                    matrixPass++;
                }
                else
                {
                    matrixFail++;
                    Debug.LogError($"[MATRIX FAIL] {id} in {z.name}: expected={expected}, actual={actual}");
                }
            }
        }
        Debug.Log($"[VERIFY] Classification Matrix ({ExpectedSceneObjectCount} objects x {zones.Length} zones = {ExpectedSceneObjectCount * zones.Length} checks): PASS={matrixPass}, FAIL={matrixFail}");
        errors += matrixFail;

        // Check XR Origin & Camera intact
        GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
        Camera mainCam = Camera.main;
        Debug.Log($"[VERIFY] XR Origin={(xrOrigin != null ? xrOrigin.transform.position.ToString() : "MISSING")}, MainCamera={(mainCam != null ? mainCam.name : "MISSING")}");

        // Check missing scripts across scene
        int missingScripts = 0;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            }
        }
        Debug.Log($"[VERIFY] Missing script components in scene: {missingScripts}");
        errors += missingScripts;

        // Check bounding box overlap between bins within the same group (including inactive groups)
        CheckGroupOverlap(FindChildRecursive(envRoot.transform, "ShapeClassificationZones"), ref errors);
        CheckGroupOverlap(FindChildRecursive(envRoot.transform, "MaterialClassificationZones"), ref errors);

        if (errors == 0)
        {
            Debug.Log("[VERIFY] ALL STATIC SCENE & LOGIC MATRIX CHECKS PASSED (0 errors).");
        }
        else
        {
            Debug.LogError($"[VERIFY] Completed with {errors} error(s)!");
        }
    }

    [MenuItem("VR Classroom/Member 2/Run Automated Logic Smoke Test")]
    public static void RunLogicSmokeTest()
    {
        // Reload scene fresh (never saves modifications made by the smoke test).
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        int fail = 0;

        GameObject envRoot = GameObject.Find("Classroom Environment");
        ClassificationPropertyController propCtrl = UnityEngine.Object.FindAnyObjectByType<ClassificationPropertyController>(FindObjectsInactive.Include);
        LessonFlowController flowCtrl = UnityEngine.Object.FindAnyObjectByType<LessonFlowController>(FindObjectsInactive.Include);
        FeedbackController fbCtrl = UnityEngine.Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);

        void Assert(bool cond, string label)
        {
            if (cond) Debug.Log($"[TEST PASS] {label}");
            else { fail++; Debug.LogError($"[TEST FAIL] {label}"); }
        }

        // Capture initial poses explicitly (Awake doesn't run in EditMode).
        foreach (var co in propCtrl.classifiableObjects)
        {
            co.CaptureInitialPose();
        }

        // 1. Feedback mutual exclusivity
        fbCtrl.ClearFeedback();
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf && !fbCtrl.incompleteMessage.activeSelf, "Feedback initial hidden");
        fbCtrl.ShowCorrect();
        Assert(fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf && !fbCtrl.incompleteMessage.activeSelf, "Feedback ShowCorrect shows only Correct");
        fbCtrl.ShowIncorrect();
        Assert(!fbCtrl.correctMessage.activeSelf && fbCtrl.tryAgainMessage.activeSelf && !fbCtrl.incompleteMessage.activeSelf, "Feedback ShowIncorrect shows only TryAgain");
        fbCtrl.ShowIncomplete();
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf && fbCtrl.incompleteMessage.activeSelf, "Feedback ShowIncomplete shows only Incomplete");
        fbCtrl.ClearIncomplete();
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf && !fbCtrl.incompleteMessage.activeSelf, "Feedback ClearIncomplete hides Incomplete");

        // 2. Start -> Activity Switching (Shape -> Material -> Shape)
        flowCtrl.StartActivity();
        propCtrl.SelectShapeActivity();
        Assert(propCtrl.ActiveProperty == ClassificationProperty.Shape, "ActiveProperty = Shape");
        Assert(propCtrl.shapeZonesGroup.activeSelf && !propCtrl.materialZonesGroup.activeSelf, "Only Shape zones active");
        int activeShapeObjs = 0;
        foreach (var co in propCtrl.classifiableObjects) if (co.gameObject.activeSelf) activeShapeObjs++;
        Assert(activeShapeObjs == 9, $"Shape active objects = {activeShapeObjs} (expected 9)");
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Feedback cleared on Shape switch");

        // Helper to run drop checker by object name & zone name
        ObjectDropChecker GetChecker(string zoneName)
        {
            Transform zt = FindChildRecursive(envRoot.transform, zoneName);
            return zt != null ? zt.Find("DropTrigger")?.GetComponent<ObjectDropChecker>() : null;
        }
        GameObject GetObj(string objName) => FindChildRecursive(envRoot.transform, objName)?.gameObject;

        // Shape activity tests (8 correct, 2 excluded, 2 incorrect)
        string[] roundObjs = { "GlassMarble", "Ball", "soccer_ball", "basketball", "Apple", "Orange" };
        string[] nonRoundObjs = { "LunchBox", "Wooden_block", "1984_book" };
        foreach (string o in roundObjs)
        {
            GetChecker("RoundZone").CheckDroppedObject(GetObj(o));
            Assert(fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Shape Correct: {o} -> RoundZone");
        }
        foreach (string o in nonRoundObjs)
        {
            GetChecker("NonRoundZone").CheckDroppedObject(GetObj(o));
            Assert(fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Shape Correct: {o} -> NonRoundZone");
        }
        GetChecker("NonRoundZone").CheckDroppedObject(GetObj("GlassMarble"));
        Assert(!fbCtrl.correctMessage.activeSelf && fbCtrl.tryAgainMessage.activeSelf, "Shape Incorrect: GlassMarble -> NonRoundZone");
        GetChecker("RoundZone").CheckDroppedObject(GetObj("Wooden_block"));
        Assert(!fbCtrl.correctMessage.activeSelf && fbCtrl.tryAgainMessage.activeSelf, "Shape Incorrect: Wooden_block -> RoundZone");

        fbCtrl.ClearFeedback();
        GetChecker("RoundZone").CheckDroppedObject(GetObj("rv_bucket"));
        GetChecker("NonRoundZone").CheckDroppedObject(GetObj("spoon"));
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Shape Excluded: rv_bucket & spoon ignored");

        // Material activity switch & tests
        propCtrl.SelectMaterialActivity();
        Assert(propCtrl.ActiveProperty == ClassificationProperty.Material, "ActiveProperty = Material");
        Assert(!propCtrl.shapeZonesGroup.activeSelf && propCtrl.materialZonesGroup.activeSelf, "Only Material zones active");
        int activeMatObjs = 0;
        foreach (var co in propCtrl.classifiableObjects) if (co.gameObject.activeSelf) activeMatObjs++;
        Assert(activeMatObjs == 6, $"Material active objects = {activeMatObjs} (expected 6)");

        var matCorrect = new (string obj, string zone)[]
        {
            ("GlassMarble", "GlassZone"),
            ("LunchBox", "PlasticZone"),
            ("rv_bucket", "PlasticZone"),
            ("Wooden_block", "WoodZone"),
            ("spoon", "MetalZone"),
            ("1984_book", "PaperZone"),
        };
        foreach (var (o, z) in matCorrect)
        {
            GetChecker(z).CheckDroppedObject(GetObj(o));
            Assert(fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Material Correct: {o} -> {z}");
        }
        var matWrong = new (string obj, string zone)[]
        {
            ("GlassMarble", "PlasticZone"),
            ("Wooden_block", "MetalZone"),
            ("spoon", "GlassZone"),
        };
        foreach (var (o, z) in matWrong)
        {
            GetChecker(z).CheckDroppedObject(GetObj(o));
            Assert(!fbCtrl.correctMessage.activeSelf && fbCtrl.tryAgainMessage.activeSelf, $"Material Incorrect: {o} -> {z}");
        }
        fbCtrl.ClearFeedback();
        foreach (string o in new[] { "Ball", "soccer_ball", "Apple", "Orange" })
        {
            GetChecker("GlassZone").CheckDroppedObject(GetObj(o));
        }
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Material Excluded: Ball, soccer_ball, Apple, Orange ignored");

        // Wrong-property guard check: Shape zone must ignore drops while Material is active.
        fbCtrl.ClearFeedback();
        GetChecker("RoundZone").CheckDroppedObject(GetObj("GlassMarble"));
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Wrong-activity guard: RoundZone ignored during Material");

        // 3. Repeated Start -> Stop -> Replay (3 cycles)
        Transform testObj = GetObj("GlassMarble").transform;
        Vector3 origPos = testObj.position;
        for (int cycle = 1; cycle <= 3; cycle++)
        {
            flowCtrl.StartActivity();
            Assert(flowCtrl.IsActivityRunning, $"Cycle {cycle}: Start sets IsActivityRunning=true");
            testObj.position = origPos + new Vector3(0.5f, 0.25f, 0.3f);
            GetChecker("GlassZone").CheckDroppedObject(testObj.gameObject);
            Assert(fbCtrl.correctMessage.activeSelf, $"Cycle {cycle}: Scoring works while running");

            flowCtrl.StopActivity();
            Assert(!flowCtrl.IsActivityRunning, $"Cycle {cycle}: Stop sets IsActivityRunning=false");
            Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Cycle {cycle}: Stop clears feedback");
            GetChecker("GlassZone").CheckDroppedObject(testObj.gameObject);
            Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Cycle {cycle}: Scoring blocked while stopped");

            flowCtrl.ReplayActivity();
            Assert(flowCtrl.IsActivityRunning, $"Cycle {cycle}: Replay restarts activity");
            Assert(Vector3.Distance(testObj.position, origPos) < 0.001f, $"Cycle {cycle}: Replay restores GlassMarble position");
            Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, $"Cycle {cycle}: Replay clears feedback");
        }

        // Switch back to Shape cleanly
        propCtrl.SelectShapeActivity();
        Assert(propCtrl.ActiveProperty == ClassificationProperty.Shape && propCtrl.shapeZonesGroup.activeSelf, "Switch back Material -> Shape");

        // Note: Do NOT save scene (smoke test runs on an open copy and leaves disk state untouched).
        Debug.Log($"[SMOKE TEST SUMMARY] FAILURES={fail}");
        if (fail > 0)
        {
            EditorApplication.Exit(1);
        }
    }

    private static void CheckGroupOverlap(Transform group, ref int errors)
    {
        if (group == null) return;
        var boundsList = new List<(string name, Bounds b)>();
        foreach (Transform zone in group)
        {
            Transform drop = zone.Find("DropTrigger");
            BoxCollider bc = drop != null ? drop.GetComponent<BoxCollider>() : null;
            if (bc == null) continue;
            Bounds wb = new Bounds(bc.transform.TransformPoint(bc.center), Vector3.Scale(bc.size, bc.transform.lossyScale));
            boundsList.Add((zone.name, wb));
        }

        for (int i = 0; i < boundsList.Count; i++)
        {
            for (int j = i + 1; j < boundsList.Count; j++)
            {
                if (boundsList[i].b.Intersects(boundsList[j].b))
                {
                    Debug.LogError($"[OVERLAP] Trigger overlap between {boundsList[i].name} and {boundsList[j].name}!");
                    errors++;
                }
            }
        }
        Debug.Log($"[VERIFY] Checked {boundsList.Count} bins in '{group.name}' for trigger overlap.");
    }

    private static List<ClassifiableObject> ConfigureLearningObjects(Transform envRoot)
    {
        var result = new List<ClassifiableObject>();

        foreach (LearningObjectMapping mapping in Mappings)
        {
            Transform tf = FindChildRecursive(envRoot, mapping.SceneObjectName);
            if (tf == null)
            {
                throw new Exception($"Learning object '{mapping.SceneObjectName}' not found under Classroom Environment!");
            }

            GameObject go = tf.gameObject;
            string assetPath = $"{DataFolder}/{mapping.DataAssetName}";
            ObjectPropertyData data = AssetDatabase.LoadAssetAtPath<ObjectPropertyData>(assetPath);
            if (data == null)
            {
                throw new Exception($"ObjectPropertyData asset not found at {assetPath}");
            }

            // Convert 3D physics objects accidentally using RectTransform to standard Transform while preserving exact world pose.
            if (go.transform is RectTransform)
            {
                go = ConvertRectTransformToTransform(go);
                tf = go.transform;
            }

            // Fix non-uniform child scaling on rv_bucket so it fits cleanly inside PlasticZone (0.75 x 0.83 m).
            if (go.name == "rv_bucket")
            {
                for (int i = 0; i < go.transform.childCount; i++)
                {
                    Transform child = go.transform.GetChild(i);
                    Vector3 cs = child.localScale;
                    float uniform = Mathf.Min(Mathf.Abs(cs.x), Mathf.Abs(cs.y), Mathf.Abs(cs.z));
                    if (uniform < 0.01f) uniform = 0.09f;
                    child.localScale = new Vector3(uniform, uniform, uniform);
                    EditorUtility.SetDirty(child);
                    Debug.Log($"[Member2Setup] Normalized rv_bucket child '{child.name}' scale from {cs} to {child.localScale}");
                }
            }

            // Ensure Layer 0 (Default) so physics/raycasting behaves consistently.
            SetLayerRecursively(go, 0);

            // Ensure ClassifiableObject and correct ObjectPropertyData reference.
            ClassifiableObject classifiable = GetOrAdd<ClassifiableObject>(go);
            classifiable.objectData = data;
            EditorUtility.SetDirty(classifiable);
            result.Add(classifiable);

            // Fit colliders cleanly using local-space mesh bounds (fixing bloated rotated AABBs and ball shapes).
            if (go.name == "soccer_ball" || go.name == "basketball")
            {
                DestroyAllCollidersOnObject(go);
                AddFittingSphereCollider(go);
            }
            else if (go.name == "1984_book" || go.name == "rv_bucket")
            {
                DestroyAllCollidersOnObject(go);
                AddFittingCollider(go);
            }
            else
            {
                Collider[] existingCols = go.GetComponentsInChildren<Collider>(true);
                bool hasNonTrigger = false;
                foreach (Collider c in existingCols)
                {
                    if (c is MeshCollider mc && !mc.convex)
                    {
                        mc.convex = true;
                        EditorUtility.SetDirty(mc);
                    }
                    if (!c.isTrigger && c.enabled)
                    {
                        hasNonTrigger = true;
                    }
                }
                if (!hasNonTrigger)
                {
                    AddFittingCollider(go);
                }
            }

            // Ensure Rigidbody with reliable settings for grabbing, settling, and container collisions.
            Rigidbody rb = GetOrAdd<Rigidbody>(go);
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.linearDamping = 2f;
            rb.angularDamping = 5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = (go.name == "spoon" || go.name == "GlassMarble")
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Continuous;
            if (rb.mass <= 0f) rb.mass = 1f;
            EditorUtility.SetDirty(rb);

            // Ensure XRGrabInteractable compatible with Default interaction layer and tuned throw velocity.
            XRGrabInteractable grab = GetOrAdd<XRGrabInteractable>(go);
            grab.interactionLayers = InteractionLayerMask.GetMask("Default");
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            grab.throwVelocityScale = 0.6f;
            grab.throwAngularVelocityScale = 1f;
            grab.forceGravityOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = true;
            EditorUtility.SetDirty(grab);

            Debug.Log($"[Member2Setup] Configured '{go.name}' -> {data.displayName} (Shape={data.shape}, Mat={data.material}) at {go.transform.position}, colDet={rb.collisionDetectionMode}, throwVel={grab.throwVelocityScale}");
        }

        return result;
    }

    private static bool TryComputeLocalMeshBounds(GameObject root, out Bounds localBounds)
    {
        localBounds = default;
        bool hasBounds = false;
        Matrix4x4 worldToRootLocal = root.transform.worldToLocalMatrix;

        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Vector3 c = mb.center;
            Vector3 e = mb.extents;
            Transform t = mf.transform;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 localCorner = new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz);
                        Vector3 worldCorner = t.TransformPoint(localCorner);
                        Vector3 rootLocalCorner = worldToRootLocal.MultiplyPoint3x4(worldCorner);
                        if (!hasBounds)
                        {
                            localBounds = new Bounds(rootLocalCorner, Vector3.zero);
                            hasBounds = true;
                        }
                        else
                        {
                            localBounds.Encapsulate(rootLocalCorner);
                        }
                    }
                }
            }
        }

        return hasBounds;
    }

    private static void AddFittingCollider(GameObject go)
    {
        BoxCollider box = go.AddComponent<BoxCollider>();
        if (TryComputeLocalMeshBounds(go, out Bounds localBounds))
        {
            box.center = localBounds.center;
            box.size = localBounds.size;
        }
        else
        {
            box.center = Vector3.zero;
            box.size = Vector3.one;
        }
        box.isTrigger = false;
        EditorUtility.SetDirty(box);
        Debug.Log($"[Member2Setup] Fitted local BoxCollider on '{go.name}': center={box.center:F4}, size={box.size:F4}");
    }

    private static void AddFittingSphereCollider(GameObject go)
    {
        SphereCollider sphere = go.AddComponent<SphereCollider>();
        if (TryComputeLocalMeshBounds(go, out Bounds localBounds))
        {
            sphere.center = localBounds.center;
            sphere.radius = Mathf.Max(localBounds.extents.x, localBounds.extents.z);
        }
        else
        {
            sphere.center = Vector3.zero;
            sphere.radius = 0.5f;
        }
        sphere.isTrigger = false;
        EditorUtility.SetDirty(sphere);
        Debug.Log($"[Member2Setup] Fitted local SphereCollider on '{go.name}': center={sphere.center:F4}, radius={sphere.radius:F4}");
    }

    private static void DestroyAllCollidersOnObject(GameObject go)
    {
        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        foreach (Collider c in cols)
        {
            UnityEngine.Object.DestroyImmediate(c);
        }
    }

    private static GameObject ConvertRectTransformToTransform(GameObject oldGo)
    {
        Transform oldTf = oldGo.transform;
        Transform parent = oldTf.parent;
        int siblingIndex = oldTf.GetSiblingIndex();
        Vector3 worldPos = oldTf.position;
        Quaternion worldRot = oldTf.rotation;
        Vector3 localScale = oldTf.localScale;
        string name = oldGo.name;
        string tag = oldGo.tag;
        int layer = oldGo.layer;
        bool active = oldGo.activeSelf;

        MeshFilter oldMf = oldGo.GetComponent<MeshFilter>();
        Mesh sharedMesh = oldMf != null ? oldMf.sharedMesh : null;
        MeshRenderer oldMr = oldGo.GetComponent<MeshRenderer>();
        Material[] sharedMats = oldMr != null ? oldMr.sharedMaterials : null;
        Collider oldCol = oldGo.GetComponent<Collider>();
        ClassifiableObject oldCo = oldGo.GetComponent<ClassifiableObject>();
        ObjectPropertyData oldData = oldCo != null ? oldCo.objectData : null;
        Rigidbody oldRb = oldGo.GetComponent<Rigidbody>();

        GameObject newGo = new GameObject(name);
        newGo.tag = tag;
        newGo.layer = layer;
        newGo.transform.SetParent(parent, false);
        newGo.transform.SetSiblingIndex(siblingIndex);
        newGo.transform.SetPositionAndRotation(worldPos, worldRot);
        newGo.transform.localScale = localScale;

        if (sharedMesh != null)
        {
            MeshFilter newMf = newGo.AddComponent<MeshFilter>();
            newMf.sharedMesh = sharedMesh;
        }
        if (sharedMats != null && sharedMats.Length > 0)
        {
            MeshRenderer newMr = newGo.AddComponent<MeshRenderer>();
            newMr.sharedMaterials = sharedMats;
        }
        if (oldCol is SphereCollider sc)
        {
            SphereCollider nsc = newGo.AddComponent<SphereCollider>();
            nsc.center = sc.center;
            nsc.radius = sc.radius;
            nsc.isTrigger = false;
        }
        else if (oldCol is BoxCollider bc)
        {
            BoxCollider nbc = newGo.AddComponent<BoxCollider>();
            nbc.center = bc.center;
            nbc.size = bc.size;
            nbc.isTrigger = false;
        }
        else if (oldCol is CapsuleCollider cc)
        {
            CapsuleCollider ncc = newGo.AddComponent<CapsuleCollider>();
            ncc.center = cc.center;
            ncc.radius = cc.radius;
            ncc.height = cc.height;
            ncc.direction = cc.direction;
            ncc.isTrigger = false;
        }

        if (oldRb != null)
        {
            Rigidbody nrb = newGo.AddComponent<Rigidbody>();
            EditorUtility.CopySerialized(oldRb, nrb);
        }

        ClassifiableObject nco = newGo.AddComponent<ClassifiableObject>();
        nco.objectData = oldData;

        newGo.SetActive(active);
        UnityEngine.Object.DestroyImmediate(oldGo);
        EditorUtility.SetDirty(newGo);
        Debug.Log($"[Member2Setup] Converted '{name}' from RectTransform to Transform at worldPos={worldPos}");
        return newGo;
    }

    private static void EnsureBasketballDataAsset()
    {
        string assetPath = $"{DataFolder}/BasketballData.asset";
        ObjectPropertyData data = AssetDatabase.LoadAssetAtPath<ObjectPropertyData>(assetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<ObjectPropertyData>();
            data.objectId = "basketball";
            data.displayName = "Basketball";
            data.shape = ShapeCategory.Round;
            data.material = MaterialCategory.None;
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Imported_Assets/FBX/basketball.fbx");
            data.prefab = fbx;
            AssetDatabase.CreateAsset(data, assetPath);
            Debug.Log("[Member2Setup] Created " + assetPath);
        }
        else
        {
            data.objectId = "basketball";
            data.displayName = "Basketball";
            data.shape = ShapeCategory.Round;
            data.material = MaterialCategory.None;
            EditorUtility.SetDirty(data);
        }
    }

    private static PhysicsMaterial GetOrCreateBinPhysicsMaterial()
    {
        PhysicsMaterial mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(BinPhysicsMaterialPath);
        if (mat == null)
        {
            mat = new PhysicsMaterial("BinLowBounce")
            {
                bounciness = 0.05f,
                dynamicFriction = 0.7f,
                staticFriction = 0.8f,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(mat, BinPhysicsMaterialPath);
        }
        else
        {
            mat.bounciness = 0.05f;
            mat.dynamicFriction = 0.7f;
            mat.staticFriction = 0.8f;
            mat.frictionCombine = PhysicsMaterialCombine.Average;
            mat.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static void SyncObjectPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool isFastOrThin = prefabRoot.name == "MetalSpoon" || prefabRoot.name == "GlassMarble";
                bool hasSolidCol = false;
                foreach (Collider c in prefabRoot.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.isTrigger && c.enabled) hasSolidCol = true;
                }
                if (!hasSolidCol)
                {
                    AddFittingCollider(prefabRoot);
                }

                Rigidbody rb = GetOrAdd<Rigidbody>(prefabRoot);
                rb.useGravity = true;
                rb.isKinematic = false;
                rb.linearDamping = 2f;
                rb.angularDamping = 5f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = isFastOrThin
                    ? CollisionDetectionMode.ContinuousDynamic
                    : CollisionDetectionMode.Continuous;
                if (rb.mass <= 0f) rb.mass = 1f;

                XRGrabInteractable grab = GetOrAdd<XRGrabInteractable>(prefabRoot);
                grab.interactionLayers = InteractionLayerMask.GetMask("Default");
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                grab.throwOnDetach = true;
                grab.throwVelocityScale = 0.6f;
                grab.throwAngularVelocityScale = 1f;
                grab.forceGravityOnDetach = false;
                grab.useDynamicAttach = true;
                grab.retainTransformParent = true;

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                Debug.Log($"[Member2Setup] Synced prefab '{path}' (colDet={rb.collisionDetectionMode}, throwVel={grab.throwVelocityScale})");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }
    }

    private static void FixCanvasLayout(Transform canvasTf)
    {
        Transform selPanel = canvasTf.Find("ActivitySelectionPanel");
        Transform selTitle = canvasTf.Find("ActivitySelectionTitle");
        Transform shapeBtn = canvasTf.Find("ShapeActivityButton");
        Transform matBtn = canvasTf.Find("MaterialActivityButton");
        Transform ctrlPanel = canvasTf.Find("ActivityControlPanel");

        if (selPanel != null)
        {
            RectTransform rt = selPanel.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-245f, -114f);
            rt.sizeDelta = new Vector2(440f, 58f);
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            SetImageColor(selPanel.gameObject, new Color(0.059f, 0.090f, 0.165f, 0.90f));
        }

        if (selTitle != null)
        {
            RectTransform rt = selTitle.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-245f, -97f);
            rt.sizeDelta = new Vector2(420f, 20f);
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            var tmp = selTitle.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "CHOOSE YOUR ACTIVITY";
                tmp.fontSize = 14f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.88f, 0.95f, 1f, 1f);
            }
        }

        if (shapeBtn != null)
        {
            RectTransform rt = shapeBtn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-343f, -125f);
            rt.sizeDelta = new Vector2(180f, 28f);
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            SetImageColor(shapeBtn.gameObject, new Color(0.145f, 0.388f, 0.922f, 1f));
            FixButtonLabel(shapeBtn, "Shape Sorting", Color.white, 13f);
        }

        if (matBtn != null)
        {
            RectTransform rt = matBtn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(-147f, -125f);
            rt.sizeDelta = new Vector2(180f, 28f);
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            SetImageColor(matBtn.gameObject, new Color(0.051f, 0.580f, 0.533f, 1f));
            FixButtonLabel(matBtn, "Material Sorting", Color.white, 13f);
        }

        if (ctrlPanel != null)
        {
            RectTransform rt = ctrlPanel.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(245f, -114f);
            rt.sizeDelta = new Vector2(440f, 58f);
            rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
            SetImageColor(ctrlPanel.gameObject, new Color(0.059f, 0.090f, 0.165f, 0.90f));

            ConfigureControlButton(ctrlPanel.Find("StartButton"), new Vector2(-135f, 0f), new Vector2(118f, 32f), "START", new Color(0.086f, 0.639f, 0.290f, 1f));
            ConfigureControlButton(ctrlPanel.Find("StopButton"), new Vector2(0f, 0f), new Vector2(118f, 32f), "STOP", new Color(0.863f, 0.149f, 0.149f, 1f));
            ConfigureControlButton(ctrlPanel.Find("ReplayButton"), new Vector2(135f, 0f), new Vector2(118f, 32f), "REPLAY", new Color(0.918f, 0.345f, 0.047f, 1f));
        }

        // Ensure FeedbackPanel header is clean and text slots are centered.
        Transform fbPanel = canvasTf.Find("FeedbackPanel");
        if (fbPanel != null)
        {
            SetImageColor(fbPanel.gameObject, new Color(0.059f, 0.090f, 0.165f, 0.90f));
            Transform title = fbPanel.Find("FeedbackTitle");
            if (title != null)
            {
                RectTransform rt = title.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 62f);
                var tmp = title.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "FEEDBACK";
                    tmp.fontSize = 18f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(0.73f, 0.90f, 0.99f, 1f);
                }
            }
        }
    }

    private static void ConfigureControlButton(Transform btnTf, Vector2 anchoredPos, Vector2 size, string label, Color bg)
    {
        if (btnTf == null) return;
        RectTransform rt = btnTf.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        rt.localPosition = new Vector3(rt.localPosition.x, rt.localPosition.y, 0f);
        SetImageColor(btnTf.gameObject, bg);
        FixButtonLabel(btnTf, label, Color.white, 15f);
    }

    private static void FixButtonLabel(Transform btnTf, string text, Color color, float fontSize)
    {
        Transform textTf = btnTf.Find("Text (TMP)");
        if (textTf == null) return;
        RectTransform rt = textTf.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        rt.localPosition = new Vector3(0f, 0f, 0f);

        TextMeshProUGUI tmp = textTf.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = text;
            tmp.color = color;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            EditorUtility.SetDirty(tmp);
        }
        EditorUtility.SetDirty(rt);
    }

    private static void ConfigureFeedbackText(TextMeshProUGUI tmp, string text, Color color)
    {
        if (tmp == null) return;
        RectTransform rt = tmp.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -12f);
        rt.sizeDelta = new Vector2(200f, 110f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        tmp.text = text;
        tmp.color = color;
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        EditorUtility.SetDirty(tmp);
        EditorUtility.SetDirty(rt);
    }

    private static GameObject FindAndAdoptZone(Transform searchRoot, Transform newParent, string[] candidateNames, string targetName)
    {
        GameObject found = null;
        foreach (string n in candidateNames)
        {
            Transform t = FindChildRecursive(searchRoot, n);
            if (t != null)
            {
                found = t.gameObject;
                break;
            }
        }

        if (found == null)
        {
            found = new GameObject(targetName);
        }

        found.name = targetName;
        found.transform.SetParent(newParent, false);
        found.transform.localRotation = Quaternion.identity;
        found.transform.localScale = Vector3.one;
        return found;
    }

    private static void BuildContainerZone(
        GameObject zoneGo,
        Vector3 worldBottomCenter,
        Vector3 outerSize,
        float wallThickness,
        float bottomThickness,
        Material wallMaterial,
        PhysicsMaterial physicsMaterial,
        string labelText,
        Color labelColor,
        ClassificationProperty property,
        ShapeCategory acceptedShape,
        MaterialCategory acceptedMaterial,
        FeedbackController feedbackController,
        ClassificationPropertyController propertyController,
        LessonFlowController lessonFlowController)
    {
        // Place root at bottom-center of the container with uniform scale (1,1,1).
        zoneGo.transform.position = worldBottomCenter;
        zoneGo.transform.rotation = Quaternion.identity;
        zoneGo.transform.localScale = Vector3.one;
        zoneGo.layer = 0;

        // Remove flat-pad visuals & old root trigger/checker/grab/rb components so root is strictly a clean container node.
        DestroyComponentIfPresent<MeshRenderer>(zoneGo);
        DestroyComponentIfPresent<MeshFilter>(zoneGo);
        DestroyComponentIfPresent<Collider>(zoneGo);
        DestroyComponentIfPresent<XRGrabInteractable>(zoneGo);
        DestroyComponentIfPresent<Rigidbody>(zoneGo);
        DestroyComponentIfPresent<ObjectDropChecker>(zoneGo);

        // Configure ClassificationZone on root.
        ClassificationZone zone = GetOrAdd<ClassificationZone>(zoneGo);
        zone.propertyToCheck = property;
        zone.acceptedShape = acceptedShape;
        zone.acceptedMaterial = acceptedMaterial;
        EditorUtility.SetDirty(zone);

        // Clear any previously generated children (making setup idempotent).
        var toDelete = new List<GameObject>();
        foreach (Transform child in zoneGo.transform)
        {
            toDelete.Add(child.gameObject);
        }
        foreach (GameObject c in toDelete)
        {
            UnityEngine.Object.DestroyImmediate(c);
        }

        float w = outerSize.x;
        float h = outerSize.y;
        float d = outerSize.z;
        float t = wallThickness;
        float b = bottomThickness;

        // 1. BinVisual (open-top hollow box: Bottom + 4 side walls with NON-trigger BoxColliders)
        GameObject binVisual = new GameObject("BinVisual");
        binVisual.transform.SetParent(zoneGo.transform, false);

        CreateSolidWall(binVisual.transform, "Bottom",
            new Vector3(0f, b * 0.5f, 0f),
            new Vector3(w, b, d),
            wallMaterial,
            physicsMaterial);

        float wallCenterY = b + (h - b) * 0.5f;
        float wallH = h - b;

        CreateSolidWall(binVisual.transform, "LeftWall",
            new Vector3(-w * 0.5f + t * 0.5f, wallCenterY, 0f),
            new Vector3(t, wallH, d),
            wallMaterial,
            physicsMaterial);

        CreateSolidWall(binVisual.transform, "RightWall",
            new Vector3(w * 0.5f - t * 0.5f, wallCenterY, 0f),
            new Vector3(t, wallH, d),
            wallMaterial,
            physicsMaterial);

        float innerW = w - t * 2f;

        CreateSolidWall(binVisual.transform, "FrontWall",
            new Vector3(0f, wallCenterY, -d * 0.5f + t * 0.5f),
            new Vector3(innerW, wallH, t),
            wallMaterial,
            physicsMaterial);

        CreateSolidWall(binVisual.transform, "BackWall",
            new Vector3(0f, wallCenterY, d * 0.5f - t * 0.5f),
            new Vector3(innerW, wallH, t),
            wallMaterial,
            physicsMaterial);

        // 2. DropTrigger (separate child trigger volume strictly inside the container cavity, below the rim)
        GameObject dropTrigger = new GameObject("DropTrigger");
        dropTrigger.transform.SetParent(zoneGo.transform, false);
        dropTrigger.transform.localPosition = Vector3.zero;
        dropTrigger.transform.localRotation = Quaternion.identity;
        dropTrigger.transform.localScale = Vector3.one;
        dropTrigger.layer = 0;

        float innerD = d - t * 2f;
        float innerH = h - b;
        float triggerH = innerH - 0.02f; // 0.21m high inside [0.03, 0.24], strictly below 0.26m rim
        BoxCollider triggerCol = dropTrigger.AddComponent<BoxCollider>();
        triggerCol.isTrigger = true;
        triggerCol.center = new Vector3(0f, b + triggerH * 0.5f, 0f);
        triggerCol.size = new Vector3(innerW - 0.04f, triggerH, innerD - 0.04f);
        EditorUtility.SetDirty(triggerCol);

        ObjectDropChecker checker = dropTrigger.AddComponent<ObjectDropChecker>();
        checker.classificationZone = zone;
        checker.triggerCollider = triggerCol;
        checker.feedbackController = feedbackController;
        checker.propertyController = propertyController;
        checker.lessonFlowController = lessonFlowController;
        checker.maxLinearSpeed = 0.10f;
        checker.maxAngularSpeed = 0.25f;
        checker.requiredSettleTime = 0.35f;
        EditorUtility.SetDirty(checker);

        // 3. Readable Label (upright sign plaque above back lip + crisp badge on front outer wall facing player -Z)
        CreateWorldLabel(zoneGo.transform, "Label", labelText, new Vector3(0f, h + 0.14f, d * 0.5f - t * 0.5f), new Vector2(w + 0.04f, 0.20f), 1.3f, Color.white, true);
        CreateWorldLabel(zoneGo.transform, "FrontLabel", labelText, new Vector3(0f, b + wallH * 0.5f, -d * 0.5f - 0.008f), new Vector2(w - 0.06f, 0.16f), 1.05f, labelColor, false);
    }

    private static void CreateSolidWall(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, PhysicsMaterial physicsMat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.layer = 0;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localRotation = Quaternion.identity;
        wall.transform.localScale = localScale;

        BoxCollider col = wall.GetComponent<BoxCollider>();
        col.isTrigger = false;
        col.sharedMaterial = physicsMat;

        MeshRenderer mr = wall.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        EditorUtility.SetDirty(wall);
    }

    private static void CreateWorldLabel(Transform parent, string name, string text, Vector3 localPos, Vector2 size, float fontSize, Color color, bool addBacking)
    {
        if (addBacking)
        {
            Material plaqueMat = GetOrCreateMaterial("LabelPlaqueMat.mat", new Color(0.059f, 0.090f, 0.165f, 1f), 0f, 0.2f, false);
            GameObject plaque = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plaque.name = name + "_Backing";
            plaque.layer = 0;
            plaque.transform.SetParent(parent, false);
            plaque.transform.localPosition = new Vector3(localPos.x, localPos.y, localPos.z + 0.014f);
            plaque.transform.localRotation = Quaternion.identity;
            plaque.transform.localScale = new Vector3(size.x, size.y, 0.018f);
            UnityEngine.Object.DestroyImmediate(plaque.GetComponent<Collider>());
            plaque.GetComponent<MeshRenderer>().sharedMaterial = plaqueMat;
        }

        GameObject labelGo = new GameObject(name);
        labelGo.layer = 0;
        labelGo.transform.SetParent(parent, false);

        RectTransform rt = labelGo.AddComponent<RectTransform>();
        rt.localPosition = localPos;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        rt.sizeDelta = size;

        TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        EditorUtility.SetDirty(tmp);
    }

    private static Material GetOrCreateMaterial(string fileName, Color color, float metallic, float smoothness, bool transparent)
    {
        string path = $"{MaterialFolder}/{fileName}";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        if (transparent)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = -1;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void WireButton(Transform buttonTf, UnityEngine.Events.UnityAction action)
    {
        if (buttonTf == null)
        {
            throw new Exception("Button Transform not found when wiring OnClick!");
        }

        Button btn = buttonTf.GetComponent<Button>();
        if (btn == null)
        {
            throw new Exception($"Button component missing on {buttonTf.name}!");
        }

        // Remove any prior persistent calls to avoid duplicates.
        int count = btn.onClick.GetPersistentEventCount();
        for (int i = count - 1; i >= 0; i--)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        }

        UnityEventTools.AddVoidPersistentListener(btn.onClick, action);
        EditorUtility.SetDirty(btn);
    }

    private static void SetImageColor(GameObject go, Color color)
    {
        Image img = go.GetComponent<Image>();
        if (img != null)
        {
            img.color = color;
            EditorUtility.SetDirty(img);
        }
    }

    private static void DisableIfPresent(Transform tf)
    {
        if (tf != null)
        {
            tf.gameObject.SetActive(false);
            EditorUtility.SetDirty(tf.gameObject);
        }
    }

    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing;
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    private static Transform FindChildRecursive(Transform root, string exactName)
    {
        if (root == null) return null;
        if (root.name == exactName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = FindChildRecursive(root.GetChild(i), exactName);
            if (hit != null) return hit;
        }
        return null;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static void DestroyComponentIfPresent<T>(GameObject go) where T : Component
    {
        T[] comps = go.GetComponents<T>();
        foreach (T c in comps)
        {
            UnityEngine.Object.DestroyImmediate(c);
        }
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        for (int i = 0; i < go.transform.childCount; i++)
        {
            SetLayerRecursively(go.transform.GetChild(i).gameObject, layer);
        }
    }
}
#endif
