using Calendario_Estudiantil.Helpers;
using Calendario_Estudiantil.Models;
using Calendario_Estudiantil.Services;
using Calendario_Estudiantil.Services.Voice;
using CommunityToolkit.Maui.Views;
using System.Collections.ObjectModel;

namespace Calendario_Estudiantil.Views;

public partial class SubjectPopup : Popup
{
    private readonly Subject _subject;
    private readonly Schedule _schedule;
    private readonly ISubjectService _subjectService;
    private readonly ITaskService _taskService;
    private readonly IToolRegistry _toolRegistry;
    private readonly IGeminiClient _geminiClient;

    public SubjectPopup(Subject subject, Schedule schedule,
                         ISubjectService subjectService, ITaskService taskService,
                         IToolRegistry toolRegistry, IGeminiClient geminiClient)
    {
        InitializeComponent();
        _subject = subject;
        _schedule = schedule;
        _subjectService = subjectService;
        _taskService = _taskService;
        _toolRegistry = _toolRegistry;
        _geminiClient = _geminiClient;

        // Cargar datos en UI
        TitleLabel.Text = subject.Name;
        DayLabel.Text = $"Día: {DayHelper.GetDayName(schedule.Day)}";
        TimeLabel.Text = $"Hora: {schedule.StartTime:hh\\:mm} - {schedule.EndTime:hh\\:mm}";

        // Cargar tareas de la materia
        LoadTasksAsync();
    }

    private void OnAddTask(object sender, EventArgs e)
    {
        // Cerrar popup y navegar a NewTaskPage con la materia pre-seleccionada
        Close();
        Application.Current?.MainPage?.Navigation.PushAsync(
            new NewTaskPage(_subjectService, _taskService, _toolRegistry, _geminiClient, _subject));
    }

    private async void LoadTasksAsync()
    {
        try
        {
            var tasks = await _taskService.GetBySubjectAsync(_subject.Id);
            TasksList.ItemsSource = new ObservableCollection<TaskItem>(tasks);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando tareas: {ex.Message}");
        }
    }

    private void OnEditSubject(object sender, EventArgs e)
    {
        // Cerrar popup y navegar a la página unificada de edición
        Close();
        Application.Current?.MainPage?.Navigation.PushAsync(
            new NewSchedulePage(_subject, _schedule, _subjectService));
    }

    private void OnCancel(object sender, EventArgs e)
    {
        Close();
    }

    /// <summary>
    /// Tocar el nombre de una tarea abre su página de detalle
    /// (misma página que se abre desde TasksPage).
    /// </summary>
    private async void OnTaskTapped(object sender, TappedEventArgs e)
    {
        if (sender is VisualElement element && element.BindingContext is TaskItem task)
        {
            try
            {
                Close();
                await Application.Current!.MainPage!.Navigation.PushAsync(
                    new TaskDetailPage(task, _taskService, _subjectService, _toolRegistry, _geminiClient));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error abriendo detalle de tarea: {ex.Message}");
            }
        }
    }
}