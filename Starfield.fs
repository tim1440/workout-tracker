namespace WorkoutTracker

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Media

/// Faint, motionless stars. Raise an opacity (0.0 to 1.0) to brighten them.
type Starfield() =
    inherit Control()

    static let brush (colour: string) opacity = SolidColorBrush(Color.Parse colour, opacity)

    // brush, radius, pixels of background per star
    static let layers =
        [ brush "#ece6d6" 0.25, 0.8, 15000.0
          brush "#8ecbea" 0.35, 1.1, 40000.0
          brush "#d6b25e" 0.40, 1.5, 120000.0 ]

    override this.Render context =
        let width, height = this.Bounds.Width, this.Bounds.Height
        let random = Random 11 // fixed seed: the same sky every time
        for brush, radius, spacing in layers do
            for _ in 1 .. int (width * height / spacing) do
                let centre = Point(random.NextDouble() * width, random.NextDouble() * height)
                context.DrawEllipse(brush, null, centre, radius, radius)
