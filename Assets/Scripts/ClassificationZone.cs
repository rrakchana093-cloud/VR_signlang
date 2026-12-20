
using UnityEngine;

public class ClassificationZone : MonoBehaviour
{
    [Header("Classification Settings")]
    public ClassificationProperty propertyToCheck;

    [Header("Accepted Shape")]
    public ShapeCategory acceptedShape;

    [Header("Accepted Material")]
    public MaterialCategory acceptedMaterial;

    public bool IsCorrect(ObjectPropertyData objectData)
    {
        if (objectData == null)
        {
            Debug.LogWarning("Object data is missing!");
            return false;
        }

        switch (propertyToCheck)
        {
            case ClassificationProperty.Shape:
                return objectData.shape != ShapeCategory.None &&
                       objectData.shape == acceptedShape;

            case ClassificationProperty.Material:
                return objectData.material != MaterialCategory.None &&
                       objectData.material == acceptedMaterial;

            default:
                Debug.LogWarning("Invalid classification property!");
                return false;
        }
    }
}

