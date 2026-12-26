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
    private const string MaterialFolder = "Assets/Scene/Material";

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

        feedbackController.correctMessage = correctTextTf.gameObject;
        feedbackController.tryAgainMessage = tryAgainTextTf.gameObject;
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

        // 4. Configure all 10 learning objects (preserving Member 1's 3D meshes & positions).
        List<ClassifiableObject> configuredObjects = ConfigureLearningObjects(envRoot.transform);

        // 5. Prepare clean URP materials for 3D containers.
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

        BuildContainerZone(glassZone, new Vector3(startX + pitchX * 0, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, glassMat, "GLASS", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Glass, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(plasticZone, new Vector3(startX + pitchX * 1, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, plasticMat, "PLASTIC", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Plastic, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(woodZone, new Vector3(startX + pitchX * 2, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, woodMat, "WOOD", Color.white,
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Wood, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(metalZone, new Vector3(startX + pitchX * 3, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, metalMat, "METAL", new Color(0.10f, 0.14f, 0.20f, 1f),
            ClassificationProperty.Material, ShapeCategory.None, MaterialCategory.Metal, feedbackController, propertyController, lessonFlowController);

        BuildContainerZone(paperZone, new Vector3(startX + pitchX * 4, benchTopY, benchCenterZ), matBinSize, 0.035f, 0.03f, paperMat, "PAPER", new Color(0.12f, 0.16f, 0.23f, 1f),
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
        Debug.Log($"[VERIFY] ClassifiableObject count in scene: {allClassifiable.Length} (expected 10)");
        if (allClassifiable.Length != 10) errors++;

        foreach (var m in Mappings)
        {
            Transform tf = FindChildRecursive(envRoot.transform, m.SceneObjectName);
            if (tf == null)
            {
                Debug.LogError($"[VERIFY] Missing object: {m.SceneObjectName}");
                errors++;
                continue;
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

            Debug.Log($"[VERIFY] OBJ '{m.SceneObjectName}' -> data={co?.objectData?.displayName} (Shape={co?.objectData?.shape}, Material={co?.objectData?.material}) layer={tf.gameObject.layer} pos={tf.position} grav={rb?.useGravity} kin={rb?.isKinematic} colDet={rb?.collisionDetectionMode} grabMove={grab?.movementType}");
        }

        // Check FeedbackController
        FeedbackController fb = UnityEngine.Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
        if (fb == null || fb.correctMessage == null || fb.tryAgainMessage == null)
        {
            Debug.LogError("[VERIFY] FeedbackController or its text references are missing!");
            errors++;
        }
        else
        {
            if (fb.correctMessage.activeSelf || fb.tryAgainMessage.activeSelf)
            {
                Debug.LogError($"[VERIFY] Feedback texts must start hidden! Correct={fb.correctMessage.activeSelf}, TryAgain={fb.tryAgainMessage.activeSelf}");
                errors++;
            }
            else
            {
                Debug.Log("[VERIFY] FeedbackController wired cleanly; both CorrectText and TryAgainText start hidden.");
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
            if (trig == null || !trig.isTrigger) { Debug.LogError($"[VERIFY] {z.name} missing DropTrigger IsTrigger BoxCollider"); errors++; }
            if (checker == null || checker.classificationZone != z || checker.feedbackController == null || checker.propertyController == null || checker.lessonFlowController == null)
            {
                Debug.LogError($"[VERIFY] {z.name} DropTrigger ObjectDropChecker missing references!");
                errors++;
            }
            Debug.Log($"[VERIFY] ZONE '{z.name}' prop={z.propertyToCheck} shape={z.acceptedShape} mat={z.acceptedMaterial} pos={z.transform.position} activeInHier={z.gameObject.activeInHierarchy}");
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
        Debug.Log($"[VERIFY] Classification Matrix (10 objects x 7 zones = 70 checks): PASS={matrixPass}, FAIL={matrixFail}");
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
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Feedback initial hidden");
        fbCtrl.ShowCorrect();
        Assert(fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Feedback ShowCorrect shows only Correct");
        fbCtrl.ShowIncorrect();
        Assert(!fbCtrl.correctMessage.activeSelf && fbCtrl.tryAgainMessage.activeSelf, "Feedback ShowIncorrect shows only TryAgain");
        fbCtrl.ClearFeedback();
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Feedback ClearFeedback hides both");

        // 2. Start -> Activity Switching (Shape -> Material -> Shape)
        flowCtrl.StartActivity();
        propCtrl.SelectShapeActivity();
        Assert(propCtrl.ActiveProperty == ClassificationProperty.Shape, "ActiveProperty = Shape");
        Assert(propCtrl.shapeZonesGroup.activeSelf && !propCtrl.materialZonesGroup.activeSelf, "Only Shape zones active");
        int activeShapeObjs = 0;
        foreach (var co in propCtrl.classifiableObjects) if (co.gameObject.activeSelf) activeShapeObjs++;
        Assert(activeShapeObjs == 8, $"Shape active objects = {activeShapeObjs} (expected 8)");
        Assert(!fbCtrl.correctMessage.activeSelf && !fbCtrl.tryAgainMessage.activeSelf, "Feedback cleared on Shape switch");

        // Helper to run drop checker by object name & zone name
        ObjectDropChecker GetChecker(string zoneName)
        {
            Transform zt = FindChildRecursive(envRoot.transform, zoneName);
            return zt != null ? zt.Find("DropTrigger")?.GetComponent<ObjectDropChecker>() : null;
        }
        GameObject GetObj(string objName) => FindChildRecursive(envRoot.transform, objName)?.gameObject;

        // Shape activity tests (8 correct, 2 excluded, 2 incorrect)
        string[] roundObjs = { "GlassMarble", "Ball", "soccer_ball", "Apple", "Orange" };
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

            // Ensure Layer 0 (Default) so physics/raycasting behaves consistently.
            SetLayerRecursively(go, 0);

            // Ensure ClassifiableObject and correct ObjectPropertyData reference.
            ClassifiableObject classifiable = GetOrAdd<ClassifiableObject>(go);
            classifiable.objectData = data;
            EditorUtility.SetDirty(classifiable);
            result.Add(classifiable);

            // Ensure at least one enabled non-trigger collider exists.
            Collider[] existingCols = go.GetComponentsInChildren<Collider>(true);
            bool hasNonTrigger = false;
            foreach (Collider c in existingCols)
            {
                if (c is MeshCollider mc && !mc.convex)
                {
                    // Dynamic rigidbodies require convex MeshColliders.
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

            // Ensure Rigidbody with reliable settings for grabbing & container collisions.
            Rigidbody rb = GetOrAdd<Rigidbody>(go);
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            if (rb.mass <= 0f) rb.mass = 1f;
            EditorUtility.SetDirty(rb);

            // Ensure XRGrabInteractable compatible with Member 1's Default interaction layer.
            XRGrabInteractable grab = GetOrAdd<XRGrabInteractable>(go);
            grab.interactionLayers = InteractionLayerMask.GetMask("Default");
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            grab.forceGravityOnDetach = false;
            grab.useDynamicAttach = true;
            grab.retainTransformParent = true;
            EditorUtility.SetDirty(grab);

            // Lift slightly only if currently intersecting LeftBench top? Keep Member 1's position; just log bounds.
            Debug.Log($"[Member2Setup] Configured '{go.name}' -> {data.displayName} (Shape={data.shape}, Mat={data.material}) at {go.transform.position}");
        }

        return result;
    }

    private static void AddFittingCollider(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            go.AddComponent<BoxCollider>();
            return;
        }

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            b.Encapsulate(renderers[i].bounds);
        }

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.center = go.transform.InverseTransformPoint(b.center);
        Vector3 s = go.transform.lossyScale;
        box.size = new Vector3(
            Mathf.Abs(s.x) > 1e-4f ? b.size.x / Mathf.Abs(s.x) : b.size.x,
            Mathf.Abs(s.y) > 1e-4f ? b.size.y / Mathf.Abs(s.y) : b.size.y,
            Mathf.Abs(s.z) > 1e-4f ? b.size.z / Mathf.Abs(s.z) : b.size.z
        );
        box.isTrigger = false;
        EditorUtility.SetDirty(box);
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
            wallMaterial);

        float wallCenterY = b + (h - b) * 0.5f;
        float wallH = h - b;

        CreateSolidWall(binVisual.transform, "LeftWall",
            new Vector3(-w * 0.5f + t * 0.5f, wallCenterY, 0f),
            new Vector3(t, wallH, d),
            wallMaterial);

        CreateSolidWall(binVisual.transform, "RightWall",
            new Vector3(w * 0.5f - t * 0.5f, wallCenterY, 0f),
            new Vector3(t, wallH, d),
            wallMaterial);

        float innerW = w - t * 2f;

        CreateSolidWall(binVisual.transform, "FrontWall",
            new Vector3(0f, wallCenterY, -d * 0.5f + t * 0.5f),
            new Vector3(innerW, wallH, t),
            wallMaterial);

        CreateSolidWall(binVisual.transform, "BackWall",
            new Vector3(0f, wallCenterY, d * 0.5f - t * 0.5f),
            new Vector3(innerW, wallH, t),
            wallMaterial);

        // 2. DropTrigger (separate child trigger volume strictly inside the container cavity)
        GameObject dropTrigger = new GameObject("DropTrigger");
        dropTrigger.transform.SetParent(zoneGo.transform, false);
        dropTrigger.transform.localPosition = Vector3.zero;
        dropTrigger.layer = 0;

        float innerD = d - t * 2f;
        float triggerH = h + 0.08f; // rises slightly above rim to catch dropped items cleanly
        BoxCollider triggerCol = dropTrigger.AddComponent<BoxCollider>();
        triggerCol.isTrigger = true;
        triggerCol.center = new Vector3(0f, b + triggerH * 0.5f, 0f);
        triggerCol.size = new Vector3(innerW - 0.01f, triggerH, innerD - 0.01f);
        EditorUtility.SetDirty(triggerCol);

        ObjectDropChecker checker = dropTrigger.AddComponent<ObjectDropChecker>();
        checker.classificationZone = zone;
        checker.feedbackController = feedbackController;
        checker.propertyController = propertyController;
        checker.lessonFlowController = lessonFlowController;
        EditorUtility.SetDirty(checker);

        // 3. Readable Label (upright sign plaque above back lip + crisp badge on front outer wall facing player -Z)
        CreateWorldLabel(zoneGo.transform, "Label", labelText, new Vector3(0f, h + 0.14f, d * 0.5f - t * 0.5f), new Vector2(w + 0.04f, 0.20f), 1.3f, Color.white, true);
        CreateWorldLabel(zoneGo.transform, "FrontLabel", labelText, new Vector3(0f, b + wallH * 0.5f, -d * 0.5f - 0.008f), new Vector2(w - 0.06f, 0.16f), 1.05f, labelColor, false);
    }

    private static void CreateSolidWall(Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat)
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
