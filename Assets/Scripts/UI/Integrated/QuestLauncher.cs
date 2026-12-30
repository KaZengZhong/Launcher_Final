using System.Collections;
using System.Diagnostics;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Descarga la APK desde Google Cloud Storage, la instala en el Quest via ADB,
/// empuja session.json y parameters.json, y lanza la app.
/// Agregá este componente al mismo GameObject que Experience.cs.
/// </summary>
public class QuestLauncher : MonoBehaviour
{
    [Header("APK")]
    [SerializeField] private string apkUrl      = "https://storage.googleapis.com/motionsvr-apk/motions-android.apk";
    [SerializeField] private string packageName = "com.DefaultCompany.VORTICES2main";
    [SerializeField] private int    experienceId = 4;

    [Header("UI")]
    [SerializeField] private ProgressBar progressBar;
    [SerializeField] private GameObject  launchChoicePanel;

    // Ruta local donde se guarda la APK descargada
    private string ApkLocalPath => Path.Combine(Application.persistentDataPath, "quest_app.apk");

    // Ruta de los archivos de config en el Quest
    private string QuestFilesPath => $"/sdcard/Android/data/{packageName}/files/";

    // Ruta del archivo de config combinado en el PC (escrito por SessionConfiguration)
    private string ConfigJsonPath => Path.Combine(Application.streamingAssetsPath, experienceId.ToString(), "build", "config.json");

    private bool _running = false;
    private TextMeshProUGUI _choiceTitleTMP;

    private void OnEnable()  => LocalizationController.OnLanguageChange += UpdateChoiceTitle;
    private void OnDisable() => LocalizationController.OnLanguageChange -= UpdateChoiceTitle;
    private void UpdateChoiceTitle() { if (_choiceTitleTMP != null) _choiceTitleTMP.text = L("quest_launch_choice"); }

    private void Start()
    {
        if (launchChoicePanel != null)
        {
            var rt = launchChoicePanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var panelImg = launchChoicePanel.GetComponent<Image>();
            if (panelImg != null)
                panelImg.color = new Color(0f, 0f, 0f, 0.95f);

            float groupBottomOffset = 270f; // subir este valor mueve todo el grupo hacia arriba

            var hlg = launchChoicePanel.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.childAlignment         = TextAnchor.LowerCenter;
                hlg.padding                = new RectOffset(20, 20, 0, (int)groupBottomOffset);
                hlg.spacing                = 20;
                hlg.childControlWidth      = true;
                hlg.childControlHeight     = true;
                hlg.childForceExpandWidth  = false;
                hlg.childForceExpandHeight = false;
            }

            // Agrandar botones PC y Quest existentes
            foreach (Transform child in launchChoicePanel.transform)
            {
                if (child.gameObject.name == "Close Button") continue;
                var le = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                le.ignoreLayout    = false;
                le.preferredWidth  = 300;
                le.preferredHeight = 120;
            }

            // Título "Where to launch?"
            var titleGO = new GameObject("Choice Title", typeof(RectTransform));
            titleGO.transform.SetParent(launchChoicePanel.transform, false);
            titleGO.transform.SetAsFirstSibling();
            var titleRT             = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin       = new Vector2(0f, 0f);
            titleRT.anchorMax       = new Vector2(1f, 0f);
            titleRT.pivot           = new Vector2(0.5f, 0f);
            titleRT.anchoredPosition = new Vector2(0f, groupBottomOffset + 130f);
            titleRT.sizeDelta       = new Vector2(0f, 50f);
            var titleLE             = titleGO.AddComponent<LayoutElement>();
            titleLE.ignoreLayout    = true;
            var titleTMP            = titleGO.AddComponent<TextMeshProUGUI>();
            titleTMP.text           = L("quest_launch_choice");
            _choiceTitleTMP         = titleTMP;
            titleTMP.alignment      = TextAlignmentOptions.Center;
            titleTMP.fontSize       = 32;
            titleTMP.color          = Color.white;
            var refTMP = GetComponentInChildren<TextMeshProUGUI>(true);
            if (refTMP != null) titleTMP.font = refTMP.font;

            // Botón X para cerrar
            var closeGO = new GameObject("Close Button", typeof(RectTransform));
            closeGO.transform.SetParent(launchChoicePanel.transform, false);
            var closeRT  = closeGO.GetComponent<RectTransform>();
            closeRT.anchorMin        = new Vector2(1f, 1f);
            closeRT.anchorMax        = new Vector2(1f, 1f);
            closeRT.pivot            = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-10f, -10f);
            closeRT.sizeDelta        = new Vector2(50f, 50f);
            var closeImg   = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.25f, 0.25f, 0.25f, 1f);
            var closeBtn   = closeGO.AddComponent<Button>();
            closeBtn.onClick.AddListener(() => launchChoicePanel.SetActive(false));
            var closeLE         = closeGO.AddComponent<LayoutElement>();
            closeLE.ignoreLayout = true;
            var txtGO = new GameObject("Text", typeof(RectTransform));
            txtGO.transform.SetParent(closeGO.transform, false);
            var txtRT      = txtGO.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero;
            txtRT.offsetMax = Vector2.zero;
            var tmp        = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text       = "X";
            tmp.alignment  = TextAlignmentOptions.Center;
            tmp.fontSize   = 24;
            tmp.color      = Color.white;

            if (launchChoicePanel.GetComponent<Canvas>() == null)
            {
                var c = launchChoicePanel.AddComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder    = 10;
                launchChoicePanel.AddComponent<GraphicRaycaster>();
            }
        }
    }

    public void ShowLaunchChoice()
    {
        if (launchChoicePanel != null)
            launchChoicePanel.SetActive(!launchChoicePanel.activeSelf);
    }

    public void OnLaunchPCClicked()
    {
        if (launchChoicePanel != null) launchChoicePanel.SetActive(false);
        GetComponent<Experience>()?.LaunchExperience();
    }

    public void OnLaunchQuestClicked()
    {
        if (launchChoicePanel != null) launchChoicePanel.SetActive(false);
        GetComponent<Experience>()?.CloseCurrentMenu();
        UnityEngine.Debug.Log("[QuestLauncher] OnLaunchQuestClicked");
        StartCoroutine(LaunchOnQuest());
    }

    private IEnumerator LaunchOnQuest()
    {
        if (_running) yield break;
        _running = true;

        // 1. Verificar ADB
        string adbPath = null;
        try { adbPath = FindAdb(); } catch (System.Exception ex) { UnityEngine.Debug.LogError("[QuestLauncher] FindAdb: " + ex.Message); }

        if (adbPath == null)
        {
            ShowError(L("quest_error_adb"));
            _running = false;
            yield break;
        }

        // 2. Verificar Quest conectado
        string devices = RunAdb(adbPath, "devices");
        if (!devices.Contains("\tdevice"))
        {
            ShowError(L("quest_error_device"));
            _running = false;
            yield break;
        }

        // 3. Descargar APK si no está en caché
        if (File.Exists(ApkLocalPath))
        {
            SetStatus(L("quest_apk_cached"));
            yield return null;
        }
        else
        {
            SetStatus(L("quest_downloading"));
            yield return StartCoroutine(DownloadApk());
            if (!File.Exists(ApkLocalPath))
            {
                ShowError(L("quest_error_download"));
                _running = false;
                yield break;
            }
        }

        // 4. Instalar APK
        SetStatus(L("quest_installing"));
        yield return null;
        string installResult = RunAdb(adbPath, $"install -r \"{ApkLocalPath}\"");
        if (!installResult.Contains("Success"))
        {
            ShowError(L("quest_error_install") + installResult);
            _running = false;
            yield break;
        }

        // 5. Empujar config.json
        SetStatus(L("quest_pushing_config"));
        yield return null;
        RunAdb(adbPath, $"shell mkdir -p {QuestFilesPath}");
        if (File.Exists(ConfigJsonPath))
            RunAdb(adbPath, $"push \"{ConfigJsonPath}\" {QuestFilesPath}config.json");

        // 6. Lanzar la app
        SetStatus(L("quest_launching"));
        yield return null;
        RunAdb(adbPath, $"shell am start -n {packageName}/com.unity3d.player.UnityPlayerActivity");

        SetStatus(L("quest_launched"));
        _running = false;
    }

    private IEnumerator DownloadApk()
    {
        UnityWebRequest www = UnityWebRequest.Get(apkUrl);
        var handler = new DownloadHandlerFile(ApkLocalPath);
        www.downloadHandler = handler;
        www.SendWebRequest();

        while (!www.isDone)
        {
            progressBar?.UpdateFill(www.downloadProgress);
            SetStatus($"{L("quest_downloading")} {(int)(www.downloadProgress * 100)}%");
            yield return null;
        }

        progressBar?.UpdateFill(1f);

        if (www.result != UnityWebRequest.Result.Success)
        {
            UnityEngine.Debug.LogError("[QuestLauncher] Error descargando APK: " + www.error);
            if (File.Exists(ApkLocalPath)) File.Delete(ApkLocalPath);
        }
    }

    private string RunAdb(string adbPath, string args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName               = adbPath,
                Arguments              = args,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            };
            var p = Process.Start(psi);
            string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit();
            return output;
        }
        catch (System.Exception e)
        {
            return "Error: " + e.Message;
        }
    }

    private string FindAdb()
    {
        // Buscar en Meta Quest Developer Hub
        string[] candidatos = {
            @"C:\Program Files\Meta Quest Developer Hub\resources\bin\adb.exe",
            @"C:\Program Files (x86)\Meta Quest Developer Hub\resources\bin\adb.exe",
            Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                         @"Programs\Meta Quest Developer Hub\resources\bin\adb.exe"),
        };

        foreach (string path in candidatos)
            if (File.Exists(path)) return path;

        // Buscar en PATH
        try
        {
            var p = Process.Start(new ProcessStartInfo
            {
                FileName               = "adb",
                Arguments              = "version",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });
            p.WaitForExit();
            if (p.ExitCode == 0) return "adb";
        }
        catch { }

        return null;
    }

    private void SetStatus(string msg) => Log(msg);

    private string L(string key)
    {
        try { return LocalizationController.instance.FetchString("baseStrings", key); } catch { return key; }
    }

    private void ShowError(string msg)
    {
        UnityEngine.Debug.LogError("[QuestLauncher] " + msg);
        try { ErrorController.instance.ShowError(msg, 6); } catch { }
        try { File.AppendAllText(Path.Combine(Application.persistentDataPath, "quest_launcher.log"), System.DateTime.Now + " ERROR: " + msg + "\n"); } catch { }
    }

    private void Log(string msg)
    {
        try
        {
            if (progressBar != null)
            {
                // Activar Progress Bar y su padre (Download Info) si están inactivos
                var parent = progressBar.transform.parent;
                if (parent != null) parent.gameObject.SetActive(true);
                progressBar.gameObject.SetActive(true);
                progressBar.SetStatus(msg);
            }
        }
        catch { }
        UnityEngine.Debug.Log("[QuestLauncher] " + msg);
        try { File.AppendAllText(Path.Combine(Application.persistentDataPath, "quest_launcher.log"), System.DateTime.Now + " " + msg + "\n"); } catch { }
    }
}
