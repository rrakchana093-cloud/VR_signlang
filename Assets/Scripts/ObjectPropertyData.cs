using UnityEngine;

[CreateAssetMenu(
    fileName = "NewObjectData",
    menuName = "VR Classroom/Object Property Data"
)]
public class ObjectPropertyData : ScriptableObject
{
    [Header("Object Information")]
    public string objectId;
    public string displayName;
    public GameObject prefab;

    [Header("Object Properties")]
    public ShapeCategory shape;
    public MaterialCategory material;

    public string GetCategory(ClassificationProperty property)
    {
        if (property == ClassificationProperty.Shape)
        {
            return shape == ShapeCategory.None
                ? null
                : shape.ToString();
        }

        if (property == ClassificationProperty.Material)
        {
            return material == MaterialCategory.None
                ? null
                : material.ToString();
        }

        return null;
    }
}
