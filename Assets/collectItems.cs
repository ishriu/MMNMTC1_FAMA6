using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class collectItems : MonoBehaviour
{
    public static collectItems Instance { get; private set; }

    public TMP_Text numberText;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public float interactRange = 3.0f;
    [Range(5f, 75f)]
    public float forgivingAngleDegrees = 35f;
    public bool allowCollisionPickup = false;

    int kolekCollected = 0;

    public int CollectiblesCount => kolekCollected;
    public event Action<int> OnCollectibleCountChanged;

    private readonly List<GameObject> trackedCollectibles = new List<GameObject>();
    private Camera playerCamera;
    private GameObject currentTarget;
    private GameObject promptPanel;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        // Attach procedural floating/spinning before legacy Animators evaluate their first frame
        GameObject[] found = GameObject.FindGameObjectsWithTag("kolek");
        trackedCollectibles.Clear();
        for (int i = 0; i < found.Length; i++)
        {
            GameObject item = found[i];
            trackedCollectibles.Add(item);

            FloatingCollectible floater = item.GetComponent<FloatingCollectible>();
            if (floater == null)
            {
                floater = item.AddComponent<FloatingCollectible>();
            }
            floater.Initialize();
        }
    }

    void Start()
    {
        if (numberText != null)
        {
            numberText.text = kolekCollected.ToString();
        }

        playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        EnsurePromptUI();
        SetPromptVisible(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Update()
    {
        if (PopupManager.IsInputBlocked || GameStateManager.IsGameEnded)
        {
            currentTarget = null;
            SetPromptVisible(false);
            return;
        }

        currentTarget = FindBestCollectibleTarget();
        SetPromptVisible(currentTarget != null);

        if (currentTarget != null && Input.GetKeyDown(interactKey))
        {
            Collect(currentTarget);
            currentTarget = null;
            SetPromptVisible(false);
        }
    }

    void OnCollisionEnter(Collision collectibles)
    {
        if (!allowCollisionPickup)
        {
            return;
        }

        if (collectibles.gameObject.CompareTag("kolek"))
        {
            Collect(collectibles.gameObject);
        }
    }

    private void Collect(GameObject item)
    {
        if (item == null || !item.CompareTag("kolek"))
        {
            return;
        }

        item.tag = "Untagged";
        trackedCollectibles.Remove(item);
        Destroy(item);

        kolekCollected++;

        if (numberText != null)
        {
            numberText.text = kolekCollected.ToString();
        }

        OnCollectibleCountChanged?.Invoke(kolekCollected);

        if (PopupManager.Instance != null)
        {
            PopupManager.Instance.ShowNextPopup();
        }
    }

    private GameObject FindBestCollectibleTarget()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
            if (playerCamera == null) return null;
        }

        Vector3 camPos = playerCamera.transform.position;
        Vector3 camForward = playerCamera.transform.forward;

        GameObject best = null;
        float bestScore = float.MaxValue;

        for (int i = trackedCollectibles.Count - 1; i >= 0; i--)
        {
            GameObject item = trackedCollectibles[i];
            if (item == null || !item.activeInHierarchy || !item.CompareTag("kolek"))
            {
                trackedCollectibles.RemoveAt(i);
                continue;
            }

            Vector3 targetPos = GetItemWorldCenter(item);
            Vector3 toItem = targetPos - camPos;
            float distance = toItem.magnitude;
            if (distance > interactRange)
            {
                continue;
            }

            float angle = distance > 0.001f ? Vector3.Angle(camForward, toItem) : 0f;
            if (angle > forgivingAngleDegrees)
            {
                continue;
            }

            if (IsBlockedByRoomWall(camPos, targetPos, item))
            {
                continue;
            }

            // Favor items closest to the center of view, breaking ties by distance
            float score = angle + distance * 4f;
            if (score < bestScore)
            {
                bestScore = score;
                best = item;
            }
        }

        return best;
    }

    private static Vector3 GetItemWorldCenter(GameObject item)
    {
        Renderer rend = item.GetComponentInChildren<Renderer>();
        return rend != null ? rend.bounds.center : item.transform.position;
    }

    private static bool IsBlockedByRoomWall(Vector3 origin, Vector3 targetPos, GameObject targetItem)
    {
        if (!Physics.Linecast(origin, targetPos, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Transform hitTransform = hit.transform;
        if (hitTransform == null || hitTransform.IsChildOf(targetItem.transform))
        {
            return false;
        }

        // Only block if a solid room wall is between the camera and the collectible
        Transform current = hitTransform;
        while (current != null)
        {
            if (current.name == "Room" || current.name.StartsWith("Bedroom Built-In"))
            {
                return true;
            }
            current = current.parent;
        }

        return false;
    }

    private void EnsurePromptUI()
    {
        if (promptPanel != null) return;

        Canvas canvas = numberText != null ? numberText.canvas : FindObjectOfType<Canvas>();
        if (canvas == null) return;

        promptPanel = new GameObject("CollectPrompt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        promptPanel.layer = canvas.gameObject.layer;
        promptPanel.transform.SetParent(canvas.transform, false);

        RectTransform rect = promptPanel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.22f);
        rect.anchorMax = new Vector2(0.5f, 0.22f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(360f, 54f);
        rect.anchoredPosition = Vector2.zero;

        Image bg = promptPanel.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.72f);
        bg.raycastTarget = false;

        GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObj.layer = canvas.gameObject.layer;
        labelObj.transform.SetParent(promptPanel.transform, false);

        RectTransform lRect = labelObj.GetComponent<RectTransform>();
        lRect.anchorMin = Vector2.zero;
        lRect.anchorMax = Vector2.one;
        lRect.offsetMin = new Vector2(12f, 4f);
        lRect.offsetMax = new Vector2(-12f, -4f);

        TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
        tmp.text = "PRESS [E] TO COLLECT";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.fontSize = 26f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 16f;
        tmp.fontSizeMax = 28f;
        tmp.raycastTarget = false;
        if (numberText != null && numberText.font != null)
        {
            tmp.font = numberText.font;
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptPanel != null && promptPanel.activeSelf != visible)
        {
            promptPanel.SetActive(visible);
        }
    }
}
