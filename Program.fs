namespace WorkoutTracker

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.FuncUI.Elmish
open Avalonia.FuncUI.Hosts
open Avalonia.Markup.Xaml
open Elmish
open WorkoutTracker.State

type MainWindow() as this =
    inherit HostWindow()

    let columnsFor width = Math.Clamp(int (width / 290.0), 1, 4)

    /// Re-flow the months on resize, and notice a new day when the window regains focus.
    let subscribe _ : Sub<Msg> =
        [ [ "resize" ],
          fun dispatch ->
              let mutable last = 0
              this.SizeChanged.Subscribe(fun e ->
                  let columns = columnsFor e.NewSize.Width
                  if columns <> last then
                      last <- columns
                      dispatch (SetColumns columns))
          [ "activated" ], fun dispatch -> this.Activated.Subscribe(fun _ -> dispatch RefreshToday) ]

    do
        this.Title <- "Workout tracker"
        this.Width <- 1280.0
        this.Height <- 900.0
        this.MinWidth <- 340.0
        this.MinHeight <- 400.0

        Program.mkProgram init (update this) View.view
        |> Program.withSubscription subscribe
        |> Program.withHost this
        |> Program.run

type App() =
    inherit Application()

    override this.Initialize() = AvaloniaXamlLoader.Load this

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.MainWindow <- MainWindow()
        | _ -> ()
        base.OnFrameworkInitializationCompleted()

module Program =
    [<EntryPoint; STAThread>]
    let main args =
        AppBuilder
            .Configure<App>()
            .UsePlatformDetect()
            .UseWaylandWithFallback() // sharp on scaled displays; X11 windows get stretched
            .StartWithClassicDesktopLifetime args
