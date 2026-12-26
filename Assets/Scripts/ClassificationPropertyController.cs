using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ClassificationPropertyController : MonoBehaviour
{
    [Header("Active Activity")]
    [SerializeField]
    private ClassificationProperty activeProperty = ClassificationProperty.Shape;

    [Header("Classification Zone Groups")]
    public GameObject shapeZonesGroup;
    public GameObject materialZonesGroup;

    [Header("Learning Objects")]
    public List<ClassifiableObject> classifiableObjects = new List<ClassifiableObject>();

    [Header("UI References")]
    public TMP_Text instructionText;
    public FeedbackController feedbackController;

    [Header("Instruction Messages")]
    [TextArea(2, 4)]
    public string shapeInstruction = "Shape Sorting:\nPick up each object and place it in ROUND or NON-ROUND!";

    [TextArea(2, 4)]
    public string materialInstruction = "Material Sorting:\nPick up each object and place it in GLASS, PLASTIC, WOOD, METAL, or PAPER!";

    public event Action<ClassificationProperty> OnActivityChanged;

    public ClassificationProperty ActiveProperty => activeProperty;

    private ObjectDropChecker[] allDropCheckers;

    private void Awake()
    {
        if (classifiableObjects == null || classifiableObjects.Count == 0)
        {
            classifiableObjects = new List<ClassifiableObject>(
                FindObjectsByType<ClassifiableObject>(FindObjectsInactive.Include)
            );
        }

        RefreshDropCheckerCache();
    }

    private void Start()
    {
        ApplyActivity(activeProperty);
    }

    public void SelectShapeActivity()
    {
        ApplyActivity(ClassificationProperty.Shape);
    }

    public void SelectMaterialActivity()
    {
        ApplyActivity(ClassificationProperty.Material);
    }

    public void ApplyCurrentActivity()
    {
        ApplyActivity(activeProperty);
    }

    public void ApplyActivity(ClassificationProperty property)
    {
        activeProperty = property;

        if (feedbackController != null)
        {
            feedbackController.ClearFeedback();
        }

        ResetAllDropCheckers();

        bool isShape = property == ClassificationProperty.Shape;

        if (shapeZonesGroup != null)
        {
            shapeZonesGroup.SetActive(isShape);
        }

        if (materialZonesGroup != null)
        {
            materialZonesGroup.SetActive(!isShape);
        }

        FilterAndResetObjects(property);
        UpdateInstructionText(property);

        OnActivityChanged?.Invoke(property);
    }

    public void SetObjectsInteractable(bool interactable)
    {
        if (classifiableObjects == null)
        {
            return;
        }

        foreach (ClassifiableObject obj in classifiableObjects)
        {
            if (obj == null)
            {
                continue;
            }

            bool shouldEnable = interactable && obj.gameObject.activeSelf;
            obj.SetInteractable(shouldEnable);
        }
    }

    public void ResetAllDropCheckers()
    {
        if (allDropCheckers == null || allDropCheckers.Length == 0)
        {
            RefreshDropCheckerCache();
        }

        foreach (ObjectDropChecker checker in allDropCheckers)
        {
            if (checker != null)
            {
                checker.ResetZoneTracking();
            }
        }
    }

    private void RefreshDropCheckerCache()
    {
        var list = new List<ObjectDropChecker>();
        if (shapeZonesGroup != null)
        {
            list.AddRange(shapeZonesGroup.GetComponentsInChildren<ObjectDropChecker>(true));
        }
        if (materialZonesGroup != null)
        {
            list.AddRange(materialZonesGroup.GetComponentsInChildren<ObjectDropChecker>(true));
        }
        if (list.Count == 0)
        {
            list.AddRange(FindObjectsByType<ObjectDropChecker>(FindObjectsInactive.Include));
        }
        allDropCheckers = list.ToArray();
    }

    private void FilterAndResetObjects(ClassificationProperty property)
    {
        if (classifiableObjects == null)
        {
            return;
        }

        foreach (ClassifiableObject obj in classifiableObjects)
        {
            if (obj == null)
            {
                continue;
            }

            bool isValid = obj.IsValidForProperty(property);
            obj.ResetToInitialPose();
            obj.gameObject.SetActive(isValid);
        }
    }

    private void UpdateInstructionText(ClassificationProperty property)
    {
        if (instructionText == null)
        {
            return;
        }

        instructionText.text = property == ClassificationProperty.Shape
            ? shapeInstruction
            : materialInstruction;
    }
}
