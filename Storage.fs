/// Reads and writes workouts as a sorted JSON array of "YYYY-MM-DD" strings,
/// the same format as the web page's backups.
module WorkoutTracker.Storage

open System
open System.Globalization
open System.IO
open System.Text.Json

/// ~/.local/share/workout-tracker/workouts.json on Linux.
let dataFile =
    Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        "workout-tracker",
        "workouts.json")

let serialize (workouts: Set<DateOnly>) =
    workouts
    |> Seq.map (fun d -> d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
    |> Seq.toArray
    |> JsonSerializer.Serialize

/// Fails if the text isn't a JSON array of strings. Entries that aren't dates are skipped.
let parse (json: string) : Result<Set<DateOnly>, string> =
    try
        match JsonSerializer.Deserialize<string[]> json with
        | null -> Error "The file is empty."
        | entries ->
            entries
            |> Seq.choose (fun text ->
                match DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None) with
                | true, day -> Some day
                | _ -> None)
            |> Set.ofSeq
            |> Ok
    with :? JsonException -> Error "The file isn't a workout backup."

/// Writes to a temporary file first, so a crash can't leave a half-written one.
let save (path: string) workouts : Result<unit, string> =
    try
        Directory.CreateDirectory(Path.GetDirectoryName path) |> ignore
        let temp = path + ".tmp"
        File.WriteAllText(temp, serialize workouts)
        File.Move(temp, path, overwrite = true)
        Ok()
    with e -> Error e.Message

type Loaded =
    | Workouts of Set<DateOnly>
    /// The file was damaged and has been set aside at this path.
    | SetAside of path: string
    /// The file exists but can't be read, so it must not be overwritten.
    | Unreadable of reason: string

let load (path: string) =
    try
        if not (File.Exists path) then Workouts Set.empty
        else
            match parse (File.ReadAllText path) with
            | Ok workouts -> Workouts workouts
            | Error _ ->
                let aside = $"{path}.damaged-{DateTime.Now:yyyyMMddHHmmss}"
                File.Move(path, aside)
                SetAside aside
    with e -> Unreadable e.Message
