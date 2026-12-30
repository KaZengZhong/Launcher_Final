/// <summary>
/// Contrato que debe implementar todo panel de parámetros específico de una experiencia.
/// El dispatcher ParametersConfiguration llama Initialize después de instanciar el prefab,
/// y SaveParameters justo antes de lanzar el ejecutable.
/// </summary>
public interface IExperienceParameters
{
    void Initialize(int experienceId);

    /// <summary>
    /// Guarda la configuración actual a disco (parameters.json).
    /// Llamado automáticamente por Experience antes de lanzar el proceso.
    /// </summary>
    void SaveParameters();
}
