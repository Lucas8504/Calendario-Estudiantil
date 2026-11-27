namespace Calendario_Estudiantil.Models;

/// <summary>
/// Borrador de tarea extraído por Gemini Vision a partir de una foto
/// (pizarrón, hoja o cuaderno). La UI lo usa para prellenar el formulario;
/// nada se guarda sin que el usuario revise y confirme.
/// </summary>
public record TaskDraft(
    string Title,
    string SubjectName,
    DateTime? DueDate,
    string Description,
    bool Uncertain);
