using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class LegionData
{
    public Sprite sprite;
    public Color color;

    [TextArea(8, 15)]
    public string description;
    public Transform spawnPoint;
    public GameObject playerPrefab;
}

public class ChooseLegion : MonoBehaviour
{
    public static LegionData SelectedLegion;
    public static bool isGameStarted = false;

    [Header("UI")]
    [SerializeField] private Button legionButton;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private GameObject choosePanel;
    [SerializeField] private GameObject fieldsPanel;
    [SerializeField] private GameObject playerPanel;
    [SerializeField] private GameStarter gameStarter;


    [Header("Legions")]
    [SerializeField] private LegionData[] legions;

    [Header("Animation")]
    [SerializeField] private float transitionDuration = 0.25f;
    [SerializeField] private float slideDistance = 150f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip changeClip;
    [SerializeField] private AudioClip confirmClip;

    private int currentIndex = 0;
    private bool isTransitioning = false;

    private RectTransform buttonRect;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        buttonRect = legionButton.GetComponent<RectTransform>();

        canvasGroup = legionButton.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = legionButton.gameObject.AddComponent<CanvasGroup>();
    }

    private void Start()
    {
        UpdateLegionInstant();

        if (fieldsPanel != null)
            fieldsPanel.SetActive(false);

        if (playerPanel != null)
            playerPanel.SetActive(false);
    }

    private void Update()
    {
        if (isTransitioning || isGameStarted)
            return;

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            if (audioSource && changeClip)
                audioSource.PlayOneShot(changeClip);

            int next = (currentIndex + 1) % legions.Length;
            StartCoroutine(ChangeLegion(next, 1));
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            if (audioSource && changeClip)
                audioSource.PlayOneShot(changeClip);

            int next = currentIndex - 1;

            if (next < 0)
                next = legions.Length - 1;

            StartCoroutine(ChangeLegion(next, -1));
        }

        if (Input.GetKeyDown(KeyCode.Return))
        {
            StartCoroutine(SelectLegion());
        }
    }

    private void UpdateLegionInstant()
    {
        legionButton.image.sprite = legions[currentIndex].sprite;
        descriptionText.text = legions[currentIndex].description;

        Color color = legions[currentIndex].color;
        color.a = 1f;
        descriptionText.color = color;
    }

    private IEnumerator ChangeLegion(int newIndex, int direction)
    {
        isTransitioning = true;

        Vector2 startPos = buttonRect.anchoredPosition;
        Vector2 endPos = startPos + Vector2.left * direction * slideDistance;

        float timer = 0f;

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;

            float t = timer / transitionDuration;

            buttonRect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);

            yield return null;
        }

        currentIndex = newIndex;

        legionButton.image.sprite = legions[currentIndex].sprite;
        descriptionText.text = legions[currentIndex].description;
        descriptionText.color = legions[currentIndex].color;

        buttonRect.anchoredPosition = startPos - Vector2.left * direction * slideDistance;

        timer = 0f;

        while (timer < transitionDuration)
        {
            timer += Time.deltaTime;

            float t = timer / transitionDuration;

            buttonRect.anchoredPosition = Vector2.Lerp(
                startPos - Vector2.left * direction * slideDistance,
                startPos,
                t);

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            yield return null;
        }

        buttonRect.anchoredPosition = startPos;
        canvasGroup.alpha = 1f;

        isTransitioning = false;
    }

    private IEnumerator SelectLegion()
    {
        isTransitioning = true;

        SelectedLegion = legions[currentIndex];

        if (audioSource && confirmClip)
            audioSource.PlayOneShot(confirmClip);

        yield return new WaitForSeconds(confirmClip != null ? confirmClip.length : 0f);

        choosePanel.SetActive(false);
        fieldsPanel.SetActive(true);
        playerPanel.SetActive(true);

        gameStarter.StartGame();

        isTransitioning = false;
    }
}