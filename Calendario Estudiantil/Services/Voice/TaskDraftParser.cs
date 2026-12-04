using System.Globalization;
using System.Text.Json;
using Calendario_Estudiantil.Models;

namespace Calendario_Estudiantil.Services.Voice;

/// <summary>
/// Extrae el borrador de tarea del texto que devolvió Gemini Vision.
/// Soporta JSON puro o enmarcado en ```json fences (comportamiento típico del modelo),
/// y tolera texto alrededor del JSON.
/// </summary>
public static class TaskDraftParser
{
    private sealed class TaskDraftDto
    {
        public string? title { get; set; }
        public string? subject_name { get; set; }
        public string? due_date { get; set; }
        public string? description { get; set; }
        public bool uncertain { get; set; }
    }

    /// <summary>
    /// Devuelve el <see cref="TaskDraft"/> contenido en la respuesta, o null si
    /// la respuesta no contiene un JSON reconocible o le faltan título y descripción.
    /// Nunca lanza: una fecha inválida se descarta (queda null), no tira el borrador.
    /// </summary>
    public static TaskDraft? Parse(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return null;

        string? json = ExtractJsonObject(responseText);
        if (json is null)
            return null;

        TaskDraftDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<TaskDraftDto>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return null;
        }

        if (dto is null)
            return null;

        string title = dto.title?.Trim() ?? string.Empty;
        string description = dto.description?.Trim() ?? string.Empty;

        // Si Gemini extrajo descripción pero no título, usamos un resumen de la descripción como título.
        if (title.Length == 0 && description.Length > 0)
        {
            title = description.Length > 40 ? description.Substring(0, 40) + "..." : description;
        }

        // Si hay título pero no descripción, usamos el título como descripción.
        if (description.Length == 0 && title.Length > 0)
        {
            description = title;
        }

        // Sin título y sin descripción no hay tarea que prellenar.
        if (title.Length == 0 && description.Length == 0)
            return null;

        return new TaskDraft(
            title,
            dto.subject_name?.Trim() ?? string.Empty,
            ParseDate(dto.due_date),
            description,
            dto.uncertain);
    }

    /// <summary>
    /// Toma el texto entre el primer '{' y el último '}' del texto. Con esto
    /// cubrimos JSON puro, fences de markdown y frases alrededor del objeto.
    /// </summary>
    private static string? ExtractJsonObject(string text)
    {
        int start = text.IndexOf('{');
        if (start < 0)
            return null;

        int end = text.LastIndexOf('}');
        if (end <= start)
            return null;

        return text[start..(end + 1)];
    }

    private static DateTime? ParseDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        string value = raw.Trim();
        string[] formats =
        {
            "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm", "yyyy-MM-dd", "dd/MM/yyyy HH:mm", "dd/MM/yyyy"
        };

        if (DateTime.TryParseExact(value, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed))
            return parsed;

        return null;
    }
}
