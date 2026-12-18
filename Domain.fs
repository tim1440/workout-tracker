/// Pure calendar and statistics logic: no UI, no files.
module WorkoutTracker.Domain

open System

type YearStats =
    { Weekdays: int          // every weekday in the year
      Elapsed: int           // weekdays up to and including today
      WeekdaysDone: int
      ElapsedDone: int
      WeekendsDone: int
      BestStreak: int }

let isWeekend (day: DateOnly) =
    day.DayOfWeek = DayOfWeek.Saturday || day.DayOfWeek = DayOfWeek.Sunday

let daysInMonth year month =
    [ for d in 1 .. DateTime.DaysInMonth(year, month) -> DateOnly(year, month, d) ]

let daysInYear year = List.collect (daysInMonth year) [ 1..12 ]

/// Empty cells before the 1st, with weeks starting on Monday.
let leadingBlanks year month =
    (int (DateOnly(year, month, 1).DayOfWeek) + 6) % 7

let percent part whole =
    if whole = 0 then None
    else Some(int (Math.Round(100.0 * float part / float whole, MidpointRounding.AwayFromZero)))

/// Consecutive weekdays, walking back from today. Weekends are skipped, and an
/// unmarked today doesn't break the streak yet.
let currentStreak today (workouts: Set<DateOnly>) =
    let rec walk (day: DateOnly) streak =
        let previous = day.AddDays -1
        if isWeekend day then walk previous streak
        elif workouts.Contains day then walk previous (streak + 1)
        elif day = today then walk previous streak
        else streak
    walk today 0

let yearStats (today: DateOnly) (workouts: Set<DateOnly>) year =
    let weekends, weekdays = daysInYear year |> List.partition isWeekend
    let elapsed = weekdays |> List.filter (fun d -> d <= today)
    let count = List.filter workouts.Contains >> List.length
    let best, _ =
        ((0, 0), weekdays)
        ||> List.fold (fun (best, run) day ->
            if workouts.Contains day then max best (run + 1), run + 1
            elif day < today then best, 0
            else best, run)
    { Weekdays = weekdays.Length
      Elapsed = elapsed.Length
      WeekdaysDone = count weekdays
      ElapsedDone = count elapsed
      WeekendsDone = count weekends
      BestStreak = best }

/// Hit rate for the weekdays of a month so far; None if it hasn't started.
let monthPercent (today: DateOnly) (workouts: Set<DateOnly>) year month =
    let elapsed = daysInMonth year month |> List.filter (fun d -> not (isWeekend d) && d <= today)
    percent (elapsed |> List.filter workouts.Contains |> List.length) elapsed.Length
