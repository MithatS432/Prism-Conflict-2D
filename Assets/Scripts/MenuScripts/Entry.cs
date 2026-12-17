using UnityEngine;
using System.Collections;
using PrismConflict.Core;
using TMPro;

public class Entry : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI entryText;
    [SerializeField] private float entryDuration = 78f;
    [SerializeField] private float fadeOutDuration = 2f;
    [SerializeField] private float waitBeforeFade = 1f;
    [SerializeField] private GameObject entryPanel;
    [SerializeField] private GameObject legionPanel;


    private CanvasGroup canvasGroup;

    private void Start()
    {
        if (MatchState.ConsumeLegionSelectionRequest())
        {
            entryPanel.SetActive(false);
            legionPanel.SetActive(true);
            return;
        }

        canvasGroup = entryPanel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = entryPanel.AddComponent<CanvasGroup>();
        }

        if (entryPanel != null)
        {
            entryPanel.SetActive(true);
        }

        canvasGroup.alpha = 1f;

        StartCoroutine(TypeWriterEffect());
    }

    private IEnumerator TypeWriterEffect()
    {
        entryText.ForceMeshUpdate();

        int totalCharacters = entryText.textInfo.characterCount;
        entryText.maxVisibleCharacters = 0;

        float delay = entryDuration / totalCharacters;

        for (int i = 0; i <= totalCharacters; i++)
        {
            entryText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(delay);
        }

        yield return new WaitForSeconds(waitBeforeFade);

        float elapsedTime = 0f;
        float startAlpha = canvasGroup.alpha;

        while (elapsedTime < fadeOutDuration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / fadeOutDuration);
            yield return null;
        }

        canvasGroup.alpha = 0f;
        entryPanel.SetActive(false);
        legionPanel.SetActive(true);
    }
}