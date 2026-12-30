using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
namespace StepNote;

// Only the non-secret profile is serialized. Credential targets also bind the exact endpoint
// (including its path) so changing a profile cannot silently forward the key to a new site.
static class AiCredentials
{
    const uint Generic = 1;
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Credential
    {
        public uint Flags, Type;
        public string Target;
        public IntPtr Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint Size;
        public IntPtr Blob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes, Alias, UserName;
    }
    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool ReadNative(string target, uint type, uint flags, out IntPtr pointer);
    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool WriteNative(ref Credential credential, uint flags);
    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool DeleteNative(string target, uint type, uint flags);
    [DllImport("advapi32.dll", EntryPoint = "CredFree")]
    static extern void Free(IntPtr value);

    public static string Target(AiProfile p)
    {
        var location = p.Provider + "\n" + p.Endpoint().AbsoluteUri;
        return "StepNote/AI/" + Guid.ParseExact(p.Id, "N").ToString("N") + "/" +
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(location)));
    }
    public static string? Read(AiProfile p)
    {
        if (!ReadNative(Target(p), Generic, 0, out var ptr))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == 1168) return null;
            throw new Win32Exception(error);
        }
        try
        {
            var cred = Marshal.PtrToStructure<Credential>(ptr);
            return Marshal.PtrToStringUni(cred.Blob, checked((int)cred.Size / 2));
        }
        finally { Free(ptr); }
    }
    public static void Write(AiProfile p, string value)
    {
        if (value.Length is < 1 or > 1280 || value.Any(c => c <= 32 || c >= 127))
            throw new AiException("请检查 API Key 的长度、空格及字符。");
        var credential = new Credential { Type = Generic, Target = Target(p), Persist = 2,
            Size = (uint)value.Length * 2, Blob = Marshal.StringToCoTaskMemUni(value) };
        try
        {
            if (!WriteNative(ref credential, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        finally { Marshal.ZeroFreeCoTaskMemUnicode(credential.Blob); }
    }
    public static void Delete(AiProfile p)
    {
        if (!DeleteNative(Target(p), Generic, 0))
        {
            int error = Marshal.GetLastWin32Error();
            if (error != 1168) throw new Win32Exception(error);
        }
    }
}
