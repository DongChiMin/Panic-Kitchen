#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace DongChiMin.Shared
{
    /// <summary>
    /// Hộp thoại chọn file của Windows, dùng cho bản build PC (NativeFilePicker chỉ hỗ trợ Editor/Android/iOS).
    /// </summary>
    public static class WindowsFileDialog
    {
        private const int MaxPathChars = 4096;
        private const int OFN_HIDEREADONLY = 0x00000004;
        private const int OFN_NOCHANGEDIR = 0x00000008; // không đổi thư mục làm việc của game
        private const int OFN_PATHMUSTEXIST = 0x00000800;
        private const int OFN_FILEMUSTEXIST = 0x00001000;
        private const int OFN_EXPLORER = 0x00080000;

        /// <summary>
        /// Gọi từ main thread. Hộp thoại chạy ở thread riêng để game (và kết nối mạng) không bị đứng.
        /// Trả null nếu người dùng hủy.
        /// </summary>
        /// <param name="filterName">Tên bộ lọc, vd "Images".</param>
        /// <param name="patterns">Đuôi file, cách nhau bằng ';', vd "*.png;*.jpg".</param>
        public static Task<string> OpenFileAsync(string title, string filterName, string patterns)
        {
            IntPtr owner = GetActiveWindow(); // phải lấy ở main thread
            var result = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            var thread = new Thread(() =>
            {
                try { result.SetResult(Show(owner, title, filterName, patterns)); }
                catch (Exception ex) { result.SetException(ex); }
            }) { IsBackground = true, Name = "WindowsFileDialog" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            return result.Task;
        }

        private static string Show(IntPtr owner, string title, string filterName, string patterns)
        {
            IntPtr buffer = Marshal.AllocHGlobal(MaxPathChars * sizeof(char));
            try
            {
                Marshal.WriteInt16(buffer, 0); // chuỗi rỗng: không điền sẵn tên file
                var ofn = new OpenFileName
                {
                    structSize = Marshal.SizeOf(typeof(OpenFileName)),
                    owner = owner,
                    filter = $"{filterName} ({patterns})\0{patterns}\0\0",
                    filterIndex = 1,
                    file = buffer,
                    maxFile = MaxPathChars,
                    title = title,
                    flags = OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR | OFN_HIDEREADONLY
                };

                if (GetOpenFileName(ref ofn)) return Marshal.PtrToStringUni(buffer);

                int error = CommDlgExtendedError(); // 0 = người dùng bấm hủy
                if (error != 0) throw new InvalidOperationException($"GetOpenFileName failed (0x{error:X}).");
                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int structSize;
            public IntPtr owner;
            public IntPtr instance;
            [MarshalAs(UnmanagedType.LPWStr)] public string filter;
            public IntPtr customFilter;
            public int maxCustomFilter;
            public int filterIndex;
            public IntPtr file;
            public int maxFile;
            public IntPtr fileTitle;
            public int maxFileTitle;
            [MarshalAs(UnmanagedType.LPWStr)] public string initialDir;
            [MarshalAs(UnmanagedType.LPWStr)] public string title;
            public int flags;
            public short fileOffset;
            public short fileExtension;
            [MarshalAs(UnmanagedType.LPWStr)] public string defExt;
            public IntPtr custData;
            public IntPtr hook;
            [MarshalAs(UnmanagedType.LPWStr)] public string templateName;
            public IntPtr reservedPtr;
            public int reservedInt;
            public int flagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileName(ref OpenFileName ofn);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern int CommDlgExtendedError();

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetActiveWindow();
    }
}
#endif
