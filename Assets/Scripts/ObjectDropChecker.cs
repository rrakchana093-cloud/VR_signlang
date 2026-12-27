using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ObjectDropChecker : MonoBehaviour
{
    [Header("Classification Zone")]
    public ClassificationZone classificationZone;

    [Header("Controllers")]
    public FeedbackController feedbackController;
    public ClassificationPropertyController propertyController;
    public LessonFlowController lessonFlowController;

    [Header("Detection Settings")]
    [Min(0.05f)]
    public float recheckCooldown = 0.35f;

    [Header("Settle Validation")]
    [Min(0f)]
    public float settleDelay = 0.2f;

    [Min(0.1f)]
    public float maxSettleWait = 1.5f;

    [Min(0.01f)]
    public float maxSettleSpeed = 0.5f;

    private readonly Dictionary<ClassifiableObject, int> colliderCounts = new Dictionary<ClassifiableObject, int>();
    private readonly Dictionary<ClassifiableObject, bool> evaluatedWhileInside = new Dictionary<ClassifiableObject, bool>();
    private readonly Dictionary<ClassifiableObject, float> lastEvaluationTime = new Dictionary<ClassifiableObject, float>();
    private readonly Dictionary<ClassifiableObject, Coroutine> pendingEvaluations = new Dictionary<ClassifiableObject, Coroutine>();
    private readonly HashSet<ClassifiableObject> subscribedObjects = new HashSet<ClassifiableObject>();

    private bool isSuppressingChecks;

    private void OnDisable()
    {
        ResetZoneTracking();
    }

    private void OnDestroy()
    {
        ResetZoneTracking();
    }

    public void ResetZoneTracking()
    {
        isSuppressingChecks = true;

        var pendingCopy = new List<Coroutine>(pendingEvaluations.Values);
        foreach (Coroutine c in pendingCopy)
        {
            if (c != null)
            {
                StopCoroutine(c);
            }
        }
        pendingEvaluations.Clear();

        var copy = new List<ClassifiableObject>(subscribedObjects);
        foreach (ClassifiableObject obj in copy)
        {
            UnsubscribeFromObject(obj);
        }

        subscribedObjects.Clear();
        colliderCounts.Clear();
        evaluatedWhileInside.Clear();
        lastEvaluationTime.Clear();

        isSuppressingChecks = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null || isSuppressingChecks)
        {
            return;
        }

        ClassifiableObject classifiableObject = other.GetComponentInParent<ClassifiableObject>();
        if (classifiableObject == null)
        {
            return;
        }

        int count;
        if (colliderCounts.TryGetValue(classifiableObject, out count))
        {
            colliderCounts[classifiableObject] = count + 1;
            return;
        }

        colliderCounts[classifiableObject] = 1;
        evaluatedWhileInside[classifiableObject] = false;
        SubscribeToObject(classifiableObject);

        // Only evaluate after the object settles inside if it is already released.
        // If the learner is still holding it while passing through, wait for selectExited.
        if (!classifiableObject.IsCurrentlyGrabbed)
        {
            ScheduleSettleEvaluation(classifiableObject);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == null || isSuppressingChecks)
        {
            return;
        }

        ClassifiableObject classifiableObject = other.GetComponentInParent<ClassifiableObject>();
        if (classifiableObject == null)
        {
            return;
        }

        int count;
        if (!colliderCounts.TryGetValue(classifiableObject, out count))
        {
            return;
        }

        count -= 1;
        if (count > 0)
        {
            colliderCounts[classifiableObject] = count;
            return;
        }

        CancelPendingEvaluation(classifiableObject);
        colliderCounts.Remove(classifiableObject);
        evaluatedWhileInside.Remove(classifiableObject);
        UnsubscribeFromObject(classifiableObject);
    }

    private void SubscribeToObject(ClassifiableObject obj)
    {
        if (obj == null || subscribedObjects.Contains(obj))
        {
            return;
        }

        XRGrabInteractable grab = obj.GrabInteractable;
        if (grab != null)
        {
            grab.selectEntered.AddListener(OnObjectSelectEntered);
            grab.selectExited.AddListener(OnObjectSelectExited);
            subscribedObjects.Add(obj);
        }
    }

    private void UnsubscribeFromObject(ClassifiableObject obj)
    {
        if (obj == null)
        {
            return;
        }

        XRGrabInteractable grab = obj.GrabInteractable;
        if (grab != null)
        {
            grab.selectEntered.RemoveListener(OnObjectSelectEntered);
            grab.selectExited.RemoveListener(OnObjectSelectExited);
        }

        subscribedObjects.Remove(obj);
    }

    private void OnObjectSelectEntered(SelectEnterEventArgs args)
    {
        if (args.interactableObject == null)
        {
            return;
        }

        ClassifiableObject obj = args.interactableObject.transform.GetComponentInParent<ClassifiableObject>();
        if (obj != null && colliderCounts.ContainsKey(obj))
        {
            // Allow re-scoring when the learner picks up and releases an object again.
            CancelPendingEvaluation(obj);
            evaluatedWhileInside[obj] = false;
        }
    }

    private void OnObjectSelectExited(SelectExitEventArgs args)
    {
        if (isSuppressingChecks || args.interactableObject == null)
        {
            return;
        }

        ClassifiableObject obj = args.interactableObject.transform.GetComponentInParent<ClassifiableObject>();
        if (obj == null || !colliderCounts.ContainsKey(obj))
        {
            return;
        }

        // Object was released while inside this container; wait briefly for it to settle.
        ScheduleSettleEvaluation(obj);
    }

    private void ScheduleSettleEvaluation(ClassifiableObject obj)
    {
        if (obj == null || isSuppressingChecks)
        {
            return;
        }

        if (settleDelay <= 0f || !isActiveAndEnabled)
        {
            TryEvaluateObjectInside(obj);
            return;
        }

        CancelPendingEvaluation(obj);
        pendingEvaluations[obj] = StartCoroutine(WaitForSettleAndEvaluate(obj));
    }

    private void CancelPendingEvaluation(ClassifiableObject obj)
    {
        if (obj == null)
        {
            return;
        }

        Coroutine existing;
        if (pendingEvaluations.TryGetValue(obj, out existing))
        {
            if (existing != null)
            {
                StopCoroutine(existing);
            }
            pendingEvaluations.Remove(obj);
        }
    }

    private System.Collections.IEnumerator WaitForSettleAndEvaluate(ClassifiableObject obj)
    {
        float startTime = Time.time;
        float calmTime = 0f;
        Rigidbody rb = obj != null ? obj.GetComponent<Rigidbody>() : null;

        while (obj != null && !isSuppressingChecks && colliderCounts.ContainsKey(obj) && !obj.IsCurrentlyGrabbed)
        {
            bool isCalm = rb == null || rb.isKinematic || rb.linearVelocity.magnitude <= maxSettleSpeed;
            calmTime = isCalm ? calmTime + Time.deltaTime : 0f;

            if (calmTime >= settleDelay || (Time.time - startTime) >= maxSettleWait)
            {
                pendingEvaluations.Remove(obj);
                TryEvaluateObjectInside(obj);
                yield break;
            }

            yield return null;
        }

        if (obj != null)
        {
            pendingEvaluations.Remove(obj);
        }
    }

    private void TryEvaluateObjectInside(ClassifiableObject obj)
    {
        if (obj == null || !CanScoreNow())
        {
            return;
        }

        bool alreadyEvaluated;
        if (evaluatedWhileInside.TryGetValue(obj, out alreadyEvaluated) && alreadyEvaluated)
        {
            return;
        }

        float lastTime;
        if (lastEvaluationTime.TryGetValue(obj, out lastTime) && Time.time - lastTime < recheckCooldown)
        {
            return;
        }

        if (!obj.IsValidForProperty(classificationZone.propertyToCheck))
        {
            return;
        }

        evaluatedWhileInside[obj] = true;
        lastEvaluationTime[obj] = Time.time;
        EvaluateClassifiableObject(obj);
    }

    public void CheckDroppedObject(GameObject droppedObject)
    {
        if (droppedObject == null)
        {
            Debug.LogWarning("ObjectDropChecker: No object was dropped!");
            return;
        }

        if (!CanScoreNow())
        {
            return;
        }

        ClassifiableObject classifiableObject =
            droppedObject.GetComponentInParent<ClassifiableObject>();

        if (classifiableObject == null || classifiableObject.objectData == null)
        {
            Debug.LogWarning("ObjectDropChecker: Object classification data is missing!");
            return;
        }

        if (!classifiableObject.IsValidForProperty(classificationZone.propertyToCheck))
        {
            return;
        }

        EvaluateClassifiableObject(classifiableObject);
    }

    private bool CanScoreNow()
    {
        if (classificationZone == null)
        {
            Debug.LogError("ObjectDropChecker: Classification Zone is not assigned!", this);
            return false;
        }

        if (lessonFlowController != null && !lessonFlowController.IsActivityRunning)
        {
            return false;
        }

        if (propertyController != null && propertyController.ActiveProperty != classificationZone.propertyToCheck)
        {
            return false;
        }

        return true;
    }

    private void EvaluateClassifiableObject(ClassifiableObject classifiableObject)
    {
        bool isCorrect = classificationZone.IsCorrect(classifiableObject.objectData);

        if (isCorrect)
        {
            Debug.Log($"Correct! {classifiableObject.objectData.displayName} placed in {classificationZone.gameObject.name}.");
            if (feedbackController != null)
            {
                feedbackController.ShowCorrect();
            }
        }
        else
        {
            Debug.Log($"Incorrect! {classifiableObject.objectData.displayName} placed in {classificationZone.gameObject.name}. Try again!");
            if (feedbackController != null)
            {
                feedbackController.ShowIncorrect();
            }
        }
    }
}
