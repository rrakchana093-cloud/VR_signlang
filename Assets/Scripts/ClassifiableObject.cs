using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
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
    private Collider[] cachedSolidColliders;

    public bool IsPlacedCorrectly { get; private set; }
    public bool IsCurrentlyGrabbed => cachedGrabInteractable != null && cachedGrabInteractable.isSelected;

    public Rigidbody CachedRigidbody
    {
        get
        {
            if (cachedRigidbody == null)
            {
                cachedRigidbody = GetComponent<Rigidbody>();
            }
            return cachedRigidbody;
        }
    }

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
        RefreshSolidColliderCache();
        CaptureInitialPose();
    }

    private void OnEnable()
    {
        XRGrabInteractable grab = GrabInteractable;
        if (grab != null)
        {
            grab.selectEntered.AddListener(OnSelectEntered);
        }
    }

    private void OnDisable()
    {
        if (cachedGrabInteractable != null)
        {
            cachedGrabInteractable.selectEntered.RemoveListener(OnSelectEntered);
        }
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        ClearPlacedState();
    }

    public void RefreshSolidColliderCache()
    {
        Collider[] allCols = GetComponentsInChildren<Collider>(true);
        var solids = new List<Collider>(allCols.Length);
        foreach (Collider col in allCols)
        {
            if (col != null && !col.isTrigger)
            {
                solids.Add(col);
            }
        }
        cachedSolidColliders = solids.ToArray();
    }

    public bool TryGetSolidBounds(out Bounds worldBounds)
    {
        if (cachedSolidColliders == null || cachedSolidColliders.Length == 0)
        {
            RefreshSolidColliderCache();
        }

        bool found = false;
        worldBounds = default;

        foreach (Collider col in cachedSolidColliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!found)
            {
                worldBounds = col.bounds;
                found = true;
            }
            else
            {
                worldBounds.Encapsulate(col.bounds);
            }
        }

        return found;
    }

    public void MarkPlacedCorrectly()
    {
        IsPlacedCorrectly = true;

        Rigidbody rb = CachedRigidbody;
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.Sleep();
        }
    }

    public void ClearPlacedState()
    {
        IsPlacedCorrectly = false;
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
        ClearPlacedState();

        Rigidbody rb = CachedRigidbody;
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (transform.parent != initialParent)
        {
            transform.SetParent(initialParent, true);
        }

        transform.SetPositionAndRotation(initialPosition, initialRotation);

        if (rb != null)
        {
            rb.position = initialPosition;
            rb.rotation = initialRotation;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.WakeUp();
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
