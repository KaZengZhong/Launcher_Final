using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SessionConfiguration : ConfigurationMenu
{
    [Header("Sesión")]
    [SerializeField] private TMP_InputField  sessionNameInput;

    [Header("Usuario")]
    [SerializeField] private TMP_InputField  userIdInput;

    [Header("Online")]
    [SerializeField] private Toggle          onlineToggle;
    [SerializeField] private GameObject      ipRow;
    [SerializeField] private TMP_InputField  ipInput;

    [Header("Laberinto")]
    [SerializeField] private TMP_Dropdown    skinDropdown;
    [SerializeField] private Toggle          noCeilingToggle;
    [SerializeField] private TMP_InputField  gridSizeInput;
    [SerializeField] private TMP_InputField  maxTotemsInput;
    [SerializeField] private TMP_InputField  totensRequeridosInput;
    [SerializeField] private TMP_Dropdown    rotationModeDropdown;
    [SerializeField] private TMP_Dropdown    movementModeDropdown;

    [Header("Layout")]
    [SerializeField] private RectTransform   scrollContent;

    [Header("Guardar")]
    [SerializeField] private Button          saveButton;

    [Header("Alerta")]
    [SerializeField] private TMP_Text        alertText;

    // ---- constantes ----
    private static readonly string[] SkinNames         = { "Castillo", "Madera", "Granito", "Artistico", "Verde", "Transparente" };
    private static readonly string[] RotationModeNames = { "Joystick", "Head", "Snap" };
    private static readonly string[] MovementModeNames = { "Joystick", "Teleport", "Walk" };
    private const string DefaultGridSize = "10";
    private const int    MinGridSize     = 4;

    // ---- rutas ----
    private string configPath;

    // ---- ConfigurationMenu ----

    private void OnEnable()
    {
        LocalizationController.OnLanguageChange += LocalizeLabels;
        if (initialized) LocalizeLabels();
    }

    private void OnDisable()
    {
        LocalizationController.OnLanguageChange -= LocalizeLabels;
    }

    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;

        string buildFolder = Application.streamingAssetsPath + "/" + experienceId + "/build";
        if (!Directory.Exists(buildFolder)) Directory.CreateDirectory(buildFolder);
        configPath = buildFolder + "/config.json";

        if (rotationModeDropdown != null)
        {
            rotationModeDropdown.ClearOptions();
            rotationModeDropdown.AddOptions(new List<string>(RotationModeNames));
        }
        if (movementModeDropdown != null)
        {
            movementModeDropdown.ClearOptions();
            movementModeDropdown.AddOptions(new List<string>(MovementModeNames));
        }

        LoadConfig();
        SetPlaceholders();
        FixPlaceholderStyle();
        LocalizeLabels();

        if (saveButton != null) saveButton.onClick.AddListener(Save);
        onlineToggle.onValueChanged.AddListener(_ => UpdateIPRowVisibility());
        gridSizeInput.onEndEdit.AddListener(_ => UpdateMaxTotemsHint());
        UpdateIPRowVisibility();

        initialized = true;
        StartCoroutine(RefreshLayout());
    }

    // ---- Online / IP ----

    private void UpdateIPRowVisibility()
    {
        if (ipRow != null) ipRow.SetActive(onlineToggle.isOn);
    }

    // ---- Placeholders / hints ----

    private void SetPlaceholders()
    {
        SetPlaceholder(gridSizeInput, DefaultGridSize);
        SetPlaceholder(totensRequeridosInput, L("parameters_totensreq_hint"));
        UpdateMaxTotemsHint();
    }

    private void UpdateMaxTotemsHint()
    {
        int s;
        if (!int.TryParse(gridSizeInput.text, out s)) int.TryParse(DefaultGridSize, out s);
        SetPlaceholder(maxTotemsInput, L("parameters_maxtotems_hint"));
    }

    private void SetPlaceholder(TMP_InputField field, string text)
    {
        if (field == null) return;
        TMP_Text ph = field.placeholder as TMP_Text;
        if (ph != null) ph.text = text;
    }

    private void LocalizeLabels()
    {
        var rows = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Row_SessionName", "parameters_session"    },
            { "Row_UserId",      "parameters_userid"     },
            { "Row_Online",      "parameters_online"     },
            { "Row_IP",          "parameters_ip"         },
            { "Row_Skin",        "parameters_skin"       },
            { "Row_NoCeiling",   "parameters_noceiling"  },
            { "Row_GridSize",    "parameters_gridsize"   },
            { "Row_MaxTotems",          "parameters_maxtotems"      },
            { "Row_TotensRequeridos",   "parameters_totensreq"      },
            { "Row_Rotation",           "parameters_rotationmode"   },
            { "Row_Movement",    "parameters_movementmode"   },
        };

        foreach (var kv in rows)
        {
            var row = transform.Find("Session Scrollview/Viewport/Content/" + kv.Key);
            if (row == null) continue;
            var label = GetRowLabel(row);
            if (label != null)
                label.text = LocalizationController.instance.FetchString("baseStrings", kv.Value);
        }

        UpdateMaxTotemsHint();

        // Botón Guardar
        if (saveButton != null)
        {
            var txt = saveButton.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.text = LocalizationController.instance.FetchString("baseStrings", "parameters_save");
        }
    }

    private TMP_Text GetRowLabel(Transform row)
    {
        foreach (var t in row.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<TMP_InputField>() != null) continue;
            if (t.GetComponentInParent<TMP_Dropdown>() != null) continue;
            return t;
        }
        return null;
    }

    private void FixPlaceholderStyle()
    {
        foreach (var field in GetComponentsInChildren<TMP_InputField>(true))
        {
            TMP_Text ph = field.placeholder as TMP_Text;
            if (ph == null) continue;
            ph.fontStyle = FontStyles.Normal;
            ph.color = new Color(0.6f, 0.6f, 0.6f, 1f);
        }
    }

    // ---- Guardar ----

    public void Save()
    {
        string sessionName = sessionNameInput != null ? sessionNameInput.text.Trim() : "";
        if (string.IsNullOrEmpty(sessionName))
        {
            ShowAlert(L("parameters_alert_session")); return;
        }
        if (!int.TryParse(userIdInput.text.Trim(), out int userId) || userId < 0)
        {
            ShowAlert(L("parameters_alert_userid")); return;
        }

        string ip = onlineToggle.isOn && ipInput != null ? ipInput.text.Trim() : "";
        if (onlineToggle.isOn && string.IsNullOrEmpty(ip))
        {
            ShowAlert(L("parameters_alert_ip")); return;
        }

        var config = new ConfigData();
        config.sessionName     = sessionName;
        config.userId          = userId;
        config.environmentName = "Maze";
        config.isOnlineSession = onlineToggle.isOn;
        config.ipAddress       = ip;

        int.TryParse(gridSizeInput.text, out config.gridWidth);
        config.gridHeight = config.gridWidth;
        if (!int.TryParse(maxTotemsInput.text, out config.maxTotems))
            config.maxTotems = -1;
        if (!int.TryParse(totensRequeridosInput != null ? totensRequeridosInput.text : "", out config.totensRequeridos))
            config.totensRequeridos = -1;

        if (config.gridWidth < 0)  { ShowAlert(L("parameters_alert_size_negative")); return; }
        if (config.maxTotems < -1) { ShowAlert(L("parameters_alert_totems")); return; }

        if (config.gridWidth > 0 && config.gridWidth < MinGridSize) config.gridWidth = config.gridHeight = MinGridSize;
        config.skinName     = skinDropdown         != null ? SkinNames[skinDropdown.value]        : "Dungeon";
        config.noCeiling    = noCeilingToggle      != null && noCeilingToggle.isOn;
        config.rotationMode = rotationModeDropdown != null ? rotationModeDropdown.value           : 0;
        config.movementMode = movementModeDropdown != null ? movementModeDropdown.value           : 0;

        File.WriteAllText(configPath, JsonUtility.ToJson(config, true));
        ShowAlert(L("parameters_alert_saved"));
    }

    // ---- Cargar ----

    private void LoadConfig()
    {
        if (!File.Exists(configPath)) return;
        try
        {
            var data = JsonUtility.FromJson<ConfigData>(File.ReadAllText(configPath));
            if (data == null) return;
            if (sessionNameInput != null) sessionNameInput.text = data.sessionName;
            userIdInput.text  = data.userId >= 0 ? data.userId.ToString() : "";
            onlineToggle.isOn = data.isOnlineSession;
            if (ipInput != null) ipInput.text = data.ipAddress ?? "";
            if (gridSizeInput   != null) gridSizeInput.text  = data.gridWidth  > 0 ? data.gridWidth.ToString() : "";
            if (maxTotemsInput        != null) maxTotemsInput.text        = data.maxTotems        >= 0 ? data.maxTotems.ToString()        : "";
            if (totensRequeridosInput != null) totensRequeridosInput.text = data.totensRequeridos >= 0 ? data.totensRequeridos.ToString() : "";
            if (skinDropdown != null)
            {
                int idx = System.Array.IndexOf(SkinNames, data.skinName);
                skinDropdown.value = idx >= 0 ? idx : 0;
            }
            if (noCeilingToggle      != null) noCeilingToggle.isOn      = data.noCeiling;
            if (rotationModeDropdown != null) rotationModeDropdown.value = Mathf.Clamp(data.rotationMode, 0, RotationModeNames.Length - 1);
            if (movementModeDropdown != null) movementModeDropdown.value = Mathf.Clamp(data.movementMode, 0, MovementModeNames.Length - 1);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionConfiguration] Error leyendo config.json: " + e.Message);
        }
        UpdateMaxTotemsHint();
    }

    // ---- Localización ----

    private string L(string key)
    {
        try { return LocalizationController.instance.FetchString("baseStrings", key); } catch { return key; }
    }

    // ---- Alerta ----

    private void ShowAlert(string msg)
    {
        if (alertText != null) alertText.text = msg;
    }

    // ---- Clases de datos ----

    [System.Serializable]
    public class ConfigData
    {
        public string sessionName     = "";
        public int    userId          = -1;
        public string environmentName = "Maze";
        public bool   isOnlineSession = false;
        public string ipAddress       = "";
        public int    gridWidth       = 0;
        public int    gridHeight      = 0;
        public int    maxTotems          = -1;
        public int    totensRequeridos   = -1;
        public string skinName           = "Dungeon";
        public bool   noCeiling       = false;
        public int    rotationMode    = 0;
        public int    movementMode    = 0;
    }

    private System.Collections.IEnumerator RefreshLayout()
    {
        yield return null;
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (scrollContent != null)
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContent);
    }
}
