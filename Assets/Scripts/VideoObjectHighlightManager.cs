
using UnityEngine;
using UnityEngine.Video;
using System.Collections.Generic;

[System.Serializable]
public class VideoObjectCue
{
    public GameObject targetObject;
    public double startTime;
    public double endTime;
    public float hoverHeight = 0.25f;
    public Color glowColor = Color.yellow;
}

public class VideoObjectHighlightManager : MonoBehaviour
{
    [Header("Video Settings")]
    public VideoPlayer videoPlayer;

    [Header("Object Highlight Settings")]
    public VideoObjectCue[] cues;

    [Header("Animation Settings")]
    public float hoverSpeed = 3f;
    public float transitionSpeed = 6f;
    public float glowIntensity = 2f;

    private class MaterialState
    {
        public Material material;
        public Color originalEmission;
        public bool originallyEnabled;
    }

    private class ObjectState
    {
        public Transform objectTransform;
        public Rigidbody rb;

        public Vector3 originalPosition;
        public bool originalKinematic;
        public Vector3 originalVelocity;
        public Vector3 originalAngularVelocity;

        public bool isHovering;

        public MaterialState[] materials;
    }

    private ObjectState[] objectStates;
    private bool videoFinished;

    private void Awake()
    {
        objectStates = new ObjectState[cues.Length];

        for (int i = 0; i < cues.Length; i++)
        {
            GameObject obj = cues[i].targetObject;

            if (obj == null)
                continue;

            ObjectState state = new ObjectState();

            state.objectTransform = obj.transform;
            state.rb = obj.GetComponent<Rigidbody>();

            state.originalPosition = obj.transform.position;

            if (state.rb != null)
            {
                state.originalKinematic = state.rb.isKinematic;
                state.originalVelocity = state.rb.linearVelocity;
                state.originalAngularVelocity = state.rb.angularVelocity;
            }

            Renderer[] renderers =
                obj.GetComponentsInChildren<Renderer>(true);

            List<MaterialState> materialStates =
                new List<MaterialState>();

            foreach (Renderer renderer in renderers)
            {
                foreach (Material mat in renderer.materials)
                {
                    if (!mat.HasProperty("_EmissionColor"))
                        continue;

                    MaterialState ms = new MaterialState();

                    ms.material = mat;
                    ms.originalEmission =
                        mat.GetColor("_EmissionColor");

                    ms.originallyEnabled =
                        mat.IsKeywordEnabled("_EMISSION");

                    materialStates.Add(ms);
                }
            }

            state.materials = materialStates.ToArray();

            objectStates[i] = state;
        }
    }

    private void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;

        ResetAllEffects();
    }

    private void Update()
    {
        if (videoPlayer == null ||
            !videoPlayer.isPlaying ||
            videoFinished)
            return;

        double currentTime = videoPlayer.time;

        for (int i = 0; i < cues.Length; i++)
        {
            ObjectState state = objectStates[i];

            if (state == null)
                continue;

            VideoObjectCue cue = cues[i];

            bool active =
                currentTime >= cue.startTime &&
                currentTime < cue.endTime;

            if (active && !state.isHovering)
                StartHover(state);

            if (!active && state.isHovering)
                StopHover(state);

            UpdateGlow(cue, state, active);
        }
    }

    private void FixedUpdate()
    {
        if (videoFinished)
            return;

        for (int i = 0; i < cues.Length; i++)
        {
            ObjectState state = objectStates[i];

            if (state == null || !state.isHovering)
                continue;

            VideoObjectCue cue = cues[i];

            float offset =
                (Mathf.Sin(Time.time * hoverSpeed) + 1f)
                * 0.5f * cue.hoverHeight;

            Vector3 targetPosition =
                state.originalPosition + Vector3.up * offset;

            if (state.rb != null)
            {
                Vector3 nextPosition = Vector3.Lerp(
                    state.rb.position,
                    targetPosition,
                    Time.fixedDeltaTime * transitionSpeed
                );

                state.rb.MovePosition(nextPosition);
            }
        }
    }

    private void StartHover(ObjectState state)
    {
        state.isHovering = true;

        if (state.rb != null)
        {
            state.rb.linearVelocity = Vector3.zero;
            state.rb.angularVelocity = Vector3.zero;
            state.rb.isKinematic = true;
        }
    }

    private void StopHover(ObjectState state)
    {
        state.isHovering = false;

        if (state.rb != null)
        {
            state.rb.position = state.originalPosition;

            state.rb.isKinematic = state.originalKinematic;

            if (!state.originalKinematic)
            {
                state.rb.linearVelocity = state.originalVelocity;
                state.rb.angularVelocity =
                    state.originalAngularVelocity;
            }
        }
        else if (state.objectTransform != null)
        {
            state.objectTransform.position =
                state.originalPosition;
        }
    }

    
private void UpdateGlow(
    VideoObjectCue cue,
    ObjectState state,
    bool active)
{
    foreach (MaterialState ms in state.materials)
    {
        if (ms.material == null)
            continue;

        if (active)
        {
            // Enable emission while the object is highlighted.
            ms.material.EnableKeyword("_EMISSION");

            Color emission =
                cue.glowColor * glowIntensity;

            ms.material.SetColor(
                "_EmissionColor",
                emission
            );
        }
        else
        {
            // Restore original emission.
            ms.material.SetColor(
                "_EmissionColor",
                ms.originalEmission
            );

            if (ms.originallyEnabled)
                ms.material.EnableKeyword("_EMISSION");
            else
                ms.material.DisableKeyword("_EMISSION");
        }
    }
}


    private void OnVideoFinished(VideoPlayer source)
    {
        videoFinished = true;
        ResetAllEffects();

        Debug.Log("Video finished. All effects cleared.");
    }

    private void ResetAllEffects()
    {
        if (objectStates == null)
            return;

        for (int i = 0; i < objectStates.Length; i++)
        {
            ObjectState state = objectStates[i];

            if (state == null)
                continue;

            if (state.isHovering)
                StopHover(state);

            foreach (MaterialState ms in state.materials)
            {
                if (ms.material == null)
                    continue;

                ms.material.SetColor(
                    "_EmissionColor",
                    ms.originalEmission
                );

                if (ms.originallyEnabled)
                    ms.material.EnableKeyword("_EMISSION");
                else
                    ms.material.DisableKeyword("_EMISSION");
            }
        }
    }
}
