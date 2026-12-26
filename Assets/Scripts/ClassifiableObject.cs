using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ClassifiableObject : MonoBehaviour
{
    [Header("Object Data")]
    public ObjectPropertyData objectData;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Transform initialParent;
    private bool hasCapturedInitialPose;

    private Rigidbody cachedRigidbody;
    private XRGrabInteractable cachedGrabInteractable;

    public bool IsCurrentlyGrabbed => cachedGrabInteractable != null && cachedGrabInteractable.isSelected;
    public XRGrabInteractable GrabInteractable
    {
        get
        {
            if (cachedGrabInteractable == null)
            {
                cachedGrabInteractable = GetComponent<XRGrabInteractable>();
            }
            return cachedGrabInteractable;
        }
    }

    private void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
        cachedGrabInteractable = GetComponent<XRGrabInteractable>();
        CaptureInitialPose();
    }

    public void CaptureInitialPose()
    {
        if (hasCapturedInitialPose)
        {
            return;
        }

        initialPosition = transform.position;
        initialRotation = transform.rotation;
        initialParent = transform.parent;
        hasCapturedInitialPose = true;
    }

    public bool IsValidForProperty(ClassificationProperty property)
    {
        if (objectData == null)
        {
            return false;
        }

        return objectData.GetCategory(property) != null;
    }

    public void ResetToInitialPose()
    {
        if (!hasCapturedInitialPose)
        {
            CaptureInitialPose();
        }

        CancelActiveGrab();

        if (cachedRigidbody == null)
        {
            cachedRigidbody = GetComponent<Rigidbody>();
        }

        if (cachedRigidbody != null && !cachedRigidbody.isKinematic)
        {
            cachedRigidbody.linearVelocity = Vector3.zero;
            cachedRigidbody.angularVelocity = Vector3.zero;
        }

        if (transform.parent != initialParent)
        {
            transform.SetParent(initialParent, true);
        }

        transform.SetPositionAndRotation(initialPosition, initialRotation);

        if (cachedRigidbody != null)
        {
            cachedRigidbody.position = initialPosition;
            cachedRigidbody.rotation = initialRotation;
            if (!cachedRigidbody.isKinematic)
            {
                cachedRigidbody.linearVelocity = Vector3.zero;
                cachedRigidbody.angularVelocity = Vector3.zero;
            }
        }

        Physics.SyncTransforms();
    }

    public void SetInteractable(bool interactable)
    {
        XRGrabInteractable grab = GrabInteractable;
        if (grab == null)
        {
            return;
        }

        if (!interactable)
        {
            CancelActiveGrab();
        }

        grab.enabled = interactable;
    }

    public void CancelActiveGrab()
    {
        XRGrabInteractable grab = GrabInteractable;
        if (grab != null && grab.isSelected && grab.interactionManager != null)
        {
            grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        }
    }
}

