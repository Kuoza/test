using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace Karst
{
    public class TabTip
    {
        [DllImport("user32.dll")]
        public static extern IntPtr FindWindow(String sClassName, String sAppName);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, int Msg, uint wParam, int lParam);

        static int WM_SYSCOMMAND = 274;
        static uint SC_CLOSE = 61536;

        private static void ShowKeyboard(uint type)
        {
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\TabletTip\1.7", "KeyboardLayoutPreference", (uint)type, RegistryValueKind.DWord);
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\TabletTip\1.7", "EdgeTargetDockedState", (uint)1, RegistryValueKind.DWord);
            Process.Start(@"C:\Program Files\Common Files\Microsoft Shared\ink\TabTip.exe");
        }

        public static void ShowKeyboard()
        {
            ShowKeyboard(0);
        }

        public static void ShowNumericKeyboard()
        {
            ShowKeyboard(1);
        }

        public static void HideKeyboard()
        {
            IntPtr KeyboardWnd = FindWindow("IPTip_Main_Window", null);
            PostMessage(KeyboardWnd, WM_SYSCOMMAND, SC_CLOSE, 0);

        }
    }
}
