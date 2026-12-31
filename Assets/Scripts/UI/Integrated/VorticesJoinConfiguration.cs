using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VorticesJoinConfiguration : ConfigurationMenu
{
    [Header("Campos de unión")]
    [SerializeField] private TMP_InputField  sessionNameInput;
    [SerializeField] private TMP_InputField  userIdInput;
    [SerializeField] private TMP_InputField  serverIpInput;
    [SerializeField] private Toggle          proximityVoiceToggle;

    [Header("Feedback")]
    [SerializeField] private TextMeshProUGUI feedbackText;

    private string parametersPath;
    private Coroutine _feedbackCoroutine;

    #region Initialize

    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;
        parametersPath = Application.streamingAssetsPath + "/" + experienceId + "/build/parameters.json";
        LoadParameters();
        initialized = true;
    }

    private void LoadParameters()
    {
        if (!File.Exists(parametersPath)) return;
        try
        {
            string json = File.ReadAllText(parametersPath);
            LauncherSessionConfig p = JsonUtility.FromJson<LauncherSessionConfig>(json);
            if (sessionNameInput     != null) sessionNameInput.text     = p.sessionName;
            if (userIdInput          != null) userIdInput.text          = p.userId.ToString();
            if (serverIpInput        != null) serverIpInput.text        = p.serverIpAddress ?? "";
            if (proximityVoiceToggle != null) proximityVoiceToggle.isOn = p.proximityVoice;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[VorticesJoinConfig] Error cargando parámetros: {e.Message}");
        }
    }

    #endregion

    #region Save

    public void SaveParameters()
    {
        string sName  = sessionNameInput?.text?.Trim() ?? "";
        string userId = userIdInput?.text?.Trim()     ?? "";
        string ip     = serverIpInput?.text?.Trim()   ?? "";

        if (string.IsNullOrEmpty(sName) || string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(ip))
        {
            ShowFeedback(LocalizationController.instance.FetchString("baseStrings", "feedback_missing_fields"), new Color(0.9f, 0.3f, 0.3f));
            return;
        }

        LauncherSessionConfig p = new LauncherSessionConfig();
        p.sessionName       = sName;
        int.TryParse(userId, out p.userId);
        p.serverIpAddress   = ip;
        p.isOnlineSession   = true;
        p.proximityVoice    = proximityVoiceToggle != null && proximityVoiceToggle.isOn;
        p.audioPaths        = new List<string>();
        p.elementPaths      = new List<string>();
        p.targetEnvironment = "Sala";

        string buildFolder = Path.GetDirectoryName(parametersPath);
        if (!Directory.Exists(buildFolder))
            Directory.CreateDirectory(buildFolder);

        File.WriteAllText(parametersPath, JsonUtility.ToJson(p, true));
        Debug.Log($"[VorticesJoinConfig] JOIN guardado — sesión='{p.sessionName}', ip='{p.serverIpAddress}'.");
        ShowFeedback(LocalizationController.instance.FetchString("baseStrings", "feedback_join_ready"), new Color(0.2f, 0.8f, 0.2f));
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
