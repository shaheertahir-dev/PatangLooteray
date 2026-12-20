using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    private void Start()
    {
        // Plain dark blue background
        Camera cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.12f, 0.25f);

        // Canvas and EventSystem are created by code, so the scene stays empty
        GameObject canvasObj = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        Transform root = canvasObj.transform;
        int best = PlayerPrefs.GetInt("BestScore", 0);

        MakeText(root, "PATANG LOOTERAY", 110, new Vector2(0f, 300f), new Color(1f, 0.85f, 0.2f));
        MakeText(root, "Deliver the kites. Chase the cut kite.", 44, new Vector2(0f, 190f), Color.white);
        MakeText(root, "Best score: " + best, 50, new Vector2(0f, 70f), Color.white);

        MakeButton(root, "Start Game", new Vector2(0f, -80f), StartGame);
        MakeButton(root, "Quit", new Vector2(0f, -240f), QuitGame);
    }

    private void StartGame()
    {
        SceneManager.LoadScene("Level1");
    }

    private void QuitGame()
    {
        Application.Quit();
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
        label.rectTransform.sizeDelta = new Vector2(1500f, 160f);
        label.rectTransform.anchoredPosition = pos;
        return label;
    }

    private void MakeButton(Transform parent, string label, Vector2 pos, UnityAction action)
    {
        GameObject obj = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(500f, 130f);
        rect.anchoredPosition = pos;

        obj.GetComponent<Button>().onClick.AddListener(action);
        MakeText(obj.transform, label, 56, Vector2.zero, Color.black);
    }
}