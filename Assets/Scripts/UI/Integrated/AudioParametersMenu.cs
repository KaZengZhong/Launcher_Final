using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dispatcher: según el experienceId instancia el panel de parámetros correcto.
/// Cada experiencia registra su propio prefab en la lista del Inspector.
/// Así ninguna experiencia pisa los campos de otra.
/// </summary>
public class AudioParametersMenu : ConfigurationMenu
{
    [SerializeField] private List<ExperienceParametersEntry> registeredPanels;
    [SerializeField] private Transform panelContainer;

    private GameObject activePanel;

    public override void Initialize(int experienceId)
    {
        this.experienceId = experienceId;

        if (activePanel != null)
            Destroy(activePanel);

        ExperienceParametersEntry entry = registeredPanels?.Find(e => e.experienceId == experienceId);
        if (entry?.panelPrefab == null)
        {
            initialized = true;
            return;
        }

        Transform parent = panelContainer != null ? panelContainer : transform;
        activePanel = Instantiate(entry.panelPrefab, parent);
        activePanel.GetComponent<IExperienceParameters>()?.Initialize(experienceId);

        initialized = true;
    }

    /// <summary>
    /// Guarda los parámetros del panel activo a disco (parameters.json).
    /// Si el usuario nunca abrió el panel en esta sesión, no hace nada
    /// (se usará el archivo de la sesión anterior, si existe).
    /// </summary>
    public void SaveParameters()
    {
        if (activePanel == null) return;
        activePanel.GetComponent<IExperienceParameters>()?.SaveParameters();
    }
}

[System.Serializable]
public class ExperienceParametersEntry
{
    public int    experienceId;
    public GameObject panelPrefab;
}
