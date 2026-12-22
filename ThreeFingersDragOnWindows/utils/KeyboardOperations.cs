using System;
using System.Runtime.InteropServices;

namespace ThreeFingersDragOnWindows.utils;

public static class KeyboardOperations {
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    private const ushort VK_LWIN = 0x5B;
    private const ushort VK_LSHIFT = 0xA0;
    private const ushort VK_S = 0x53;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    private static readonly int InputSize = Marshal.SizeOf<Input>();

    public static void SendScreenshotShortcut(){
        SendCombo(VK_LWIN, VK_LSHIFT, VK_S);
    }

    public static void SendCombo(params ushort[] virtualKeys){
        if(virtualKeys == null || virtualKeys.Length == 0) return;

        var inputs = new Input[virtualKeys.Length * 2];
        for(int i = 0; i < virtualKeys.Length; i++){
            inputs[i] = CreateKeyEvent(virtualKeys[i], keyUp: false);
        }
        for(int i = 0; i < virtualKeys.Length; i++){
            inputs[virtualKeys.Length + i] = CreateKeyEvent(virtualKeys[virtualKeys.Length - 1 - i], keyUp: true);
        }

        var sent = SendInput((uint) inputs.Length, inputs, InputSize);
        if(sent != inputs.Length){
            Console.WriteLine("Failed to send keyboard shortcut. Error code: " + Marshal.GetLastWin32Error());
        }
    }

    private static Input CreateKeyEvent(ushort virtualKey, bool keyUp){
        return new Input{
            type = INPUT_KEYBOARD,
            u = new InputUnion{
                ki = new KeyboardInput{
                    wVk = virtualKey,
                    wScan = (ushort) MapVirtualKey(virtualKey, 0),
                    dwFlags = keyUp ? KEYEVENTF_KEYUP : 0
                }
            }
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion {
        [FieldOffset(0)] public MouseInput mi;
        [FieldOffset(0)] public KeyboardInput ki;
        [FieldOffset(0)] public HardwareInput hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }
}
