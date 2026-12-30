using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

public class ParametersConfiguration : ConfigurationMenu
{
    [Header("Laberinto")]
    [SerializeField] private TMP_InputField gridSizeInput;
    [SerializeField] private TMP_InputField maxTotemsInput;
    [SerializeField] private TMP_InputField totensRequeridosInput;
    [SerializeField] private TMP_Dropdown   skinDropdown;
    [SerializeField] private TMP_Dropdown   rotationModeDropdown;
    [SerializeField] private TMP_Dropdown   movementModeDropdown;

    private const string DefaultGridSize = "12";
    private const int    MinGridSize     = 4;

    private static readonly string[] SkinNames          = { "Madera", "Castillo", "Simple", "Artistico", "Bosque", "Verde", "Infierno", "Cueva" };
    private static readonly string[] RotationModeNames  = { "Joystick", "Head" };
    private static readonly string[] MovementModeNames  = { "Joystick", "Teleport", "Walk" };

    private string parametersPath;

    #region Initialize
    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;
        parametersPath = Application.streamingAssetsPath + "/" + experienceId + "/build/parameters.json";
        SetPlaceholders();
        if (rotationModeDropdown != null)
            rotationModeDropdown.AddOptions(new List<string>(RotationModeNames));
        if (movementModeDropdown != null)
            movementModeDropdown.AddOptions(new List<string>(MovementModeNames));
        LoadParameters();
        gridSizeInput.onEndEdit.AddListener(_ => UpdateMaxTotemsHint());
        RefreshConfigurationMenu();
        initialized = true;
    }
    #endregion

    #region Hints
    private void SetPlaceholders()
    {
        SetPlaceholder(gridSizeInput, DefaultGridSize + " (mín " + MinGridSize + ")");
        SetPlaceholder(totensRequeridosInput, "vacío = 1, 0 = siempre abierta");
        UpdateMaxTotemsHint();
    }

    private void UpdateMaxTotemsHint()
    {
        int s;
        if (!int.TryParse(gridSizeInput.text, out s)) int.TryParse(DefaultGridSize, out s);
        int estimated = Mathf.Max(0, s * s / 4);
        SetPlaceholder(maxTotemsInput, "vacío = todos (est. " + estimated + "), 0 = ninguno");
    }

    private void SetPlaceholder(TMP_InputField field, string text)
    {
        TMP_Text ph = field.placeholder as TMP_Text;
        if (ph != null) ph.text = text;
    }
    #endregion

    #region Persistence
    private void LoadParameters()
    {
        if (!File.Exists(parametersPath))
        {
            gridSizeInput.text  = "";
            maxTotemsInput.text = "";
            UpdateMaxTotemsHint();
            return;
        }

        try
        {
            string json = File.ReadAllText(parametersPath);
            MazeParameters p = JsonUtility.FromJson<MazeParameters>(json);
            gridSizeInput.text  = p.gridWidth > 0 ? p.gridWidth.ToString() : "";
            maxTotemsInput.text = p.maxTotems >= 0 ? p.maxTotems.ToString() : "";
            if (skinDropdown != null)
            {
                int idx = System.Array.IndexOf(SkinNames, p.skinName);
                skinDropdown.value = idx >= 0 ? idx : 0;
            }
            if (rotationModeDropdown != null)
                rotationModeDropdown.value = Mathf.Clamp(p.rotationMode, 0, RotationModeNames.Length - 1);
            if (movementModeDropdown != null)
                movementModeDropdown.value = Mathf.Clamp(p.movementMode, 0, MovementModeNames.Length - 1);
            if (totensRequeridosInput != null)
                totensRequeridosInput.text = p.totensRequeridos >= 0 ? p.totensRequeridos.ToString() : "";
        }
        catch { }
        UpdateMaxTotemsHint();
    }

    public void SaveParameters()
    {
        MazeParameters p = new MazeParameters();
        int.TryParse(gridSizeInput.text, out p.gridWidth);
        p.gridHeight = p.gridWidth;
        if (!int.TryParse(maxTotemsInput.text, out p.maxTotems))
            p.maxTotems = -1; // vacío = todos

        if (p.gridWidth > 0 && p.gridWidth < MinGridSize) p.gridWidth = p.gridHeight = MinGridSize;

        p.skinName     = skinDropdown         != null ? SkinNames[skinDropdown.value]                 : "Dungeon";
        p.rotationMode = rotationModeDropdown  != null ? rotationModeDropdown.value                   : 0;
        p.movementMode = movementModeDropdown  != null ? movementModeDropdown.value                   : 0;
        if (!int.TryParse(totensRequeridosInput != null ? totensRequeridosInput.text : "", out p.totensRequeridos))
            p.totensRequeridos = -1; // vacío = usar valor del Inspector

        string buildFolder = Path.GetDirectoryName(parametersPath);
        if (!Directory.Exists(buildFolder))
            Directory.CreateDirectory(buildFolder);

        File.WriteAllText(parametersPath, JsonUtility.ToJson(p));
    }

    [System.Serializable]
    private class MazeParameters
    {
        public int    gridWidth;
        public int    gridHeight;
        public int    maxTotems;
        public int    totensRequeridos = -1;
        public string skinName         = "Dungeon";
        public int    rotationMode     = 0;
        public int    movementMode     = 0;
    }
    #endregion
}
