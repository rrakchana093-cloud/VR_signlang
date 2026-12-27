
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;

public class LessonVideoController : MonoBehaviour
{
    public VideoPlayer videoPlayer;
    public UnityEvent onLessonVideoFinished;

    private void OnEnable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached += OnVideoFinished;
    }

    private void OnDisable()
    {
        if (videoPlayer != null)
            videoPlayer.loopPointReached -= OnVideoFinished;
    }

    public void PlayLesson()
    {
        if (videoPlayer != null)
            videoPlayer.Play();
    }

    public void StopLesson()
    {
        if (videoPlayer != null)
            videoPlayer.Stop();
    }

    public void PauseLesson()
    {
        if (videoPlayer != null)
            videoPlayer.Pause();
    }

    public void ReplayLesson()
    {
        if (videoPlayer != null)
        {
            videoPlayer.Stop();
            videoPlayer.Play();
        }
    }

    private void OnVideoFinished(VideoPlayer player)
    {
        Debug.Log("ISL Lesson Video Completed!");
        onLessonVideoFinished?.Invoke();
    }
}

