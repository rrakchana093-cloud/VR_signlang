
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public class VideoObjectHighlightManager : MonoBehaviour
{
    [Serializable]
    public class HighlightEntry
    {
        public string objectName;

        public GameObject objectRoot;

        public ObjectHighlightEffect highlightEffect;

        [Header("Video Time (Seconds)")]
        public float startTime;
        public float endTime;
    }

    [Header("Existing Unity Video Player")]
    public VideoPlayer videoPlayer;

    [Header("Object Highlight Timeline")]
    public List<HighlightEntry> highlights =
        new List<HighlightEntry>();

    private void Update()
    {
        if (videoPlayer == null)
        {
            ResetAllHighlights();
            return;
        }

        bool videoIsPlaying = videoPlayer.isPlaying;

        double currentTime = videoPlayer.time;

        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null || entry.highlightEffect == null)
                continue;

            bool objectIsAvailable =
                entry.objectRoot != null &&
                entry.objectRoot.activeInHierarchy;

            bool isInsideTimeRange =
                currentTime >= entry.startTime &&
                currentTime < entry.endTime;

            bool shouldHighlight =
                videoIsPlaying &&
                objectIsAvailable &&
                isInsideTimeRange;

            entry.highlightEffect.SetHighlight(shouldHighlight);
            entry.highlightEffect.SetPlaybackActive(shouldHighlight);
        }
    }

    public void ResetAllHighlights()
    {
        foreach (HighlightEntry entry in highlights)
        {
            if (entry == null || entry.highlightEffect == null)
                continue;

            entry.highlightEffect.SetHighlight(false);
            entry.highlightEffect.SetPlaybackActive(false);
        }
    }

    private void OnDisable()
    {
        ResetAllHighlights();
    }
}

