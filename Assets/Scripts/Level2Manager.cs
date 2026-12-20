using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Level2Manager : MonoBehaviour
{
    public static Level2Manager Instance;

    public Transform player;
    public TMP_Text scoreText;
    public PlatformSpawner spawner;

    public float fallLimit = -10f;
    public float kiteStartSpeed = 4f;
    public float kiteAcceleration = 0.03f;
    public float kiteHeight = 8f;
    public float minLead = 10f;
    public float maxGap = 40f;
    public int kitePoints = 100;

    private GameObject cutKite;
    private float kiteSpeed;
    private bool kiteLanded;
    private int kites;
    private float elapsed;
    private bool gameOver;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        // Find everything by code, so nothing has to be dragged in the Inspector
        if (player == null) player = GameObject.FindGameObjectWithTag("Player").transform;
        if (spawner == null) spawner = FindFirstObjectByType<PlatformSpawner>();

        if (scoreText == null)
        {
            GameObject hud = GameObject.Find("MoneyText");
            if (hud != null) scoreText = hud.GetComponent<TMP_Text>();
        }

        scoreText.textWrappingMode = TextWrappingModes.NoWrap;
        scoreText.fontSize = 30;

        kiteSpeed = kiteStartSpeed;
        CreateCutKite();
    }

    private void Update()
    {
        if (gameOver) return;

        elapsed += Time.deltaTime;

        float gap = cutKite.transform.position.z - player.position.z;
        MoveKite(gap);

        if (player.position.y < fallLimit)
        {
            EndGame(false, "You fell off the rooftop!");
            return;
        }

        gap = cutKite.transform.position.z - player.position.z;

        if (!kiteLanded && gap > maxGap)
        {
            EndGame(false, "The kite got away!");
            return;
        }

        if (kiteLanded && Vector3.Distance(player.position, cutKite.transform.position) < 3f)
        {
            EndGame(true, "You caught the loot!");
            return;
        }

        UpdateHud(gap);
    }

    // The big cut kite is made completely by code
    private void CreateCutKite()
    {
        cutKite = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cutKite.name = "CutKite";
        Destroy(cutKite.GetComponent<Collider>());

        cutKite.transform.localScale = new Vector3(3f, 3f, 0.1f);
        cutKite.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        cutKite.transform.position = new Vector3(0f, kiteHeight, player.position.z + 15f);
        cutKite.GetComponent<Renderer>().material.color = new Color(1f, 0.2f, 0.5f);
    }

    // The kite drifts forward, then lands on the final rooftop.
    // Too close to the player: it speeds up. Too far ahead: it slows down and waits.
    private void MoveKite(float gap)
    {
        Vector3 pos = cutKite.transform.position;

        if (!kiteLanded)
        {
            kiteSpeed += kiteAcceleration * Time.deltaTime;

            float speed = kiteSpeed;
            if (gap < minLead) speed += (minLead - gap) * 0.8f;
            else if (gap > 25f) speed *= 0.3f;

            pos.z += speed * Time.deltaTime;
            pos.y = kiteHeight + Mathf.Sin(elapsed * 2f);

            if (spawner.FinalZ > 0f && pos.z >= spawner.FinalZ) kiteLanded = true;
        }
        else
        {
            pos.y = Mathf.MoveTowards(pos.y, 1.5f, 3f * Time.deltaTime);
        }

        cutKite.transform.position = pos;
    }

    public void AddCoin()
    {
        if (gameOver) return;

        kites++;
    }

    private void UpdateHud(float gap)
    {
        if (kiteLanded) scoreText.text = "Kites: " + kites + "   Reach the landed kite!";
        else scoreText.text = "Kites: " + kites + "   Chase the kite: " + Mathf.Max(0, Mathf.RoundToInt(gap)) + " m ahead";
    }

    private void EndGame(bool won, string title)
    {
        gameOver = true;
        player.GetComponent<PlayerController>().enabled = false;

        int score = kites * kitePoints;
        if (won) score += Mathf.Max(0, 120 - Mathf.RoundToInt(elapsed)) * 5;

        // PlayerPrefs saves the best score on the phone
        int best = PlayerPrefs.GetInt("BestScore", 0);
        if (score > best)
        {
            best = score;
            PlayerPrefs.SetInt("BestScore", best);
            PlayerPrefs.Save();
        }

        string detail = "Kites: " + kites + "   Time: " + Mathf.RoundToInt(elapsed) + "s\n"
                        + "Score: " + score + "   Best: " + best;
        ShowResult(title, detail);
    }

    // The result screen is built from code: panel, texts and two buttons
    private void ShowResult(string title, string detail)
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();

        GameObject panel = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        MakeText(panel.transform, title, 60, new Vector2(0f, 140f), Color.white);
        MakeText(panel.transform, detail, 34, new Vector2(0f, 20f), Color.white);
        MakeButton(panel.transform, "Retry", new Vector2(-170f, -130f), Restart);
        MakeButton(panel.transform, "Menu", new Vector2(170f, -130f), GoToMenu);
    }

    private TextMeshProUGUI MakeText(Transform parent, string text, float size, Vector2 pos, Color color)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);

        TextMeshProUGUI label = obj.GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(900f, 140f);
        label.rectTransform.anchoredPosition = pos;
        return label;
    }

    private void MakeButton(Transform parent, string label, Vector2 pos, UnityAction action)
    {
        GameObject obj = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(260f, 90f);
        rect.anchoredPosition = pos;

        obj.GetComponent<Button>().onClick.AddListener(action);
        MakeText(obj.transform, label, 40, Vector2.zero, Color.black);
    }

    private void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToMenu()
    {
        if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        else SceneManager.LoadScene("Level1");
    }
}