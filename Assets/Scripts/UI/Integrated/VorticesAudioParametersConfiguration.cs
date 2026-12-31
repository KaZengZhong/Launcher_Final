using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SimpleFileBrowser;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VorticesAudioParametersConfiguration : MonoBehaviour, IExperienceParameters
{
    // Modo de lanzamiento 
    [Header("Modo de lanzamiento")]
    [SerializeField] private TMP_Dropdown targetEnvironmentDropdown;

    // Básico (solo Sala) 
    [Header("Básico")]
    [SerializeField] private TMP_InputField sessionNameInput;
    [SerializeField] private TMP_InputField userIdInput;

    //  Step 1: Room Config 
    [Header("Step 1 - Room Config")]
    [SerializeField] private TMP_InputField minRoomsInput;
    [SerializeField] private TMP_InputField maxRoomsInput;

    //  Step 2: Audio Paths 
    [Header("Step 2 - Audio Paths")]
    [SerializeField] private Button          browseAudioButton;
    [SerializeField] private TextMeshProUGUI audioPathsText;

    //  Step 2b: Element Paths (Museum/Circular) 
    [Header("Step 2b - Element Paths (Museum/Circular)")]
    [SerializeField] private Button          browseElementsButton;
    [SerializeField] private TextMeshProUGUI elementPathsText;

    // Secciones condicionales 
    [Header("Secciones condicionales")]
    [Tooltip("GameObject que envuelve los campos solo de Sala (minRooms, maxRooms, roomFilter, directions).")]
    [SerializeField] private GameObject salaOnlySection;
    [Tooltip("GameObject que envuelve los campos solo de Museum/Circular (element paths browser).")]
    [SerializeField] private GameObject museumOnlySection;

    // Step 4: Immersion 
    [Header("Step 4 - Immersion")]
    [SerializeField] private TMP_Dropdown configLevelDropdown;

    // Step 5: Audio Config 
    [Header("Step 5 - Audio Config")]
    [SerializeField] private TMP_InputField baseVolumeInput;
    [SerializeField] private TMP_InputField minDistanceInput;
    [SerializeField] private TMP_InputField maxDistanceInput;
    [SerializeField] private Toggle         roomFilterToggle;

    // Step 6: Directions 
    [Header("Step 6 - Directions")]
    [SerializeField] private TMP_InputField newDirectionInput;
    [SerializeField] private Button         addDirectionButton;
    [SerializeField] private Transform      directionListContent;
    [SerializeField] private GameObject     directionRowPrefab;

    // Categorías Museum 
    [Header("Categorías Museum")]
    [SerializeField] private TMP_InputField newCategoryInput;
    [SerializeField] private Button         addCategoryButton;
    [SerializeField] private Transform      categoryListContent;
    [SerializeField] private GameObject     categoryRowPrefab;

    // Online 
    [Header("Online")]
    [SerializeField] private Toggle          onlineToggle;
    [SerializeField] private GameObject      ipRow;        // fila que se oculta si offline
    [SerializeField] private TMP_InputField  serverIpInput;

    // Voz por proximidad 
    [Header("Voz por proximidad")]
    [SerializeField] private Toggle proximityVoiceToggle; // Si está marcado → canal posicional Vivox

    // Limpiar configuración 
    [Header("Limpiar configuración")]
    [SerializeField] private Button clearParametersButton;

    // Feedback de acciones 
    [Header("Feedback")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    // Estado interno 
    private List<string> audioPaths         = new List<string>();
    private List<string> elementPaths       = new List<string>();
    private List<string> selectedDirections = new List<string>();
    private List<string> categories         = new List<string>();
    private string parametersPath;
    private CanvasGroup  fileBrowserCanvasGroup;
    private bool         isBrowserOpen = false;

    private Coroutine _feedbackCoroutine;

    private static readonly string[] LevelNames = {
        "Nivel 1 · Mono",
        "Nivel 2 · Mono HD",
        "Nivel 3 · Stereo",
        "Nivel 4 · Stereo 3D",
        "Nivel 5 · Stereo 3D + HRTF",
        "Nivel 6 · Stereo 3D máx + HRTF"
    };

    #region Initialize

    private void Awake()
    {
        GameObject browserGO = GameObject.Find("SimpleFileBrowserCanvas");
        if (browserGO != null)
            fileBrowserCanvasGroup = browserGO.GetComponent<CanvasGroup>();
        HideBrowserCanvas();

        SetupFileBrowser();
        SetupDirections();
        SetupCategories();
        if (clearParametersButton != null)
            clearParametersButton.onClick.AddListener(ClearParameters);
        if (onlineToggle != null)
            onlineToggle.onValueChanged.AddListener(_ => UpdateIPRowVisibility());
        if (browseElementsButton != null)
            browseElementsButton.onClick.AddListener(ToggleElementsBrowser);
        if (targetEnvironmentDropdown != null)
            targetEnvironmentDropdown.onValueChanged.AddListener(_ => UpdateSectionsVisibility());
        UpdateIPRowVisibility();
        UpdateSectionsVisibility();
    }

    public void Initialize(int experienceId)
    {
        parametersPath = Application.streamingAssetsPath + "/" + experienceId + "/build/parameters.json";

        SetupTargetDropdown();
        SetupDropdown();
        LoadParameters();
    }

    private void SetupTargetDropdown()
    {
        if (targetEnvironmentDropdown == null) return;
        targetEnvironmentDropdown.ClearOptions();
        targetEnvironmentDropdown.AddOptions(new List<string>
        {
            "Solo audio (navegar menú VR)",
            "Sala — lanzar directo",
            "Museum — lanzar directo"
        });
        targetEnvironmentDropdown.value = 0;
    }

    private void SetupDropdown()
    {
        if (configLevelDropdown == null) return;
        configLevelDropdown.ClearOptions();
        var options = new List<string>();
        for (int i = 0; i < LevelNames.Length; i++)
            options.Add($"Level {i + 1} — {LevelNames[i]}");
        configLevelDropdown.AddOptions(options);
        configLevelDropdown.value = 3;
    }

    private void SetupFileBrowser()
    {
        if (browseAudioButton != null)
            browseAudioButton.onClick.AddListener(ToggleFileBrowser);
    }

    private void SetupDirections()
    {
        if (addDirectionButton != null)
            addDirectionButton.onClick.AddListener(OnAddDirectionClicked);
    }

    private void SetupCategories()
    {
        if (addCategoryButton != null)
            addCategoryButton.onClick.AddListener(OnAddCategoryClicked);
    }

    // Online 
    private void UpdateIPRowVisibility()
    {
        if (ipRow != null)
            ipRow.SetActive(onlineToggle != null && onlineToggle.isOn);
    }

    #endregion

    #region File Browser

    private void ToggleFileBrowser()
    {
        OpenFileBrowser(
            new FileBrowser.Filter("Audio", ".mp3", ".wav", ".ogg", ".aiff"),
            "Seleccionar archivos de audio",
            paths => { audioPaths = new List<string>(paths); RefreshAudioPathsText(); });
    }

    private void ToggleElementsBrowser()
    {
        OpenFileBrowser(
            new FileBrowser.Filter("Elementos", ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp",
                                               ".mp4", ".webm", ".ogv", ".pdf", ".txt"),
            "Seleccionar elementos del museo",
            paths => { elementPaths = new List<string>(paths); RefreshElementPathsText(); });
    }

    private void OpenFileBrowser(FileBrowser.Filter filter, string title, System.Action<string[]> onConfirm)
    {
        Cursor.visible   = true;
        Cursor.lockState = CursorLockMode.None;

        if (fileBrowserCanvasGroup == null)
        {
            GameObject browserGO = GameObject.Find("SimpleFileBrowserCanvas");
            if (browserGO != null)
                fileBrowserCanvasGroup = browserGO.GetComponent<CanvasGroup>();
        }

        if (isBrowserOpen)
        {
            HideBrowserCanvas();
            return;
        }

        ShowBrowserCanvas();
        FileBrowser.SetFilters(true, filter);
        FileBrowser.ShowLoadDialog(
            paths => { onConfirm(paths); HideBrowserCanvas(); },
            () => HideBrowserCanvas(),
            FileBrowser.PickMode.FilesAndFolders,
            true,
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments),
            null, title, "Seleccionar");
    }

    private void ShowBrowserCanvas()
    {
        isBrowserOpen = true;
        if (fileBrowserCanvasGroup == null) return;
        fileBrowserCanvasGroup.alpha          = 1f;
        fileBrowserCanvasGroup.blocksRaycasts = true;
        fileBrowserCanvasGroup.interactable   = true;
    }

    private void HideBrowserCanvas()
    {
        isBrowserOpen = false;
        if (fileBrowserCanvasGroup == null) return;
        fileBrowserCanvasGroup.alpha          = 0f;
        fileBrowserCanvasGroup.blocksRaycasts = false;
        fileBrowserCanvasGroup.interactable   = false;
    }

    private void RefreshAudioPathsText()
    {
        if (audioPathsText == null) return;
        if (audioPaths == null || audioPaths.Count == 0)
        {
            audioPathsText.text = "No hay archivos seleccionados.";
            return;
        }
        audioPathsText.text = $"{audioPaths.Count} archivo(s) seleccionado(s):\n";
        foreach (string p in audioPaths)
            audioPathsText.text += $"• {Path.GetFileName(p)}\n";
    }

    private void RefreshElementPathsText()
    {
        if (elementPathsText == null) return;
        if (elementPaths == null || elementPaths.Count == 0)
        {
            elementPathsText.text = "No hay elementos seleccionados.";
            return;
        }
        elementPathsText.text = $"{elementPaths.Count} elemento(s) seleccionado(s):\n";
        foreach (string p in elementPaths)
            elementPathsText.text += $"• {Path.GetFileName(p)}\n";
    }

    private void UpdateSectionsVisibility()
    {
        if (targetEnvironmentDropdown == null) return;
        int v = targetEnvironmentDropdown.value;
        bool isSala   = v == 1;
        bool isMuseum = v == 2;

        if (salaOnlySection   != null) salaOnlySection.SetActive(isSala);
        if (museumOnlySection != null) museumOnlySection.SetActive(isMuseum);
    }

    #endregion

    #region Directions

    private void OnAddDirectionClicked()
    {
        if (newDirectionInput == null) return;
        string dir = newDirectionInput.text.Trim();
        if (string.IsNullOrEmpty(dir) || selectedDirections.Contains(dir)) return;

        selectedDirections.Add(dir);
        AddDirectionRow(dir);
        newDirectionInput.text = "";
    }

    private void AddDirectionRow(string dirName)
    {
        if (directionListContent == null || directionRowPrefab == null) return;

        GameObject row = Instantiate(directionRowPrefab, directionListContent);
        TextMeshProUGUI label = row.GetComponentInChildren<TextMeshProUGUI>();
        Button deleteBtn      = row.GetComponentInChildren<Button>();

        if (label != null) label.text = dirName;

        string captured = dirName;
        if (deleteBtn != null)
            deleteBtn.onClick.AddListener(() =>
            {
                selectedDirections.Remove(captured);
                Destroy(row);
            });
    }

    private void OnAddCategoryClicked()
    {
        if (newCategoryInput == null) return;
        string cat = newCategoryInput.text.Trim();
        if (string.IsNullOrEmpty(cat) || categories.Contains(cat)) return;

        categories.Add(cat);
        AddCategoryRow(cat);
        newCategoryInput.text = "";
    }

    private void AddCategoryRow(string catName)
    {
        if (categoryListContent == null || categoryRowPrefab == null) return;

        GameObject row = Instantiate(categoryRowPrefab, categoryListContent);
        TextMeshProUGUI label = row.GetComponentInChildren<TextMeshProUGUI>();
        Button deleteBtn      = row.GetComponentInChildren<Button>();

        if (label != null) label.text = catName;

        string captured = catName;
        if (deleteBtn != null)
            deleteBtn.onClick.AddListener(() =>
            {
                categories.Remove(captured);
                Destroy(row);
            });
    }

    #endregion

    #region Persistence

    private void LoadParameters()
    {
        audioPaths         = new List<string>();
        elementPaths       = new List<string>();
        selectedDirections = new List<string>();
        categories         = new List<string>();
        RefreshAudioPathsText();
        RefreshElementPathsText();

        if (!File.Exists(parametersPath)) return;

        try
        {
            string json = File.ReadAllText(parametersPath);
            LauncherSessionConfig p = JsonUtility.FromJson<LauncherSessionConfig>(json);

            if (sessionNameInput    != null) sessionNameInput.text    = p.sessionName;
            if (userIdInput         != null) userIdInput.text         = p.userId.ToString();
            if (minRoomsInput       != null) minRoomsInput.text       = p.minRooms.ToString();
            if (maxRoomsInput       != null) maxRoomsInput.text       = p.maxRooms.ToString();
            if (configLevelDropdown != null) configLevelDropdown.value = Mathf.Clamp(p.configLevel - 1, 0, 5);
            if (baseVolumeInput     != null) baseVolumeInput.text     = p.emitterBaseVolume.ToString("F2");
            if (minDistanceInput    != null) minDistanceInput.text    = p.emitterMinDistance.ToString("F1");
            if (maxDistanceInput    != null) maxDistanceInput.text    = p.emitterMaxDistance.ToString("F1");
            if (roomFilterToggle    != null) roomFilterToggle.isOn    = p.hasRoomFilter;

            // Online
            if (onlineToggle  != null) onlineToggle.isOn   = p.isOnlineSession;
            if (serverIpInput != null) serverIpInput.text  = p.serverIpAddress ?? "";
            UpdateIPRowVisibility();

            // Voz por proximidad
            if (proximityVoiceToggle != null) proximityVoiceToggle.isOn = p.proximityVoice;

            audioPaths   = p.audioPaths   ?? new List<string>();
            elementPaths = p.elementPaths ?? new List<string>();
            RefreshAudioPathsText();
            RefreshElementPathsText();

            // Restaurar visibilidad de secciones según el valor cargado
            UpdateSectionsVisibility();

            foreach (string dir in p.selectedDirections ?? new List<string>())
            {
                selectedDirections.Add(dir);
                AddDirectionRow(dir);
            }

            foreach (string cat in p.categories ?? new List<string>())
            {
                categories.Add(cat);
                AddCategoryRow(cat);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[VorticesAudioParameters] Error cargando parámetros: {e.Message}");
        }
    }

    public void SaveParameters()
    {
        LauncherSessionConfig p = new LauncherSessionConfig();

        // 0 = solo audio, 1 = Sala, 2 = Museum
        p.targetEnvironment = targetEnvironmentDropdown != null
            ? targetEnvironmentDropdown.value switch
            {
                1 => "Sala",
                2 => "Museum",
                _ => ""
            }
            : "";

        p.sessionName = sessionNameInput?.text ?? "";
        int.TryParse(userIdInput?.text,   out p.userId);
        int.TryParse(minRoomsInput?.text, out p.minRooms);
        int.TryParse(maxRoomsInput?.text, out p.maxRooms);
        p.configLevel = configLevelDropdown != null ? configLevelDropdown.value + 1 : 4;

        float.TryParse(baseVolumeInput?.text,  out p.emitterBaseVolume);
        float.TryParse(minDistanceInput?.text, out p.emitterMinDistance);
        float.TryParse(maxDistanceInput?.text, out p.emitterMaxDistance);
        p.emitterBaseVolume = Mathf.Clamp(p.emitterBaseVolume, 0f, 1f);
        if (p.emitterBaseVolume <= 0f) p.emitterBaseVolume = 1f;
        if (p.emitterMaxDistance <= p.emitterMinDistance)
            p.emitterMaxDistance = p.emitterMinDistance + 1f;
        p.emitterMinConfigLevel = 1; // nivel mínimo = 1 para que funcione con todos los niveles

        p.hasRoomFilter = roomFilterToggle != null && roomFilterToggle.isOn;
        p.roomFilterAll = true;
        p.roomFilterIds = new List<int>();

        // Online
        p.isOnlineSession = onlineToggle != null && onlineToggle.isOn;
        p.serverIpAddress = (p.isOnlineSession && serverIpInput != null)
            ? serverIpInput.text.Trim()
            : "";

        // Voz por proximidad
        p.proximityVoice = proximityVoiceToggle != null && proximityVoiceToggle.isOn;

        // (fix añadido) JOIN = online sin ningún recurso (ni audio ni elementos)
        bool isMuseum   = p.targetEnvironment == "Museum" || p.targetEnvironment == "Circular";
        bool isJoinMode = p.isOnlineSession && audioPaths.Count == 0 && elementPaths.Count == 0;

        if (isJoinMode)
        {
            Debug.Log("[VorticesAudioParameters] Modo JOIN detectado (online + sin archivos). Participant se unirá a sesión existente.");
            p.audioPaths   = new List<string>();
            p.elementPaths = new List<string>();
        }
        else if (p.isOnlineSession && !string.IsNullOrEmpty(p.serverIpAddress))
        {
            // (fix añadido) Servir SOLO audio por HTTP; los elementos Museum se tratan aparte
            if (audioPaths.Count > 0)
            {
                p.audioPaths = AudioHttpServer.Start(new List<string>(audioPaths), p.serverIpAddress);
                Debug.Log($"[VorticesAudioParameters] HTTP activo. Audio: {string.Join(", ", p.audioPaths)}");
            }
            else
            {
                AudioHttpServer.Stop();
                p.audioPaths = new List<string>();
            }

            // (fix añadido) Museum/Circular online: elementPaths son .txt con URL adentro → extraer URL
            if (isMuseum && elementPaths.Count > 0)
            {
                var extractedUrls = new List<string>();
                foreach (string txtPath in elementPaths)
                {
                    if (File.Exists(txtPath))
                    {
                        string url = File.ReadAllText(txtPath).Trim();
                        if (!string.IsNullOrEmpty(url))
                            extractedUrls.Add(url);
                        else
                            Debug.LogWarning($"[VorticesAudioParameters] .txt vacío: {txtPath}");
                    }
                    else
                        Debug.LogWarning($"[VorticesAudioParameters] .txt no encontrado: {txtPath}");
                }
                p.elementPaths = extractedUrls;
                Debug.Log($"[VorticesAudioParameters] URLs extraídas de .txt: {string.Join(", ", p.elementPaths)}");
            }
            else
            {
                p.elementPaths = new List<string>(elementPaths);
            }
        }
        else
        {
            // Offline: rutas locales directas (RenderController las convierte a file://)
            AudioHttpServer.Stop();
            p.audioPaths   = new List<string>(audioPaths);
            p.elementPaths = new List<string>(elementPaths);
        }

        p.selectedDirections = new List<string>(selectedDirections);
        p.categories         = new List<string>(categories);

        string buildFolder = Path.GetDirectoryName(parametersPath);
        if (!Directory.Exists(buildFolder))
            Directory.CreateDirectory(buildFolder);

        File.WriteAllText(parametersPath, JsonUtility.ToJson(p, true));
        Debug.Log($"[VorticesAudioParameters] parameters.json guardado en {parametersPath}" + (isJoinMode ? " (JOIN mode)" : ""));
        ShowFeedback(LocalizationController.instance.FetchString("baseStrings", "feedback_saved"), new Color(0.2f, 0.8f, 0.2f));
    }

    // Detener servidor HTTP al cerrar el panel (o la app)
    private void OnDestroy()
    {
        // Detener el servidor HTTP al cerrar el panel (o la app)
        AudioHttpServer.Stop();
    }

    public void ClearParameters()
    {
        // Detener servidor HTTP si estaba activo
        AudioHttpServer.Stop();

        // Borrar archivo
        if (!string.IsNullOrEmpty(parametersPath) && File.Exists(parametersPath))
        {
            File.Delete(parametersPath);
            Debug.Log("[VorticesAudioParameters] parameters.json eliminado.");
        }

        // Resetear UI
        if (targetEnvironmentDropdown != null) targetEnvironmentDropdown.value = 0;
        if (sessionNameInput         != null) sessionNameInput.text            = "";
        if (userIdInput              != null) userIdInput.text                 = "";
        if (minRoomsInput            != null) minRoomsInput.text               = "";
        if (maxRoomsInput            != null) maxRoomsInput.text               = "";
        if (configLevelDropdown      != null) configLevelDropdown.value        = 3;
        if (baseVolumeInput          != null) baseVolumeInput.text             = "";
        if (minDistanceInput         != null) minDistanceInput.text            = "";
        if (maxDistanceInput         != null) maxDistanceInput.text            = "";
        if (roomFilterToggle         != null) roomFilterToggle.isOn            = false;
        if (onlineToggle             != null) onlineToggle.isOn                = false;
        if (serverIpInput            != null) serverIpInput.text               = "";
        if (proximityVoiceToggle     != null) proximityVoiceToggle.isOn        = false;
        UpdateIPRowVisibility();

        audioPaths.Clear();
        elementPaths.Clear();
        categories.Clear();
        RefreshAudioPathsText();
        RefreshElementPathsText();

        // Limpiar lista de direcciones
        selectedDirections.Clear();
        if (directionListContent != null)
            foreach (Transform child in directionListContent)
                Destroy(child.gameObject);

        // Limpiar lista de categorías
        categories.Clear();
        if (categoryListContent != null)
            foreach (Transform child in categoryListContent)
                Destroy(child.gameObject);

        ShowFeedback(LocalizationController.instance.FetchString("baseStrings", "feedback_cleared"), new Color(0.9f, 0.3f, 0.3f));
    }

    #endregion

    #region Feedback

    private void ShowFeedback(string msg, Color color)
    {
        if (feedbackText == null) return;
        if (_feedbackCoroutine != null) StopCoroutine(_feedbackCoroutine);
        _feedbackCoroutine = StartCoroutine(FeedbackRoutine(msg, color));
    }

    private IEnumerator FeedbackRoutine(string msg, Color color)
    {
        feedbackText.text  = msg;
        feedbackText.color = color;
        feedbackText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        feedbackText.gameObject.SetActive(false);
    }

    #endregion
}

// ── Estructura del parameters.json (compartida con LauncherBridge en VORTICES-2) ──

[Serializable]
public class LauncherSessionConfig
{
    // "Sala" = auto-launch directo, "" = solo pre-carga audio
    public string targetEnvironment     = "";
    public string sessionName           = "";
    public int    userId                = 0;
    public int    minRooms              = 1;
    public int    maxRooms              = 10;
    public List<string> audioPaths      = new List<string>();
    public List<string> elementPaths    = new List<string>();
    public List<string> categories      = new List<string>();
    public int    configLevel           = 4;
    public bool   hasAcousticOverride   = false;
    public float  emitterBaseVolume     = 1f;
    public int    emitterMinConfigLevel = 1;
    public float  emitterMinDistance    = 1f;
    public float  emitterMaxDistance    = 12f;
    public bool   hasRoomFilter         = false;
    public bool   roomFilterAll         = true;
    public List<int>    roomFilterIds       = new List<int>();
    public List<string> selectedDirections  = new List<string>();
    // Online
    public bool   isOnlineSession       = false;
    public string serverIpAddress       = "";

    // Voz por proximidad: true = canal posicional Vivox (volumen según distancia), false = canal global
    public bool proximityVoice          = false;
}
