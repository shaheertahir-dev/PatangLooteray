using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeliveryManager : MonoBehaviour
{
    public Kite kitePrefab;
    public Transform player;
    public TMP_Text moneyText;
    public TMP_Text timerText;
    public TMP_Text messageText;
    public ParticleSystem catchEffect;

    public int targetAmount = 2000;
    public int payPerKite = 200;
    public float roundTime = 120f;
    public float deliveryTime = 30f;
    public float throwForce = 6f;
    public int maxSpeedBonus = 150;      // extra Rs for a very fast delivery
    public float goldenChance = 0.5f;    // chance of a golden kite in round 3 and later
    public int goldenMultiplier = 2;     // golden kite pays double

    // Two points per floor: ground, first, second
    private readonly Vector3[] spawnPoints =
    {
        new Vector3(-6f, 1f, 5f), new Vector3(6f, 1f, 5f),
        new Vector3(-3f, 5.2f, 17f), new Vector3(3f, 5.2f, 17f),
        new Vector3(-3f, 9.2f, 17f), new Vector3(3f, 9.2f, 17f)
    };

    private Kite[] kites;
    private int remaining;
    private int carriedIndex = -1;
    private int targetFloor;
    private float roundLeft;
    private float deliveryLeft;
    private bool roundActive;
    private bool finished;

    // Step 1: combo, speed bonus, automatic round start with a countdown
    private int streak;                  // deliveries in a row without a mistake
    private bool countdownRunning;
    private TMP_Text popupText;          // big text in the middle: "+Rs 350 FAST!"
    private TMP_Text comboText;          // combo shown at the top
    private TMP_Text countdownText;      // 3 - 2 - 1 - GO
    private Coroutine popupRoutine;

    // Step 2: golden kite and wind gusts
    private bool carriedGolden;

    // Step 3: race against the rival, stun throw
    public int rivalTarget = 5;              // the rival wins if he delivers this many kites
    public float throwCooldown = 6f;
    private int rivalScore;
    private TMP_Text rivalText;
    private TMP_Text throwLabel;
    private GameObject gameOverPanel;
    private RivalAI rival;
    private float nextThrowTime;
    private int roundsStarted;
    private bool windActive;
    private float nextWindTime;

    private void Start()
    {
        remaining = targetAmount;
        kites = new Kite[spawnPoints.Length];

        for (int i = 0; i < spawnPoints.Length; i++)
            SpawnKite(i);

        rival = FindFirstObjectByType<RivalAI>();
        BuildExtraUi();
        UpdateMoney();
        ShowMessage("Get ready!");
        QueueRound(1f);
    }

    private void Update()
    {
        if (finished) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame) StartRound();
            if (keyboard.eKey.wasPressedThisFrame) Deliver();
            if (keyboard.fKey.wasPressedThisFrame) ThrowStunKite();
        }

        // THROW button label shows the cooldown
        if (throwLabel != null)
        {
            float wait = nextThrowTime - Time.time;
            throwLabel.text = wait > 0f ? "THROW " + Mathf.CeilToInt(wait) : "THROW (F)";
        }

        // Left mouse click delivers too, but not when the click is on a UI button
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame
            && !EventSystem.current.IsPointerOverGameObject())
        {
            Deliver();
        }

        if (!roundActive)
        {
            timerText.text = "";
            return;
        }

        roundLeft -= Time.deltaTime;
        timerText.text = "Round: " + Mathf.CeilToInt(roundLeft) + "s";

        if (carriedIndex >= 0)
        {
            // During a wind gust the delivery timer runs twice as fast
            deliveryLeft -= Time.deltaTime * (windActive ? 2f : 1f);
            timerText.text += "   Deliver: " + Mathf.CeilToInt(deliveryLeft) + "s";

            if (deliveryLeft <= 0f) FailDelivery();
        }

        if (windActive) timerText.text += "   WIND!";
        else if (Time.time >= nextWindTime) StartCoroutine(WindRoutine());

        if (roundActive && roundLeft <= 0f) EndRound();
    }

    // A wind gust: a warning, then 3 seconds where the camera view wobbles and a carried kite's timer drains twice as fast
    private IEnumerator WindRoutine()
    {
        windActive = true;
        nextWindTime = float.MaxValue;
        ShowPopup("WIND GUST! TIMER DRAINS FASTER", new Color(0.4f, 0.9f, 1f));

        Camera cam = Camera.main;
        float baseFov = cam != null ? cam.fieldOfView : 60f;

        yield return new WaitForSeconds(0.8f);

        float t = 0f;
        while (t < 3f && roundActive && !finished)
        {
            t += Time.deltaTime;
            if (cam != null) cam.fieldOfView = baseFov + Mathf.Sin(t * 14f) * 3f;
            yield return null;
        }

        if (cam != null) cam.fieldOfView = baseFov;
        windActive = false;
        nextWindTime = Time.time + Random.Range(15f, 25f);
    }

    public void StartRound()
    {
        if (finished || roundActive) return;

        List<int> choices = new List<int> { 0, 1, 2, 3, 4, 5 };
        List<int> picked = new List<int>();
        int count = Random.Range(2, 5);
        string floors = "";

        for (int i = 0; i < count; i++)
        {
            int pick = Random.Range(0, choices.Count);
            int index = choices[pick];
            choices.RemoveAt(pick);

            kites[index].SetRed(true);
            picked.Add(index);
            floors += " " + (index / 2);
        }

        // Round 2 always has a golden kite; after that it comes in some rounds (goldenChance)
        roundsStarted++;
        bool wantGolden = roundsStarted == 2 || (roundsStarted > 2 && Random.value < goldenChance);
        if (wantGolden)
        {
            List<int> upper = picked.FindAll(i => i >= 2);
            if (upper.Count == 0)
            {
                // no red kite upstairs yet: turn one upper-floor kite red so the golden one can exist
                int forced = Random.Range(2, 6);
                kites[forced].SetRed(true);
                picked.Add(forced);
                upper.Add(forced);
            }

            int g = upper[Random.Range(0, upper.Count)];
            kites[g].SetGolden();
            floors = "";
            foreach (int idx in picked) floors += " " + (idx / 2);
            floors += "  (GOLD kite on floor " + (g / 2) + "!)";
        }

        roundActive = true;
        roundLeft = roundTime;
        nextWindTime = Time.time + Random.Range(15f, 25f);
        ShowMessage("Red kites on floor:" + floors);
    }

    public void TryCollect(Kite kite)
    {
        if (finished || carriedIndex >= 0 || !kite.isRed || kite.heldByRival) return;

        carriedIndex = kite.spawnIndex;
        carriedGolden = kite.isGolden;
        kites[carriedIndex] = null;
        PlayEffect(kite.transform.position);
        Destroy(kite.gameObject);

        targetFloor = (carriedIndex / 2 + Random.Range(1, 3)) % 3;
        deliveryLeft = carriedGolden ? deliveryTime * 0.6f : deliveryTime;

        player.GetComponent<PlayerAnimation>().PlayGrab();
        ShowMessage((carriedGolden ? "GOLDEN kite! " : "") + "Deliver to floor " + targetFloor + " and press E");
    }

    public void Deliver()
    {
        if (finished || carriedIndex < 0) return;

        int currentFloor = Mathf.RoundToInt((player.position.y - 1f) / 4f);
        if (currentFloor != targetFloor)
        {
            ShowMessage("Wrong floor. Go to floor " + targetFloor);
            return;
        }

        ThrowKite();

        // Pay = base + speed bonus (more time left = bigger bonus), times the combo multiplier
        // The golden kite only gets 60% of the time, so compare with that (otherwise it can never be FAST)
        float fullTime = carriedGolden ? deliveryTime * 0.6f : deliveryTime;
        float timeFraction = Mathf.Clamp01(deliveryLeft / fullTime);
        int speedBonus = Mathf.RoundToInt(timeFraction * maxSpeedBonus);
        int multiplier = 1 + Mathf.Min(streak, 2);           // x1, x2, x3
        int pay = (payPerKite + speedBonus) * multiplier;
        if (carriedGolden) pay *= goldenMultiplier;

        SpawnKite(carriedIndex);
        carriedIndex = -1;
        remaining -= pay;
        streak++;

        player.GetComponent<PlayerAnimation>().PlayThrow();
        UpdateMoney();

        string label = "+Rs " + pay;
        if (timeFraction > 0.6f) label += "  FAST!";
        if (multiplier > 1) label += "  COMBO x" + multiplier;
        if (carriedGolden) label += "  GOLDEN x" + goldenMultiplier;
        ShowPopup(label, carriedGolden ? new Color(1f, 0.84f, 0f) : multiplier > 1 ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.9f, 0.2f));
        carriedGolden = false;
        ShowMessage("Delivered! Rs " + pay + " earned");

        if (remaining <= 0) Win();
        else CheckRoundDone();
    }

    // Throws a green kite with a Rigidbody: AddForce pushes it forward and up, gravity pulls it down
    private void ThrowKite()
    {
        Vector3 start = player.position + player.forward * 1.2f + Vector3.up * 1f;

        Kite thrown = Instantiate(kitePrefab, start, kitePrefab.transform.rotation);
        thrown.SetRed(false);
        thrown.GetComponent<Collider>().isTrigger = false;

        Rigidbody body = thrown.gameObject.AddComponent<Rigidbody>();
        body.AddForce((player.forward + Vector3.up * 0.5f) * throwForce, ForceMode.Impulse);
        body.AddTorque(Random.insideUnitSphere * 2f, ForceMode.Impulse);

        PlayEffect(start);
        Destroy(thrown.gameObject, 3f);
    }

    public Kite GetGroundRedKite()
    {
        for (int i = 0; i < 2; i++)
        {
            if (kites[i] != null && kites[i].isRed && !kites[i].heldByRival) return kites[i];
        }

        return null;
    }

    public bool RoundActive { get { return roundActive; } }

    // Shows a big popup from other scripts (the rival)
    public void Announce(string text, Color color)
    {
        ShowPopup(text, color);
    }

    // Throw a kite at the rival: if it flies close to him he is stunned (see ThrownKite)
    public void ThrowStunKite()
    {
        if (finished || Time.time < nextThrowTime) return;
        nextThrowTime = Time.time + throwCooldown;

        Vector3 dir = player.forward;
        if (rival != null)
        {
            Vector3 toRival = rival.transform.position - player.position;
            float height = Mathf.Abs(toRival.y);
            toRival.y = 0f;
            if (height < 2f && toRival.magnitude < 20f) dir = toRival.normalized;   // aim assist on the same floor
        }

        Vector3 start = player.position + dir * 1.2f + Vector3.up * 1.2f;
        Kite thrown = Instantiate(kitePrefab, start, kitePrefab.transform.rotation);
        thrown.SetRed(false);
        thrown.manager = null;
        thrown.GetComponent<Collider>().isTrigger = true;

        ThrownKite proj = thrown.gameObject.AddComponent<ThrownKite>();
        proj.rival = rival;

        Rigidbody body = thrown.gameObject.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.linearVelocity = dir * 16f;

        player.GetComponent<PlayerAnimation>().PlayThrow();
        Destroy(thrown.gameObject, 1.5f);
    }

    public bool PlayerCarrying { get { return carriedIndex >= 0; } }
    public int RoundsStarted { get { return roundsStarted; } }

    // The rival catches you while you carry a kite and takes it: the kite goes back to its spot as a red kite held by the rival
    public Kite RivalStealFromPlayer()
    {
        if (finished || carriedIndex < 0) return null;

        int index = carriedIndex;
        bool golden = carriedGolden;
        carriedIndex = -1;
        carriedGolden = false;

        SpawnKite(index);
        Kite stolen = kites[index];
        if (golden) stolen.SetGolden(); else stolen.SetRed(true);
        stolen.heldByRival = true;

        BreakStreak();
        ShowMessage("The rival stole the kite you carried! Tackle him to get it back!");
        ShowPopup("RIVAL STOLE YOUR KITE!", new Color(1f, 0.3f, 0.3f));
        return stolen;
    }

    // The rival grabs a red kite: it stays red but cannot be collected by the player any more
    public bool RivalPickUp(Kite kite)
    {
        if (finished || kite == null || !kite.isRed || kite.heldByRival) return false;

        kite.heldByRival = true;
        ShowMessage("The rival grabbed a kite! Run into him to tackle it back!");
        ShowPopup("RIVAL GRABBED A KITE!", new Color(1f, 0.55f, 0.1f));
        return true;
    }

    // The rival reached his shop: you lose money and your combo
    public void RivalDelivered(Kite kite)
    {
        if (finished) return;   // the game is already won or lost

        ReturnKiteToSpawn(kite);
        kite.SetRed(false);
        remaining += payPerKite;
        rivalScore++;
        BreakStreak();
        UpdateMoney();
        UpdateRivalText();
        ShowMessage("The rival delivered a kite! Rs " + payPerKite + " added");
        ShowPopup("RIVAL DELIVERED!  +Rs " + payPerKite + " DEBT", new Color(1f, 0.3f, 0.3f));

        if (rivalScore >= rivalTarget) Lose();
        else CheckRoundDone();
    }

    // You ran into the rival while he carried the kite: the kite is back and still red
    public void RivalTackled(Kite kite)
    {
        ReturnKiteToSpawn(kite);
        ShowMessage("Tackled! The kite is back. The rival is stunned.");
        ShowPopup("TACKLED!", new Color(0.3f, 1f, 0.5f));
    }

    private void ReturnKiteToSpawn(Kite kite)
    {
        kite.heldByRival = false;
        kite.transform.SetParent(null);
        kite.transform.position = spawnPoints[kite.spawnIndex];
        kite.transform.rotation = kitePrefab.transform.rotation;
    }

    // Plays a one-time particle burst at the given position
    private void PlayEffect(Vector3 position)
    {
        if (catchEffect == null) return;
        Instantiate(catchEffect, position, Quaternion.identity);
    }

    private void SpawnKite(int index)
    {
        Kite kite = Instantiate(kitePrefab, spawnPoints[index], kitePrefab.transform.rotation);
        kite.manager = this;
        kite.spawnIndex = index;
        kite.SetRed(false);
        kites[index] = kite;
    }

    private void FailDelivery()
    {
        SpawnKite(carriedIndex);
        carriedIndex = -1;
        carriedGolden = false;
        remaining += payPerKite;
        BreakStreak();
        UpdateMoney();
        ShowMessage("Too late! Rs " + payPerKite + " added");
        ShowPopup("TOO LATE!", new Color(1f, 0.3f, 0.3f));
        CheckRoundDone();
    }

    private void EndRound()
    {
        if (carriedIndex >= 0) FailDelivery();

        foreach (Kite kite in kites)
        {
            if (kite != null && kite.isRed)
            {
                // put it back in place and straighten it (a golden kite was left spinning at an angle)
                ReturnKiteToSpawn(kite);
                kite.SetRed(false);
                remaining += payPerKite;
                BreakStreak();
            }
        }

        roundActive = false;
        UpdateMoney();
        ShowMessage("Time up! Next round starting...");
        QueueRound(3f);
    }

    private void CheckRoundDone()
    {
        if (!roundActive || carriedIndex >= 0) return;

        foreach (Kite kite in kites)
        {
            if (kite != null && kite.isRed) return;
        }

        roundActive = false;
        ShowMessage("Round complete! Next round starting...");
        QueueRound(3f);
    }

    private void Win()
    {
        finished = true;
        roundActive = false;
        timerText.text = "";
        if (rival != null) rival.Freeze();   // stop the rival so he cannot "win" during the 3 second wait
        ShowMessage("Target reached! Going to the rooftops...");
        ShowPopup("TARGET REACHED!", new Color(0.3f, 1f, 0.5f));
        Invoke(nameof(LoadNextLevel), 3f);
    }

    private void UpdateRivalText()
    {
        rivalText.text = "RIVAL  " + rivalScore + " / " + rivalTarget;
        rivalText.color = Color.Lerp(Color.white, new Color(1f, 0.25f, 0.2f), rivalScore / (float)rivalTarget);
    }

    // The rival delivered enough kites first: game over
    private void Lose()
    {
        finished = true;
        roundActive = false;
        timerText.text = "";
        if (rival != null) rival.Freeze();
        ShowMessage("The rival won this time...");
        gameOverPanel.SetActive(true);
    }

    private void LoadNextLevel()
    {
        SceneManager.LoadScene("Level2");
    }

    private void UpdateMoney()
    {
        moneyText.text = "Remaining: Rs " + remaining;
    }

    private void ShowMessage(string message)
    {
        messageText.text = message;
    }

    // ------------------------------------------------------------ combo

    private void BreakStreak()
    {
        streak = 0;
        UpdateCombo();
    }

    private void UpdateCombo()
    {
        comboText.text = streak >= 1 ? "COMBO  x" + (1 + Mathf.Min(streak, 2)) + "   (streak " + streak + ")" : "";
    }

    // ------------------------------------------------------------ automatic rounds

    // Waits a little, counts 3-2-1-GO, then starts a round (unless the player already started one)
    private void QueueRound(float wait)
    {
        if (finished || countdownRunning) return;
        StartCoroutine(AutoRoundRoutine(wait));
    }

    private IEnumerator AutoRoundRoutine(float wait)
    {
        countdownRunning = true;
        yield return new WaitForSeconds(wait);

        for (int i = 3; i > 0; i--)
        {
            if (roundActive || finished) break;
            countdownText.text = i.ToString();
            countdownText.transform.localScale = Vector3.one * 1.4f;
            yield return new WaitForSeconds(1f);
        }

        if (!roundActive && !finished)
        {
            countdownText.text = "GO!";
            StartRound();
            yield return new WaitForSeconds(0.7f);
        }

        countdownText.text = "";
        countdownRunning = false;
    }

    private void LateUpdate()
    {
        if (countdownText != null)
            countdownText.transform.localScale = Vector3.Lerp(countdownText.transform.localScale, Vector3.one, 8f * Time.deltaTime);
    }

    // ------------------------------------------------------------ extra UI built by code (nothing to drag in the Inspector)

    private void BuildExtraUi()
    {
        Canvas canvas = moneyText.GetComponentInParent<Canvas>();
        Transform parent = canvas.transform;

        popupText = MakeText(parent, "PopupText", 80f, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1400f, 160f));
        countdownText = MakeText(parent, "CountdownText", 220f, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(800f, 300f));
        comboText = MakeText(parent, "ComboText", 44f, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1000f, 70f));
        comboText.color = new Color(1f, 0.6f, 0.1f);
        popupText.text = "";
        countdownText.text = "";
        comboText.text = "";

        rivalText = MakeText(parent, "RivalText", 42f, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(800f, 60f));
        UpdateRivalText();

        // THROW button (right edge, middle of the screen)
        Image throwImg = MakeBox(parent, "ThrowButton", new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(240f, 110f), new Color(0.15f, 0.35f, 0.7f, 0.9f));
        throwImg.raycastTarget = true;
        Button throwBtn = throwImg.gameObject.AddComponent<Button>();
        throwBtn.targetGraphic = throwImg;
        throwBtn.onClick.AddListener(ThrowStunKite);
        throwLabel = MakeText(throwImg.transform, "Label", 34f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 100f));
        throwLabel.text = "THROW (F)";

        // GAME OVER panel (hidden until the rival wins)
        Image panel = MakeBox(parent, "GameOverPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.82f));
        panel.raycastTarget = true;
        gameOverPanel = panel.gameObject;
        TMP_Text title = MakeText(panel.transform, "Title", 140f, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1400f, 200f));
        title.text = "GAME OVER";
        title.color = new Color(1f, 0.3f, 0.25f);
        TMP_Text sub = MakeText(panel.transform, "Sub", 54f, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1500f, 90f));
        sub.text = "The rival delivered " + rivalTarget + " kites first!";

        MakePanelButton(panel.transform, "TRY AGAIN", new Vector2(-230f, -150f), new Color(0.15f, 0.6f, 0.3f),
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        MakePanelButton(panel.transform, "MAIN MENU", new Vector2(230f, -150f), new Color(0.6f, 0.2f, 0.2f),
            () => SceneManager.LoadScene("MainMenu"));
        gameOverPanel.SetActive(false);
    }

    private Image MakeBox(Transform parent, string objName, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor.x > 0.9f ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void MakePanelButton(Transform parent, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction action)
    {
        Image img = MakeBox(parent, label + " Button", new Vector2(0.5f, 0.5f), pos, new Vector2(420f, 120f), color);
        img.raycastTarget = true;
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(action);
        TMP_Text t = MakeText(img.transform, "Label", 46f, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 100f));
        t.text = label;
    }

    private TMP_Text MakeText(Transform parent, string objName, float size, Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = moneyText.font;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.raycastTarget = false;
        return t;
    }

    private void ShowPopup(string text, Color color)
    {
        if (popupRoutine != null) StopCoroutine(popupRoutine);
        popupRoutine = StartCoroutine(PopupRoutine(text, color));
        UpdateCombo();
    }

    private IEnumerator PopupRoutine(string text, Color color)
    {
        popupText.text = text;
        popupText.color = color;

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.25f);
            popupText.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.15f, k);
            yield return null;
        }
        popupText.transform.localScale = Vector3.one;

        yield return new WaitForSeconds(1.2f);

        t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            popupText.color = new Color(color.r, color.g, color.b, 1f - t / 0.4f);
            yield return null;
        }
        popupText.text = "";
    }
}
