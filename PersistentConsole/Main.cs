using System.Runtime.InteropServices;
using MelonLoader;
using UnityEngine;

namespace Kafe.PersistentConsole;

public class PersistentConsole : MelonPlugin
{
    private static readonly IntPtr NoWindow = IntPtr.Zero;

    private static readonly IntPtr DpiAwarenessPerMonitorV2 = new IntPtr(-4);

    private const uint GaRootOwner = 3;

    private const int SwShowMinimized = 2;
    private const int SwShowMaximized = 3;
    private const int SwShowNoActivate = 4;

    private const int WpfRestoreToMaximized = 2;

    private static IntPtr _consoleWindow = NoWindow;

    private static float _nextCheckTime;

    public override void OnPreInitialization()
    {
        ModConfig.LoadMelonPrefs();

        _consoleWindow = FindConsoleWindow();
        if (_consoleWindow == NoWindow)
        {
            MelonLogger.Msg("No visible console window found, nothing to restore or save.");
            return;
        }

        if (ModConfig.MeHasSavedPlacement.Value)
            RestorePlacement();
    }

    public override void OnUpdate()
    {
        if (_consoleWindow == NoWindow || Time.unscaledTime < _nextCheckTime) return;
        _nextCheckTime = Time.unscaledTime + ModConfig.MeCheckIntervalSeconds.Value;
        SavePlacement();
    }

    public override void OnApplicationQuit()
    {
        if (_consoleWindow == NoWindow) return;
        SavePlacement();
    }

    private static IntPtr FindConsoleWindow()
    {
        var console = GetConsoleWindow();
        if (console == NoWindow) return NoWindow;

        var owner = GetAncestor(console, GaRootOwner);
        var window = owner != NoWindow ? owner : console;

        return IsWindowVisible(window) ? window : NoWindow;
    }

    private static void SavePlacement()
    {
        if (!TryGetPlacement(out var placement)) return;

        var rect = placement.NormalPosition;

        // A minimized window keeps its normal size, we only need to know if it goes back to maximized
        var maximized = placement.ShowCmd == SwShowMaximized
                        || (placement.ShowCmd == SwShowMinimized && (placement.Flags & WpfRestoreToMaximized) != 0);

        ModConfig.SavePlacement(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, maximized);
    }

    private static void RestorePlacement()
    {
        if (!TryGetPlacement(out var placement)) return;

        var x = ModConfig.MeX.Value;
        var y = ModConfig.MeY.Value;
        placement.Flags = 0;
        placement.ShowCmd = ModConfig.MeMaximized.Value ? SwShowMaximized : SwShowNoActivate;
        placement.NormalPosition = new Rect
        {
            Left = x,
            Top = y,
            Right = x + ModConfig.MeWidth.Value,
            Bottom = y + ModConfig.MeHeight.Value,
        };

        // Windows moves the window back onto a screen if the saved spot is outside every monitor
        if (!InPhysicalPixels(() => SetWindowPlacement(_consoleWindow, ref placement)))
        {
            MelonLogger.Warning("Failed to restore the console placement.");
            return;
        }

        MelonLogger.Msg($"Restored the console to {x}, {y} with size {ModConfig.MeWidth.Value}x{ModConfig.MeHeight.Value}" +
                        $"{(ModConfig.MeMaximized.Value ? " (maximized)" : "")}.");
    }

    private static bool TryGetPlacement(out WindowPlacement placement)
    {
        var current = new WindowPlacement { Length = Marshal.SizeOf<WindowPlacement>() };
        var success = InPhysicalPixels(() => GetWindowPlacement(_consoleWindow, ref current));
        placement = current;
        return success;
    }

    private static T InPhysicalPixels<T>(Func<T> call)
    {
        var previousDpiContext = SetThreadDpiAwarenessContext(DpiAwarenessPerMonitorV2);
        try
        {
            return call();
        }
        finally
        {
            SetThreadDpiAwarenessContext(previousDpiContext);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public int Length;
        public int Flags;
        public int ShowCmd;
        public Point MinPosition;
        public Point MaxPosition;
        public Rect NormalPosition;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowPlacement(IntPtr hWnd, ref WindowPlacement lpwndpl);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPlacement(IntPtr hWnd, ref WindowPlacement lpwndpl);

    [DllImport("user32.dll")]
    private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);
}
