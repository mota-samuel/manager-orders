using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace TiuDri.Infrastructure.Impressao;

/// <summary>
/// Envia bytes "crus" (RAW) para uma impressora instalada no Windows, sem passar pelo
/// desenho do driver. É assim que a TM-T20X ligada por USB recebe os comandos ESC/POS.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WindowsRaw
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private class DocInfo1
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pDocName = "";
        [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)] public string pDataType = "RAW";
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PrinterInfo4
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pPrinterName;
        [MarshalAs(UnmanagedType.LPWStr)] public string pServerName;
        public uint Attributes;
    }

    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool OpenPrinter(string pPrinterName, out IntPtr phPrinter, IntPtr pDefault);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr hPrinter);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int StartDocPrinter(IntPtr hPrinter, int level, [In] DocInfo1 di);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr hPrinter);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr hPrinter);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr hPrinter);
    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr hPrinter, byte[] pBytes, int dwCount, out int dwWritten);
    [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumPrinters(int flags, string? name, int level, IntPtr pPrinterEnum, int cbBuf,
        out int pcbNeeded, out int pcReturned);

    private const int PrinterEnumLocal = 0x2, PrinterEnumConnections = 0x4;

    public static void Enviar(string impressora, string documento, byte[] dados)
    {
        if (!OpenPrinter(impressora.Normalize(), out var h, IntPtr.Zero))
            throw new InvalidOperationException($"Não foi possível abrir a impressora \"{impressora}\" ({new Win32Exception(Marshal.GetLastWin32Error()).Message}).");
        try
        {
            if (StartDocPrinter(h, 1, new DocInfo1 { pDocName = documento }) == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                StartPagePrinter(h);
                if (!WritePrinter(h, dados, dados.Length, out var escritos) || escritos != dados.Length)
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                EndPagePrinter(h);
            }
            finally { EndDocPrinter(h); }
        }
        finally { ClosePrinter(h); }
    }

    public static List<string> Listar()
    {
        const int flags = PrinterEnumLocal | PrinterEnumConnections;
        EnumPrinters(flags, null, 4, IntPtr.Zero, 0, out var necessario, out _);
        if (necessario == 0) return new();
        var buffer = Marshal.AllocHGlobal(necessario);
        try
        {
            if (!EnumPrinters(flags, null, 4, buffer, necessario, out _, out var qtd))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            var tamanho = Marshal.SizeOf<PrinterInfo4>();
            var nomes = new List<string>();
            for (var i = 0; i < qtd; i++)
                nomes.Add(Marshal.PtrToStructure<PrinterInfo4>(buffer + i * tamanho).pPrinterName);
            return nomes;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }
}
