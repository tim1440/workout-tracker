/// Layout only. Colours, fonts and hover effects live in App.axaml.
module WorkoutTracker.View

open System
open System.Globalization
open Avalonia
open Avalonia.Automation
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.FuncUI.Builder
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open WorkoutTracker.Domain
open WorkoutTracker.State

let private text (classes: string list) (value: string) =
    TextBlock.create [ TextBlock.classes classes; TextBlock.text value ] :> IView

let private button label enabled onClick =
    Button.create
        [ Button.classes [ "pill" ]
          Button.content (label: string)
          Button.isEnabled enabled
          Button.onClick (fun _ -> onClick ()) ]
    :> IView

let private showPercent = function
    | Some p -> $"{p}%%"
    | None -> "–"

let private dayName (day: DateOnly) = day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)

let private dayCell model dispatch (day: DateOnly) =
    let isDone = model.Workouts.Contains day
    let label = dayName day + (if isDone then ", worked out" elif isWeekend day then ", rest day" else "")
    Button.create
        [ Button.classes
              [ "day"
                if isWeekend day then "weekend"
                if isDone then "done"
                if day = model.Today then "today" ]
          AttrBuilder<Button>.CreateProperty<string>(AutomationProperties.NameProperty, label, ValueNone)
          Button.content (string day.Day)
          Button.isEnabled (day <= model.Today)
          // FuncUI keeps the old handler unless told what it depends on
          Button.onClick ((fun _ -> dispatch (ToggleDay day)), SubPatchOptions.OnChangeOf day) ]
    :> IView

let private monthView model dispatch month =
    let name = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName month
    let rate = monthPercent model.Today model.Workouts model.Year month
    StackPanel.create
        [ StackPanel.margin (12.0, 0.0, 12.0, 28.0)
          StackPanel.children
              [ DockPanel.create
                    [ DockPanel.margin (2.0, 0.0, 2.0, 6.0)
                      DockPanel.children
                          [ TextBlock.create
                                [ TextBlock.dock Dock.Right
                                  TextBlock.classes [ "rate" ]
                                  TextBlock.text (rate |> Option.map (fun p -> $"{p}%%") |> Option.defaultValue "") ]
                            text [ "month" ] name ] ]
                UniformGrid.create
                    [ UniformGrid.columns 7
                      UniformGrid.children [ for letter in "MTWTFSS" -> text [ "weekday" ] (string letter) ] ]
                UniformGrid.create
                    [ UniformGrid.columns 7
                      UniformGrid.firstColumn (leadingBlanks model.Year month)
                      UniformGrid.children (daysInMonth model.Year month |> List.map (dayCell model dispatch)) ] ] ]
    :> IView

let private header model stats dispatch =
    let summary =
        if model.Year > model.Today.Year then $"{model.Year} hasn't started yet"
        elif model.Year = model.Today.Year then $"{stats.ElapsedDone} of {stats.Elapsed} weekdays so far this year"
        else $"{stats.ElapsedDone} of {stats.Elapsed} weekdays in {model.Year}"
    let narrow = model.Columns < 3
    let alignment = if narrow then HorizontalAlignment.Left else HorizontalAlignment.Right
    Border.create
        [ Border.classes [ "header" ]
          Border.child (
              DockPanel.create
                  [ DockPanel.children
                        [ StackPanel.create
                              [ StackPanel.dock (if narrow then Dock.Bottom else Dock.Right)
                                StackPanel.verticalAlignment VerticalAlignment.Bottom
                                StackPanel.children
                                    [ TextBlock.create
                                          [ TextBlock.classes [ "headline" ]
                                            TextBlock.horizontalAlignment alignment
                                            TextBlock.text (showPercent (percent stats.ElapsedDone stats.Elapsed)) ]
                                      TextBlock.create
                                          [ TextBlock.classes [ "muted" ]
                                            TextBlock.horizontalAlignment alignment
                                            TextBlock.text summary ] ] ]
                          StackPanel.create
                              [ StackPanel.verticalAlignment VerticalAlignment.Bottom
                                StackPanel.spacing 12.0
                                StackPanel.children
                                    [ text [ "title" ] "Workout tracker"
                                      StackPanel.create
                                          [ StackPanel.orientation Orientation.Horizontal
                                            StackPanel.spacing 8.0
                                            StackPanel.children
                                                [ button "‹" (model.Year > 1) (fun () -> dispatch (ChangeYear -1))
                                                  text [ "year" ] (string model.Year)
                                                  button "›" (model.Year < 9999) (fun () -> dispatch (ChangeYear 1))
                                                  button "This year" true (fun () -> dispatch GoToThisYear) ] ] ] ] ] ]
          ) ]
    :> IView

let private statCard (value: string) (label: string) progress =
    Border.create
        [ Border.classes [ "card" ]
          Border.child (
              StackPanel.create
                  [ StackPanel.children
                        [ text [ "stat" ] value
                          text [ "muted" ] label
                          match progress with
                          | Some p -> ProgressBar.create [ ProgressBar.maximum 100.0; ProgressBar.value (float p) ]
                          | None -> () ] ]
          ) ]
    :> IView

let private statCards model stats =
    let full = percent stats.WeekdaysDone stats.Weekdays
    UniformGrid.create
        [ UniformGrid.columns (if model.Columns >= 3 then 4 else model.Columns)
          UniformGrid.margin (6.0, 14.0, 6.0, 18.0)
          UniformGrid.children
              [ statCard (showPercent full) $"{model.Year} so far, out of all {stats.Weekdays} weekdays" full
                statCard (string (currentStreak model.Today model.Workouts)) "Current streak (weekdays)" None
                statCard (string stats.BestStreak) $"Longest weekday streak in {model.Year}" None
                statCard
                    (string (stats.WeekdaysDone + stats.WeekendsDone))
                    $"Workouts in {model.Year}, {stats.WeekendsDone} on weekends"
                    None ] ]
    :> IView

let private legend =
    let item swatch label =
        StackPanel.create
            [ StackPanel.orientation Orientation.Horizontal
              StackPanel.margin (0.0, 0.0, 18.0, 4.0)
              StackPanel.children [ Border.create [ Border.classes [ "swatch"; swatch ] ]; text [ "muted" ] label ] ]
        :> IView
    WrapPanel.create
        [ WrapPanel.margin (14.0, 0.0, 14.0, 14.0)
          WrapPanel.children
              [ item "done" "Worked out"
                item "weekend" "Weekend (rest day, a workout counts as bonus)"
                item "today" "Today" ] ]
    :> IView

let private footer model dispatch =
    Border.create
        [ Border.classes [ "footer" ]
          Border.child (
              StackPanel.create
                  [ StackPanel.spacing 10.0
                    StackPanel.children
                        [ StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 10.0
                                StackPanel.children
                                    [ button "Undo" (not model.History.IsEmpty) (fun () -> dispatch Undo)
                                      button "Save backup" true (fun () -> dispatch ChooseExport)
                                      button "Import backup" true (fun () -> dispatch ChooseImport) ] ]
                          text [ "muted" ] model.Notice ] ]
          ) ]
    :> IView

let view model dispatch =
    let stats = yearStats model.Today model.Workouts model.Year
    ScrollViewer.create
        [ ScrollViewer.content (
              Panel.create
                  [ Panel.children
                        [ ViewBuilder.Create<Starfield> []
                          StackPanel.create
                              [ StackPanel.maxWidth 1264.0
                                StackPanel.margin (12.0, 20.0)
                                StackPanel.children
                                    [ header model stats dispatch
                                      statCards model stats
                                      legend
                                      UniformGrid.create
                                          [ UniformGrid.columns model.Columns
                                            UniformGrid.children (List.map (monthView model dispatch) [ 1..12 ]) ]
                                      footer model dispatch ] ] ] ]
          ) ]
    :> IView
