using System.Runtime.InteropServices;
using UnityEngine;

namespace ModLoader.Mod.SelfTest;

/// <summary>Presses real keys and mouse buttons through Windows, so the tests take the same path as a player.</summary>
internal static class WindowsInput
{
    private const uint KeyUp = 0x2;
    private const uint Move = 0x1;
    private const uint LeftDown = 0x2;
    private const uint LeftUp = 0x4;
    private const uint Wheel = 0x800;

    public static void Key(byte virtualKey, bool isDown)
    {
        // Unity reads the scan code and ignores the virtual key.
        byte scanCode = (byte)MapVirtualKey(virtualKey, mapType: 0);
        keybd_event(virtualKey, scanCode, isDown ? 0 : KeyUp, 0);
    }

    public static void MoveMouse(Vector2 gamePixel)
    {
        IntPtr window = GetForegroundWindow();
        GetClientRect(window, out Bounds client);

        // Windows may use a different scale than the game's pixels.
        var point = new Point
        {
            X = (int)(gamePixel.x * client.Right / Screen.width),
            Y = (int)(gamePixel.y * client.Bottom / Screen.height),
        };
        ClientToScreen(window, ref point);
        SetCursorPos(point.X, point.Y);

        // The game only notices the new position when the mouse also moves, so move it by one pixel.
        mouse_event(Move, 1, 0, 0, 0);
    }

    public static void MouseButton(bool isDown)
    {
        mouse_event(isDown ? LeftDown : LeftUp, 0, 0, 0, 0);
    }

    public static void Scroll(bool isUp)
    {
        const int OneStep = 120;
        mouse_event(Wheel, 0, 0, isUp ? OneStep : -OneStep, 0);
    }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, nuint extra);

    [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
    private static extern uint MapVirtualKey(uint code, uint mapType);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, int x, int y, int data, nuint extra);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr window, out Bounds bounds);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr window, ref Point point);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bounds
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
