/// The Elmish model, messages and update function.
module WorkoutTracker.State

open System
open System.IO
open Avalonia.Controls
open Avalonia.Platform.Storage
open Elmish
open WorkoutTracker

type Model =
    { Today: DateOnly
      Year: int
      Workouts: Set<DateOnly>
      History: Set<DateOnly> list // earlier states, most recent first
      Columns: int                // months per row
      CanSave: bool
      Notice: string }

type Msg =
    | ToggleDay of DateOnly
    | Undo
    | ChangeYear of int
    | GoToThisYear
    | SetColumns of int
    | RefreshToday
    | ChooseImport
    | Imported of Result<Set<DateOnly>, string>
    | ChooseExport
    | Notify of string

let private today () = DateOnly.FromDateTime DateTime.Now

let init () =
    let workouts, canSave, notice =
        match Storage.load Storage.dataFile with
        | Storage.Workouts workouts -> workouts, true, ""
        | Storage.SetAside path -> Set.empty, true, $"Your data file was damaged. It was kept as {path}"
        | Storage.Unreadable reason -> Set.empty, false, $"Can't read your data, so changes won't be saved: {reason}"
    { Today = today ()
      Year = (today ()).Year
      Workouts = workouts
      History = []
      Columns = 4
      CanSave = canSave
      Notice = notice },
    Cmd.none

let private saveCmd model =
    Cmd.ofEffect (fun dispatch ->
        if not model.CanSave then
            dispatch (Notify "Changes aren't being saved, because your data file couldn't be read.")
        else
            match Storage.save Storage.dataFile model.Workouts with
            | Ok() -> ()
            | Error reason -> dispatch (Notify $"Couldn't save: {reason}"))

let private jsonFiles = FilePickerFileType("Workout backup", Patterns = [| "*.json" |])

let private importCmd (window: Window) =
    Cmd.ofEffect (fun dispatch ->
        task {
            try
                let options = FilePickerOpenOptions(Title = "Import backup", FileTypeFilter = [| jsonFiles |])
                let! files = window.StorageProvider.OpenFilePickerAsync options
                if files.Count > 0 then
                    use! stream = files[0].OpenReadAsync()
                    use reader = new StreamReader(stream)
                    let! text = reader.ReadToEndAsync()
                    dispatch (Imported(Storage.parse text))
            with e -> dispatch (Imported(Error e.Message))
        }
        |> ignore)

let private exportCmd (window: Window) workouts =
    Cmd.ofEffect (fun dispatch ->
        task {
            try
                let options =
                    FilePickerSaveOptions(
                        Title = "Save backup",
                        SuggestedFileName = "workouts-backup.json",
                        DefaultExtension = "json",
                        FileTypeChoices = [| jsonFiles |])
                let! file = window.StorageProvider.SaveFilePickerAsync options
                if not (isNull file) then
                    use! stream = file.OpenWriteAsync()
                    use writer = new StreamWriter(stream)
                    do! writer.WriteAsync(Storage.serialize workouts)
                    do! writer.FlushAsync()
                    dispatch (Notify $"Saved {workouts.Count} days to {file.Name}.")
            with e -> dispatch (Notify $"Couldn't save the backup: {e.Message}")
        }
        |> ignore)

/// Replace the workouts, remembering the old ones for Undo.
let private change workouts notice model =
    let next =
        { model with
            Workouts = workouts
            History = model.Workouts :: model.History
            Notice = notice }
    next, saveCmd next

let update window msg model =
    match msg with
    | ToggleDay day when day > model.Today -> model, Cmd.none
    | ToggleDay day ->
        let toggle = if model.Workouts.Contains day then Set.remove else Set.add
        change (toggle day model.Workouts) "" model
    | Undo ->
        match model.History with
        | [] -> model, Cmd.none
        | previous :: older ->
            let next = { model with Workouts = previous; History = older; Notice = "" }
            next, saveCmd next
    | ChangeYear by -> { model with Year = Math.Clamp(model.Year + by, 1, 9999) }, Cmd.none
    | GoToThisYear -> { model with Year = model.Today.Year }, Cmd.none
    | SetColumns columns -> { model with Columns = columns }, Cmd.none
    | RefreshToday -> { model with Today = today () }, Cmd.none
    | ChooseImport -> model, importCmd window
    | Imported(Ok days) -> // merge, never wipe
        change (Set.union model.Workouts days) $"Imported {days.Count} days." model
    | Imported(Error reason) -> { model with Notice = $"Couldn't import: {reason}" }, Cmd.none
    | ChooseExport -> model, exportCmd window model.Workouts
    | Notify text -> { model with Notice = text }, Cmd.none
