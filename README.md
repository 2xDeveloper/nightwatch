# NightWatch

[![build and tests](https://github.com/2xDeveloper/nightwatch/actions/workflows/tests.yml/badge.svg)](https://github.com/2xDeveloper/nightwatch/actions/workflows/tests.yml)

A movie-style operator console for Windows. It is only a user interface: it does nothing real, it has no network code, and every name, number and map point in it is made up. It works as a prop screen for a video, or as an example of a busy, animated WPF interface.

![Dashboard with a dot-matrix world map, gauges and an event feed](docs/dashboard.png)

## What it does

- Opens on a sign-in screen where any agent id and passphrase work, then plays an "access granted" animation.
- **Dashboard**: moving counters, gauges, an event feed and a dot-matrix world map.
- **Signal Trace**: a "trace the call" animation that hops between random cities and locks on to one of them.
- **Intel Profiler**: builds a fictional person from a case number. It only uses digits, so it cannot be pointed at a real name.
- **Decryptor and Dossiers**: scrambled letters that settle into a silly message, and agent files with redaction bars that peel away when you click.
- **Secure Shell and Chaos Terminal**: toy terminals. Commands such as `status`, `scan` and `hack` only print text.
- **Settings**: eight accent colors that change the whole app while it is running.

![Signal Trace page with a route drawn between cities](docs/trace.png)

## How it works

[`MainWindow.xaml`](MainWindow.xaml) holds the title bar, the menu, the sign-in layer and the status bar. Each page is a `UserControl` in [`Pages/`](Pages) that is created the first time it is opened and then kept. The parts that draw themselves are in [`Controls/`](Controls). A page asks the window to open another page through a small event in [`Helpers.cs`](Helpers.cs).

- The world map in [`Controls/WorldMap.cs`](Controls/WorldMap.cs) has no picture behind it. Rough outlines are stored as longitude and latitude, and a point-in-polygon test decides which dots of a grid are land. Routes and pings are drawn on top.
- [`Pages/IntelPage.xaml.cs`](Pages/IntelPage.xaml.cs) uses the case number as the random seed, so the same number always gives the same made-up person. Phone numbers stay in the reserved 555-01xx range and emails use example.com.
- The falling characters in [`Controls/Visuals.cs`](Controls/Visuals.cs) keep each character and color they have drawn, so text is not laid out again on every frame.
- [`App.xaml.cs`](App.xaml.cs) changes the accent by replacing a few brush resources. The pages look the brushes up as dynamic resources, so all of them change at once.
- [`MainWindow.Capture.cs`](MainWindow.Capture.cs) can draw any page off-screen and save a picture of it. Its `flow` mode signs in, opens every page and runs the terminal commands as a check of the whole app.

![Intel Profiler page with a fictional person](docs/intel.png)

![Secure Shell page with toy commands](docs/terminal.png)

## Run it

You need Windows and the .NET 7 SDK or newer. There are no other packages to install.

```
dotnet run -c Release
```

To save a picture of one page without showing the window:

```
dotnet run -c Release -- --shot dashboard dashboard.png
```

The page names are `login`, `granted`, `dashboard`, `trace`, `intel`, `decrypt`, `dossiers`, `terminal`, `chaos` and `settings`.

## Built with

C# and WPF on .NET 7.

## Status

Working demo, December 2026.
