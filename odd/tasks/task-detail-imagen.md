# Feature: Detalle de tarea + base para reconocimiento de imagen

**Objetivo**: pantalla de detalle de tarea (descripción completa, completar/eliminar/editar) accesible desde TasksPage y SubjectPopup; ampliar Description; preparar el terreno para el flujo de foto → Gemini Vision → tarea preagendada.
**Rama**: feature/task-detail (sobre master 55733d0) — commit directo en rama.
**Test runner**: `dotnet test tests\Calendario.Estudiantil.Voice.Tests`.

## Specs
- S1: TaskItem.Description debe poder guardar trabajos prácticos completos (MaxLength 1000 → 5000). Editor de NewTaskPage más alto y con scroll del page.
- S2: TaskDetailPage scrollable: título, materia, vencimiento, estado con color, descripción completa, botones Editar / Completar-Pendiente (toggle) / Eliminar con confirmación.
- S3: Desde SubjectPopup, tocar el nombre de una tarea en la lista abre TaskDetailPage (cierra el popup antes).
- S4: Desde TasksPage, tocar una tarea abre TaskDetailPage (reemplaza el ActionSheet anterior).
- S5: Al volver del detalle, el tab activo se refresca (MainPage.RefreshCurrentTabAsync pública).
- S6 (siguiente iteración): foto de pizarrón/hoja → Gemini Vision → título, materia, fecha, día y descripción completa (puntos del TP) → prellenar confirmación → guardar.

## Tasks
- [x] T1 | S2,S4,S5 | inline | TaskDetailPage creada + navegación desde TasksPage + refresh al volver | commit: (this commit)
- [x] T2 | S3 | inline | Navegación desde SubjectPopup al tocar tarea | commit: (this commit)
- [x] T3 | S1 | inline | Description 5000 + editor más alto en NewTaskPage | commit: 7bfbba1
- [x] T4 | S6 | inline | Flujo completo foto → Gemini Vision → TaskDraft → prellenado NewTaskPage + permisos cámara/galería | commit: 18361e0

## Log
L1 (2026-11-26): Solicitud original del usuario: agregar reconocimiento de imagen (foto de pizarrón/hoja escrita → IA reconoce materia, día, fecha, título/tema y prepara la tarea para agendar) y descripción amplia de tareas con página de detalle scrollable desde SubjectPopup y TasksPage. El usuario pidió análisis integral y menos consultas intermedias.
L2 (2026-11-26): Fix de runtime reportado por el usuario (screenshot): al tocar tarea crasheaba con "Unable to resolve service for type 'TaskItem'" — causa: GetService<TaskDetailPage>() en OnTaskTapped intentaba resolver el ctor (requiere TaskItem, no registrado en DI). Eliminada la resolución DI; ahora `new TaskDetailPage(...)` directo. Además: .Result del ctor movido a OnAppearing async; SubjectNameLabel tenía un binding literal ("Materia: {Binding SubjectName}") que nunca evaluaba — ahora lo setea el code-behind; botón de estado siempre habilitado (toggle válido en ambos sentidos); RefreshCurrentTabAsync ahora pública y llamada en OnDisappearing para refrescar Tareas/Calendario al volver; SubjectPopup: TapGestureRecognizer en cada título de tarea + OnTaskTapped que cierra el popup y navega. Builds 0 errores (Win+Android), suite 67/67.

L3 (2026-11-26): Flujo de edición arreglado (reporte del usuario: "el botón Editar me lleva a la página de nueva tarea totalmente vacía"). Antes OnEdit de TaskDetailPage abría NewTaskPage sin la tarea y además esa página solo creaba (guardar habría DUPLICADO la tarea con CreateAsync). Solución elegida (pedida por el usuario): UNA página, dos modos — NewTaskPage ahora tiene overload NewTaskPage(services..., TaskItem taskToEdit) que prellena título, descripción, materia, fecha, hora y notificación, cambia el título a "Editar Tarea" y el botón a "Guardar"; OnSave hace UpdateAsync (sin crear duplicado) + CancelNotificationAsync + ScheduleNotificationAsync si sigue pendiente (UpdateAsync del servicio NO reprograma notificaciones — la notificación vieja quedaría con la fecha anterior). LoadSubjectsAsync prioriza la materia de _taskToEdit. Adicional (T3 del spec S1): TaskItem.Description MaxLength 1000→5000 (SQLite TEXT no impone el límite; atributo declarativo, sin migración) y DescriptionEditor de NewTaskPage ahora AutoSize=TextChanges con HeightRequest 150 para TPs largos. Builds 0 errores (Win+Android), suite 67/67. Risk: none — flujo nuevo con guard de modo; CreateAsync intacto.

L4 (2026-11-27): Work-unit de imagen (S6) implementado y commiteado en 18361e0: TaskDraft/TaskDraftParser, IGeminiClient.GetTaskDraftFromImageAsync, GeminiVoiceClient.BuildImageRequest (inlineData image/jpeg + prompt JSON estricto), botón 📷 en NewTaskPage con cámara/galería, permisos Android/iOS, ToolRegistry.Normalize público para match fuzzy de materias. El commit 18361e0 dejó InMemoryServices.cs con errores de sintaxis y dos archivos accidentales (.bak/.new). Corrección en ce81c69: se restauró el archivo desde HEAD y se agregaron los overloads que los tests esperaban (AddSubject(string)→Subject, AddTask(int,string,DateTime,ItemStatus)→TaskItem, AddSchedule(int,DiaSemana,TimeSpan,TimeSpan)→Schedule), se corrigió FakeSubjectService para usar _store.* y su AddScheduleAsync ahora persiste en el store. Se eliminaron .bak/.new. Verificación final: suite 74/74, builds Windows y Android 0 errores. RDD assess desde 8ea04d8: risk=medium, review_due=false (under_budget). Falta probe E2E en dispositivo (foto → tarea prellenada).
