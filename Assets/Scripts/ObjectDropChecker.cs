
using UnityEngine;

public class ObjectDropChecker : MonoBehaviour
{
    [Header("Classification Zone")]
    public ClassificationZone classificationZone;

    public void CheckDroppedObject(GameObject droppedObject)
    {
        if (droppedObject == null)
        {
            Debug.LogWarning("No object was dropped!");
            return;
        }

        if (classificationZone == null)
        {
            Debug.LogError("Classification Zone is not assigned!");
            return;
        }

        ClassifiableObject classifiableObject =
            droppedObject.GetComponentInParent<ClassifiableObject>();

        if (classifiableObject == null ||
            classifiableObject.objectData == null)
        {
            Debug.LogWarning("Object classification data is missing!");
            return;
        }

        bool isCorrect = classificationZone.IsCorrect(
            classifiableObject.objectData
        );

        if (isCorrect)
        {
            Debug.Log("Correct! Well done!");
        }
        else
        {
            Debug.Log("Incorrect! Try Again!");
        }
    }
}
