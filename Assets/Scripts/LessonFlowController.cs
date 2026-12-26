using UnityEngine;

public class LessonFlowController : MonoBehaviour
{
    [Header("Controllers")]
    public ClassificationPropertyController propertyController;
    public FeedbackController feedbackController;

    [Header("Flow Settings")]
    public bool startActivityOnLoad = true;

    [SerializeField]
    private LessonStage currentStage = LessonStage.ShapeActivity;

    [SerializeField]
    private bool isActivityRunning;

    public bool IsActivityRunning => isActivityRunning;
    public LessonStage CurrentStage => currentStage;

    private void OnEnable()
    {
        if (propertyController != null)
        {
            propertyController.OnActivityChanged += HandleActivityChanged;
        }
    }

    private void OnDisable()
    {
        if (propertyController != null)
        {
            propertyController.OnActivityChanged -= HandleActivityChanged;
        }
    }

    private void Start()
    {
        if (startActivityOnLoad)
        {
            StartActivity();
        }
        else
        {
            StopActivity();
        }
    }

    public void StartActivity()
    {
        isActivityRunning = true;

        if (propertyController != null)
        {
            currentStage = propertyController.ActiveProperty == ClassificationProperty.Shape
                ? LessonStage.ShapeActivity
                : LessonStage.MaterialActivity;
            propertyController.SetObjectsInteractable(true);
        }

        Debug.Log($"Activity started: {currentStage}");
    }

    public void StopActivity()
    {
        isActivityRunning = false;
        currentStage = LessonStage.Review;

        if (feedbackController != null)
        {
            feedbackController.ClearFeedback();
        }

        if (propertyController != null)
        {
            propertyController.SetObjectsInteractable(false);
        }

        Debug.Log("Activity stopped.");
    }

    public void ReplayActivity()
    {
        if (feedbackController != null)
        {
            feedbackController.ClearFeedback();
        }

        if (propertyController != null)
        {
            propertyController.ApplyCurrentActivity();
        }

        StartActivity();
        Debug.Log($"Activity replayed: {currentStage}");
    }

    private void HandleActivityChanged(ClassificationProperty property)
    {
        if (isActivityRunning)
        {
            currentStage = property == ClassificationProperty.Shape
                ? LessonStage.ShapeActivity
                : LessonStage.MaterialActivity;
        }

        if (propertyController != null)
        {
            propertyController.SetObjectsInteractable(isActivityRunning);
        }
    }
}
