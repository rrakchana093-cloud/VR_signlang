using System.Collections;
using UnityEngine;

public class FeedbackController : MonoBehaviour
{
    [Header("Feedback Message Objects")]
    public GameObject correctMessage;
    public GameObject tryAgainMessage;

    [Header("Display Settings")]
    [Min(0.1f)]
    public float displayDuration = 2.5f;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        ClearFeedback();
    }

    private void OnDisable()
    {
        StopHideCoroutine();
    }

    public void ShowCorrect()
    {
        ShowOnly(correctMessage);
    }

    public void ShowIncorrect()
    {
        ShowOnly(tryAgainMessage);
    }

    public void ClearFeedback()
    {
        StopHideCoroutine();

        if (correctMessage != null)
        {
            correctMessage.SetActive(false);
        }

        if (tryAgainMessage != null)
        {
            tryAgainMessage.SetActive(false);
        }
    }

    private void ShowOnly(GameObject targetMessage)
    {
        ClearFeedback();

        if (targetMessage == null)
        {
            Debug.LogWarning("FeedbackController: Target feedback message reference is missing!");
            return;
        }

        targetMessage.SetActive(true);

        if (isActiveAndEnabled && displayDuration > 0f)
        {
            hideCoroutine = StartCoroutine(HideAfterDelay());
        }
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        hideCoroutine = null;
        ClearFeedback();
    }

    private void StopHideCoroutine()
    {
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
            hideCoroutine = null;
        }
    }
}
