using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The microphones of this computer, and which one is used. Looking them up turns none of them on.</summary>
    public static class DMMicrophones
    {
        /// <summary>For pictures of the settings: these instead of the real ones; the first is the default.</summary>
        public static string[] Pretend { get; set; }

        /// <summary>Checks and tests never turn a real microphone on.</summary>
        public static bool MayRecord => !Application.isBatchMode && !DMArgs.IsAutomated;

        public static string[] Names => Pretend ?? Microphone.devices;

        /// <summary>The one chosen in Windows; null when that cannot be told.</summary>
        public static string DefaultName => Pretend != null ? Pretend[0] : FullName(ChosenInWindows(), Microphone.devices);

        /// <summary>The one to use: the saved one while it is plugged in, otherwise the default (null when Unity has to pick it).</summary>
        public static string Pick(string saved) => !string.IsNullOrEmpty(saved) && Array.IndexOf(Names, saved) >= 0 ? saved : DefaultName;

        /// <summary>Windows' older sound functions cut names off after 31 letters and put spaces elsewhere.</summary>
        public static string FullName(string start, IEnumerable<string> names)
        {
            if (!string.IsNullOrEmpty(start))
            {
                foreach (string name in names)
                {
                    if (name.Replace(" ", string.Empty).StartsWith(start.Replace(" ", string.Empty), StringComparison.Ordinal))
                    {
                        return name;
                    }
                }
            }
            return null;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        const uint PreferredDevice = 0x2015;
        static readonly IntPtr AnyDevice = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct InputCaps
        {
            public ushort Maker;
            public ushort Product;
            public uint Version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
            public uint Formats;
            public ushort Channels;
            public ushort Reserved;
        }

        [DllImport("winmm.dll")]
        static extern int waveInMessage(IntPtr device, uint message, out uint first, out uint second);

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int waveInGetDevCapsW(IntPtr device, out InputCaps caps, int size);

        static string ChosenInWindows() => waveInMessage(AnyDevice, PreferredDevice, out uint id, out _) == 0 && id != uint.MaxValue
            && waveInGetDevCapsW(new IntPtr((int)id), out InputCaps caps, Marshal.SizeOf<InputCaps>()) == 0 ? caps.Name : null;
#else
        static string ChosenInWindows() => null;
#endif
    }
}
