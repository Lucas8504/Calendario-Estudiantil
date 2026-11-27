using Calendario_Estudiantil.Helpers;
using Calendario_Estudiantil.Models;
using Calendario_Estudiantil.Services;
using Calendario_Estudiantil.Services.Voice;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;
using System.Globalization;

namespace Calendario_Estudiantil.Views;

public partial class NewTaskPage : ContentPage
{
    private readonly ISubjectService _subjectService;
    private readonly ITaskService _taskService;
    private readonly IToolRegistry _toolRegistry;
    private readonly IGeminiClient _geminiClient;

    private readonly Subject? _preselectedSubject;
    private readonly TaskItem? _taskToEdit;
    private List<Subject> _subjects = new();

    /// <summary>Modo crear (opcionalmente con materia preseleccionada).</summary>
    public NewTaskPage(
        ISubjectService subjectService,
        ITaskService taskService,
        IToolRegistry toolRegistry,
        IGeminiClient geminiClient,
        Subject? preselectedSubject = null)
    {
        InitializeComponent();
        _subjectService = subjectService;
        _taskService = taskService;
        _toolRegistry = toolRegistry;
        _geminiClient = geminiClient;
        _preselectedSubject = preselectedSubject;
        _taskToEdit = null;

        DueDatePicker.Date = DateTime.Today.AddDays(1);
        DueTimePicker.Time = new TimeSpan(8, 0, 0);
    }

    /// <summary>Modo editar: prellena todos los campos con la tarea existente.</summary>
    public NewTaskPage(
        ISubjectService subjectService,
        ITaskService taskService,
        IToolRegistry toolRegistry,
        IGeminiClient geminiClient,
        TaskItem taskToEdit)
    {
        InitializeComponent();
        _subjectService = subjectService;
        _taskService = taskService;
        _toolRegistry = toolRegistry;
        _geminiClient = geminiClient;
        _taskToEdit = taskToEdit;

        Title = "Editar Tarea";
        SaveButton.Text = "Guardar";
        TitleEntry.Text = taskToEdit.Title;
        DescriptionEditor.Text = taskToEdit.Description;
        DueDatePicker.Date = taskToEdit.DueDate.Date;
        DueTimePicker.Time = taskToEdit.DueDate.TimeOfDay;
        NotificationHoursEntry.Text = taskToEdit.NotificationHours.ToString();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadSubjectsAsync();
    }

    private async Task LoadSubjectsAsync()
    {
        var subjects = await _subjectService.GetAllAsync();
        _subjects = subjects.ToList();

        SubjectPicker.ItemsSource = _subjects;
        if (_subjects.Any())
        {
            if (_taskToEdit != null)
            {
                var editIndex = _subjects.FindIndex(s => s.Id == _taskToEdit.SubjectId);
                SubjectPicker.SelectedIndex = editIndex >= 0 ? editIndex : 0;
            }
            else if (_preselectedSubject != null)
            {
                var index = _subjects.FindIndex(s => s.Id == _preselectedSubject.Id);
                SubjectPicker.SelectedIndex = index >= 0 ? index : 0;
            }
            else
            {
                SubjectPicker.SelectedIndex = 0;
            }
        }
    }

    private async void OnAssignToNextClass(object sender, EventArgs e)
    {
        try
        {
            if (SubjectPicker.SelectedIndex < 0 || !_subjects.Any())
            {
                await DisplayAlert("Error", "Seleccione una materia primero.", "OK");
                return;
            }

            var selectedSubject = _subjects[SubjectPicker.SelectedIndex];
            var schedules = await _subjectService.GetSchedulesAsync(selectedSubject.Id);

            if (!schedules.Any())
            {
                await DisplayAlert("Info", $"La materia '{selectedSubject.Name}' no tiene horarios configurados.", "OK");
                return;
            }

            var today = DateTime.Today;
            var currentTime = DateTime.Now.TimeOfDay;

            for (int i = 0; i < 7; i++)
            {
                var checkDate = today.AddDays(i);
                var dayOfWeek = DayHelper.FromDayOfWeek(checkDate.DayOfWeek);

                var matchingSchedules = schedules
                    .Where(s => s.Day == dayOfWeek)
                    .OrderBy(s => s.StartTime)
                    .ToList();

                if (i == 0)
                {
                    matchingSchedules = matchingSchedules
                        .Where(s => s.StartTime > currentTime)
                        .ToList();
                }

                if (matchingSchedules.Any())
                {
                    var nextSchedule = matchingSchedules.First();
                    var nextDateTime = checkDate.Date + nextSchedule.StartTime;

                    DueDatePicker.Date = nextDateTime.Date;
                    DueTimePicker.Time = nextSchedule.StartTime;

                    await DisplayAlert("Asignado",
                        $"La tarea vence el {nextDateTime:dd/MM/yyyy} a las {nextSchedule.StartTime:hh\\:mm}\n({DayHelper.GetDayName(nextSchedule.Day)})",
                        "OK");
                    return;
                }
            }

            await DisplayAlert("Info", "No se encontró ninguna clase programada en los próximos 7 días.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo asignar la fecha: {ex.Message}", "OK");
        }
    }

    private async void OnCancel(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnSave(object sender, EventArgs e)
    {
        try
        {
            var title = TitleEntry.Text?.Trim();
            if (string.IsNullOrEmpty(title))
            {
                await DisplayAlert("Error", "El título es obligatorio.", "OK");
                return;
            }

            if (SubjectPicker.SelectedIndex < 0 || !_subjects.Any())
            {
                await DisplayAlert("Error", "Debe seleccionar una materia.", "OK");
                return;
            }

            if (!int.TryParse(NotificationHoursEntry.Text, out int notificationHours) || notificationHours < 1)
            {
                await DisplayAlert("Error", "Las horas de notificación deben ser >= 1.", "OK");
                return;
            }

            var selectedSubject = _subjects[SubjectPicker.SelectedIndex];
            var dueDate = DueDatePicker.Date.Add(DueTimePicker.Time);

            if (_taskToEdit != null)
            {
                _taskToEdit.Title = title;
                _taskToEdit.Description = DescriptionEditor.Text?.Trim() ?? string.Empty;
                _taskToEdit.SubjectId = selectedSubject.Id;
                _taskToEdit.DueDate = dueDate;
                _taskToEdit.NotificationHours = notificationHours;

                await _taskService.UpdateAsync(_taskToEdit);

                // La notificación anterior quedó con la fecha vieja: cancelar y reagendar.
                await _taskService.CancelNotificationAsync(_taskToEdit.Id);
                if (_taskToEdit.Status == ItemStatus.Pending)
                    await _taskService.ScheduleNotificationAsync(_taskToEdit);

                await DisplayAlert("Éxito", $"Tarea '{title}' actualizada.", "OK");
                await Navigation.PopAsync();
                return;
            }

            var task = new TaskItem
            {
                SubjectId = selectedSubject.Id,
                Title = title,
                Description = DescriptionEditor.Text?.Trim() ?? string.Empty,
                DueDate = dueDate,
                Status = ItemStatus.Pending,
                NotificationHours = notificationHours
            };

            await _taskService.CreateAsync(task);

            await DisplayAlert("Éxito", $"Tarea '{title}' creada para {selectedSubject.Name}.", "OK");
            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo guardar: {ex.Message}", "OK");
        }
    }

    /// <summary>
    /// Abre la cámara o galería, envía la foto a Gemini Vision y prellena el formulario.
    /// </summary>
    private async void OnLoadFromPhoto(object sender, EventArgs e)
    {
        try
        {
            FileResult? photo = null;

            if (MediaPicker.Default.IsCaptureSupported)
            {
                var choice = await DisplayActionSheet(
                    "Cargar tarea desde foto",
                    "Cancelar",
                    null,
                    "📷 Sacar una foto",
                    "🖼️ Elegir de la galería");

                if (choice == "📷 Sacar una foto")
                {
                    var status = await Permissions.RequestAsync<Permissions.Camera>();
                    if (status != PermissionStatus.Granted)
                    {
                        await DisplayAlert("Permiso", "Se necesita permiso de cámara para tomar la foto.", "OK");
                        return;
                    }
                    photo = await MediaPicker.Default.CapturePhotoAsync();
                }
                else if (choice == "🖼️ Elegir de la galería")
                {
                    photo = await MediaPicker.Default.PickPhotoAsync();
                }
                else
                {
                    return;
                }
            }
            else
            {
                // Windows / desktop: solo galería
                photo = await MediaPicker.Default.PickPhotoAsync();
            }

            if (photo is null)
                return;

            LoadFromPhotoButton.IsEnabled = false;
            LoadFromPhotoButton.Text = "⏳ Procesando...";

            try
            {
                using var stream = await photo.OpenReadAsync();
                var mime = string.IsNullOrWhiteSpace(photo.ContentType) ? "image/jpeg" : photo.ContentType;

                // Contexto de la app para que la IA resuelva nombres de materias
                var context = await _toolRegistry.GetVoiceContextAsync();
                var draft = await _geminiClient.GetTaskDraftFromImageAsync(stream, mime, DateTime.Now, context);

                if (draft is null)
                {
                    await DisplayAlert("Sin resultado",
                        "No se detectó una tarea en la foto. Probá con mejor luz o más cerca.", "OK");
                    return;
                }

                if (draft.Uncertain)
                    await DisplayAlert("Atención",
                        "La IA no está segura del resultado. Revisá bien los datos antes de guardar.",
                        "OK");

                // Prellenar formulario
                TitleEntry.Text = draft.Title;
                DescriptionEditor.Text = draft.Description;

                if (draft.DueDate is { } d)
                {
                    DueDatePicker.Date = d.Date;
                    DueTimePicker.Time = d.TimeOfDay;
                }

                // Intentar matchear la materia por nombre (insensible a acentos/case)
                if (!string.IsNullOrWhiteSpace(draft.SubjectName) && _subjects.Any())
                {
                    var norm = ToolRegistry.Normalize(draft.SubjectName);
                    var idx = _subjects.FindIndex(s =>
                        ToolRegistry.Normalize(s.Name).Contains(norm, StringComparison.OrdinalIgnoreCase) ||
                        norm.Contains(ToolRegistry.Normalize(s.Name), StringComparison.OrdinalIgnoreCase));
                    if (idx >= 0)
                        SubjectPicker.SelectedIndex = idx;
                }

                if (draft.DueDate is { } d2)
                {
                    DueDatePicker.Date = d2.Date;
                    DueTimePicker.Time = d2.TimeOfDay;
                }

                if (draft.Uncertain)
                    await DisplayAlert("Listo",
                        "Datos cargados desde la foto (con dudas). Revisá y ajustá antes de guardar.",
                        "OK");
                else
                    await DisplayAlert("Listo", "Datos cargados desde la foto. Revisá y guardá.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo procesar la imagen: {ex.Message}", "OK");
            }
            finally
            {
                LoadFromPhotoButton.IsEnabled = true;
                LoadFromPhotoButton.Text = "📷 Cargar desde foto";
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo abrir la cámara/galería: {ex.Message}", "OK");
        }
    }
}