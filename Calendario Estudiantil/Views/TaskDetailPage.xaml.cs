using Calendario_Estudiantil.Models;
using Calendario_Estudiantil.Services;
using Calendario_Estudiantil.Services.Voice;
using Microsoft.Maui.Controls;

namespace Calendario_Estudiantil.Views;

/// <summary>
/// Página de detalle de una tarea: muestra toda su información (incluida la
/// descripción completa) y ofrece Editar, Completar/Pendiente y Eliminar.
/// Se abre desde TasksPage y desde el SubjectPopup.
/// </summary>
public partial class TaskDetailPage : ContentPage
{
    private readonly ITaskService _taskService;
    private readonly ISubjectService _subjectService;
    private readonly IToolRegistry _toolRegistry;
    private readonly IGeminiClient _geminiClient;

    private TaskItem Task => (TaskItem)BindingContext!;

    public TaskDetailPage(TaskItem taskItem, ITaskService taskService, ISubjectService subjectService,
                          IToolRegistry toolRegistry, IGeminiClient geminiClient)
    {
        InitializeComponent();
        _taskService = taskService;
        _subjectService = subjectService;
        _toolRegistry = toolRegistry;
        _geminiClient = geminiClient;
        BindingContext = taskItem;
        Title = taskItem.Title;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshUiAsync();
    }

    /// <summary>
    /// Al volver atrás, refresca el tab activo (Tareas o Calendario) para que
    /// la lista refleje cualquier completado/eliminado hecho en el detalle.
    /// </summary>
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        try
        {
            if (Application.Current?.MainPage is MainPage main)
                await main.RefreshCurrentTabAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TaskDetail] refresh al volver: {ex.Message}");
        }
    }

    private async Task RefreshUiAsync()
    {
        var task = Task;

        var subject = await _subjectService.GetByIdAsync(task.SubjectId);
        SubjectNameLabel.Text = $"Materia: {subject?.Name ?? "Sin materia"}";
        DueDateLabel.Text = $"📅 Vence: {task.DueDate:dd/MM/yyyy HH:mm}";
        DescriptionLabel.Text = string.IsNullOrWhiteSpace(task.Description)
            ? "Sin descripción."
            : task.Description;

        ApplyStatus(task.Status);
    }

    private void ApplyStatus(ItemStatus status)
    {
        StatusLabel.Text = status switch
        {
            ItemStatus.Pending => "Pendiente",
            ItemStatus.InProgress => "En progreso",
            ItemStatus.Completed => "Completada",
            ItemStatus.Expired => "Vencida",
            _ => "Desconocido"
        };
        StatusFrame.BackgroundColor = status switch
        {
            ItemStatus.Completed => Colors.Green,
            ItemStatus.InProgress => Colors.Orange,
            ItemStatus.Expired => Colors.Red,
            _ => Color.FromArgb("#2196F3")
        };

        CompleteButton.Text = status == ItemStatus.Completed ? "Marcar pendiente" : "Marcar completada";
        CompleteButton.BackgroundColor = status == ItemStatus.Completed
            ? Color.FromArgb("#2196F3")
            : Colors.Green;
    }

    private async void OnEdit(object sender, EventArgs e)
    {
        try
        {
            // Modo edición: el formulario abre prellenado y guarda con UpdateAsync.
            await Navigation.PushAsync(new NewTaskPage(_subjectService, _taskService, _toolRegistry, _geminiClient, Task));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo abrir la edición: {ex.Message}", "OK");
        }
    }

    private async void OnToggleStatus(object sender, EventArgs e)
    {
        try
        {
            var newStatus = Task.Status == ItemStatus.Completed
                ? ItemStatus.Pending
                : ItemStatus.Completed;

            await _taskService.UpdateStatusAsync(Task.Id, newStatus);
            Task.Status = newStatus;
            ApplyStatus(newStatus);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo cambiar el estado: {ex.Message}", "OK");
        }
    }

    private async void OnDelete(object sender, EventArgs e)
    {
        try
        {
            var confirm = await DisplayAlert(
                "Confirmar",
                $"¿Eliminar la tarea \"{Task.Title}\"?",
                "Sí", "No");

            if (confirm)
            {
                await _taskService.DeleteAsync(Task);
                await Navigation.PopAsync();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo eliminar: {ex.Message}", "OK");
        }
    }
}