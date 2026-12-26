using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ObjectDropChecker : MonoBehaviour
{
    [Header("Classification Zone")]
    public ClassificationZone classificationZone;
    public BoxCollider triggerCollider;

    [Header("Controllers")]
    public FeedbackController feedbackController;
    public ClassificationPropertyController propertyController;
    public LessonFlowController lessonFlowController;

    [Header("Placement Validation Settings")]
    [Min(0.01f)]
    public float maxLinearSpeed = 0.10f;

    [Min(0.01f)]
    public float maxAngularSpeed = 0.25f;

    [Min(0.05f)]
    public float requiredSettleTime = 0.35f;

    [Min(0.05f)]
    public float recheckCooldown = 0.35f;

    private readonly Dictionary<ClassifiableObject, int> colliderCounts = new Dictionary<ClassifiableObject, int>();
    private readonly Dictionary<ClassifiableObject, bool> evaluatedWhileInside = new Dictionary<ClassifiableObject, bool>();
    private readonly Dictionary<ClassifiableObject, float> settleTimers = new Dictionary<ClassifiableObject, float>();
    private readonly Dictionary<ClassifiableObject, float> outsideSettleTimers = new Dictionary<ClassifiableObject, float>();
    private readonly Dictionary<ClassifiableObject, bool> incompleteShownWhileInside = new Dictionary<ClassifiableObject, bool>();
    private readonly Dictionary<ClassifiableObject, float> lastEvaluationTime = new Dictionary<ClassifiableObject, float>();
    private readonly HashSet<ClassifiableObject> subscribedObjects = new HashSet<ClassifiableObject>();
    private readonly List<ClassifiableObject> candidateBuffer = new List<ClassifiableObject>();
    private readonly List<ClassifiableObject> staleBuffer = new List<ClassifiableObject>();

    private bool isSuppressingChecks;

    private void Awake()
    {
        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<BoxCollider>();
        }
    }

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

        var copy = new List<ClassifiableObject>(subscribedObjects);
        foreach (ClassifiableObject obj in copy)
        {
            UnsubscribeFromObject(obj);
        }

        subscribedObjects.Clear();
        colliderCounts.Clear();
        evaluatedWhileInside.Clear();
        settleTimers.Clear();
        outsideSettleTimers.Clear();
        incompleteShownWhileInside.Clear();
        lastEvaluationTime.Clear();
        candidateBuffer.Clear();
        staleBuffer.Clear();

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
        settleTimers[classifiableObject] = 0f;
        outsideSettleTimers[classifiableObject] = 0f;
        incompleteShownWhileInside[classifiableObject] = false;
        SubscribeToObject(classifiableObject);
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

        RemoveTrackedObject(classifiableObject);
    }

    private void FixedUpdate()
    {
        if (isSuppressingChecks || colliderCounts.Count == 0 || !CanScoreNow())
        {
            return;
        }

        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<BoxCollider>();
            if (triggerCollider == null)
            {
                return;
            }
        }

        candidateBuffer.Clear();
        staleBuffer.Clear();
        foreach (ClassifiableObject key in colliderCounts.Keys)
        {
            candidateBuffer.Add(key);
        }

        foreach (ClassifiableObject obj in candidateBuffer)
        {
            if (obj == null || !obj.gameObject.activeInHierarchy)
            {
                staleBuffer.Add(obj);
                continue;
            }

            // Do not re-trigger an object already placed correctly until the learner re-grabs it or replays.
            if (obj.IsPlacedCorrectly)
            {
                settleTimers[obj] = 0f;
                outsideSettleTimers[obj] = 0f;
                continue;
            }

            bool alreadyEvaluated;
            if (evaluatedWhileInside.TryGetValue(obj, out alreadyEvaluated) && alreadyEvaluated)
            {
                continue;
            }

            if (!obj.IsValidForProperty(classificationZone.propertyToCheck))
            {
                continue;
            }

            // Condition (a): Must be released (not currently selected by an XR interactor).
            if (obj.IsCurrentlyGrabbed)
            {
                settleTimers[obj] = 0f;
                outsideSettleTimers[obj] = 0f;
                continue;
            }

            // Condition (c): Must be settled (low linear and angular velocity).
            Rigidbody rb = obj.CachedRigidbody;
            bool isSettled = rb == null ||
                             rb.isKinematic ||
                             (rb.linearVelocity.magnitude <= maxLinearSpeed &&
                              rb.angularVelocity.magnitude <= maxAngularSpeed);

            if (!isSettled)
            {
                settleTimers[obj] = 0f;
                outsideSettleTimers[obj] = 0f;
                continue;
            }

            // Condition (b): Object collider center must be strictly inside the DropTrigger's local BoxCollider bounds.
            if (!IsObjectCenterInsideTrigger(obj))
            {
                settleTimers[obj] = 0f;

                if (feedbackController != null && feedbackController.incompleteMessage != null)
                {
                    bool alreadyPrompted;
                    if (!incompleteShownWhileInside.TryGetValue(obj, out alreadyPrompted) || !alreadyPrompted)
                    {
                        float outTimer = 0f;
                        outsideSettleTimers.TryGetValue(obj, out outTimer);
                        outTimer += Time.fixedDeltaTime;
                        outsideSettleTimers[obj] = outTimer;

                        if (outTimer >= requiredSettleTime)
                        {
                            incompleteShownWhileInside[obj] = true;
                            feedbackController.ShowIncomplete();
                        }
                    }
                }
                continue;
            }

            // All conditions met: accumulate settle dwell timer.
            outsideSettleTimers[obj] = 0f;
            float timer = 0f;
            settleTimers.TryGetValue(obj, out timer);
            timer += Time.fixedDeltaTime;
            settleTimers[obj] = timer;

            if (timer >= requiredSettleTime)
            {
                TryEvaluateObjectInside(obj);
            }
        }

        for (int i = 0; i < staleBuffer.Count; i++)
        {
            RemoveTrackedObject(staleBuffer[i]);
        }
    }

    public bool IsObjectCenterInsideTrigger(ClassifiableObject obj)
    {
        if (obj == null || triggerCollider == null)
        {
            return false;
        }

        Vector3 worldCenter;
        Bounds solidBounds;
        if (obj.TryGetSolidBounds(out solidBounds))
        {
            worldCenter = solidBounds.center;
        }
        else
        {
            worldCenter = obj.transform.position;
        }

        Vector3 localCenter = triggerCollider.transform.InverseTransformPoint(worldCenter) - triggerCollider.center;
        Vector3 halfSize = triggerCollider.size * 0.5f;

        return Mathf.Abs(localCenter.x) < halfSize.x &&
               Mathf.Abs(localCenter.y) < halfSize.y &&
               Mathf.Abs(localCenter.z) < halfSize.z;
    }

    private void RemoveTrackedObject(ClassifiableObject obj)
    {
        if (obj != null)
        {
            UnsubscribeFromObject(obj);
        }

        colliderCounts.Remove(obj);
        evaluatedWhileInside.Remove(obj);
        settleTimers.Remove(obj);
        outsideSettleTimers.Remove(obj);
        incompleteShownWhileInside.Remove(obj);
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
        if (obj == null)
        {
            return;
        }

        obj.ClearPlacedState();

        if (feedbackController != null)
        {
            feedbackController.ClearIncomplete();
        }

        if (colliderCounts.ContainsKey(obj))
        {
            evaluatedWhileInside[obj] = false;
            settleTimers[obj] = 0f;
            outsideSettleTimers[obj] = 0f;
            incompleteShownWhileInside[obj] = false;
        }
    }

    private void OnObjectSelectExited(SelectExitEventArgs args)
    {
        if (isSuppressingChecks || args.interactableObject == null)
        {
            return;
        }

        ClassifiableObject obj = args.interactableObject.transform.GetComponentInParent<ClassifiableObject>();
        if (obj != null && colliderCounts.ContainsKey(obj))
        {
            // Wait for settle conditions in FixedUpdate() rather than scoring on release frame.
            settleTimers[obj] = 0f;
            outsideSettleTimers[obj] = 0f;
        }
    }

    private void TryEvaluateObjectInside(ClassifiableObject obj)
    {
        if (obj == null || obj.IsPlacedCorrectly || !CanScoreNow())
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
        settleTimers[obj] = 0f;
        outsideSettleTimers[obj] = 0f;
        incompleteShownWhileInside[obj] = false;
        lastEvaluationTime[obj] = Time.time;

        if (feedbackController != null)
        {
            feedbackController.ClearIncomplete();
        }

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
            classifiableObject.MarkPlacedCorrectly();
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
