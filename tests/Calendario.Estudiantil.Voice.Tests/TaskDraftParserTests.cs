using Calendario_Estudiantil.Models;
using Calendario_Estudiantil.Services.Voice;

using Xunit;

namespace Calendario_Estudiantil.Voice.Tests;

/// <summary>
/// Parser de la respuesta de Gemini Vision para borradores de tarea.
/// El modelo suele responder JSON puro o envuelto en fences de markdown.
/// </summary>
public class TaskDraftParserTests
{
    private const string FullJson = """
        {
          "title": "TP 1 - Límites",
          "subject_name": "Análisis Matemático",
          "due_date": "2026-12-01T18:00:00",
          "description": "• Resolver ejercicios 1 a 10\n• Justificar cada paso\n• Entregar en hoja aparte",
          "uncertain": false
        }
        """;

    [Fact]
    public void PlainJson_ParsesAllFields()
    {
        var draft = TaskDraftParser.Parse(FullJson);

        Assert.NotNull(draft);
        Assert.Equal("TP 1 - Límites", draft!.Title);
        Assert.Equal("Análisis Matemático", draft.SubjectName);
        Assert.Equal(new DateTime(2026, 12, 1, 18, 0, 0), draft.DueDate);
        Assert.Contains("ejercicios 1 a 10", draft.Description);
        Assert.False(draft.Uncertain);
    }

    [Fact]
    public void JsonFences_Parses()
    {
        var wrapped = $"Aquí está lo que leí:\n```json\n{FullJson}\n```\nSaludos.";

        var draft = TaskDraftParser.Parse(wrapped);

        Assert.NotNull(draft);
        Assert.Equal("TP 1 - Límites", draft!.Title);
        Assert.Equal("Análisis Matemático", draft.SubjectName);
    }

    [Fact]
    public void MissingDueDate_ParsesWithNullDate()
    {
        var json = """{"title": "Leer capítulo 3", "subject_name": "", "due_date": null, "description": "", "uncertain": false}""";

        var draft = TaskDraftParser.Parse(json);

        Assert.NotNull(draft);
        Assert.Null(draft!.DueDate);
        Assert.Equal("Leer capítulo 3", draft.Title);
    }

    [Fact]
    public void InvalidDueDate_ParsesWithNullDate()
    {
        var json = """{"title": "X", "due_date": "la semana que viene", "description": "contenido", "uncertain": false}""";

        var draft = TaskDraftParser.Parse(json);

        Assert.NotNull(draft);
        Assert.Null(draft!.DueDate);
    }

    [Fact]
    public void EmptyTitleAndDescription_ReturnsNull()
    {
        var json = """{"title": "", "subject_name": "Materia", "due_date": null, "description": "", "uncertain": true}""";

        Assert.Null(TaskDraftParser.Parse(json));
    }

    [Fact]
    public void NoJsonAtAll_ReturnsNull()
    {
        Assert.Null(TaskDraftParser.Parse("No puedo leer nada en esta imagen."));
    }

    [Fact]
    public void UncertainFlag_IsPreserved()
    {
        var json = """{"title": "Algo", "subject_name": "", "due_date": null, "description": "texto borroso", "uncertain": true}""";

        var draft = TaskDraftParser.Parse(json);

        Assert.NotNull(draft);
        Assert.True(draft!.Uncertain);
    }
}
