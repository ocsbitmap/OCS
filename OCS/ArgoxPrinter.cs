using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;

namespace OCS
{
    /// <summary>
    /// Sends raw PPLA/DPL command text to an Argox IX4-250 label printer over USB.
    ///
    /// How it works: Windows installs the USB printer as a print queue (driver = Generic /
    /// Argox). "Connecting" = OpenPrinter on that queue, "printing" = a RAW spool job with the
    /// command bytes (the printer's own language, no rendering), "disconnecting" = ClosePrinter.
    /// After EndDocPrinter the job status is polled until it leaves the queue (printed) or the
    /// timeout expires (printer offline / USB unplugged -> job stays stuck in the queue).
    /// </summary>
    public static class ArgoxPrinter
    {
        public sealed record PrintResult(bool Success, string Message);

        public const int TimeoutSeconds = 15;

        /// <summary>Finds the installed print queue for the Argox IX4-250 (null if not installed).</summary>
        public static string? FindPrinter()
        {
            foreach (string name in PrinterSettings.InstalledPrinters)
            {
                if (name.Contains("Argox", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("IX4", StringComparison.OrdinalIgnoreCase))
                    return name;
            }
            return null;
        }

        /// <summary>
        /// Connects, prints the command lines as one RAW job, disconnects.
        /// Returns Success=false with a reason on any failure or when the job does not
        /// leave the queue within <paramref name="timeout"/>.
        /// </summary>
        public static Task<PrintResult> PrintLabelAsync(IEnumerable<string> commandLines, TimeSpan timeout,
                                                        string? printerName = null)
            => Task.Run(() => Print(commandLines, timeout, printerName));

        private static PrintResult Print(IEnumerable<string> commandLines, TimeSpan timeout, string? printerName)
        {
            printerName ??= FindPrinter();
            if (printerName == null)
                return new PrintResult(false, "No Argox/IX4 printer found in Windows printers.");

            var data = Encoding.Latin1.GetBytes(string.Join("\r\n", commandLines) + "\r\n");

            // --- connect -------------------------------------------------------
            if (!OpenPrinter(printerName, out var hPrinter, IntPtr.Zero))
                return new PrintResult(false,
                    $"Cannot open printer '{printerName}' (Win32 error {Marshal.GetLastWin32Error()}). " +
                    "Is it connected and online?");
            try
            {
                var doc = new DOC_INFO_1
                {
                    pDocName = $"OCS carton label {DateTime.Now:HH:mm:ss}",
                    pOutputFile = null,          // null = the printer itself
                    pDataType = "RAW"           // send PPLA/DPL bytes untouched
                };
                int jobId = StartDocPrinter(hPrinter, 1, ref doc);
                if (jobId <= 0)
                    return new PrintResult(false,
                        $"StartDocPrinter failed (Win32 error {Marshal.GetLastWin32Error()}).");

                try
                {
                    // --- print -----------------------------------------------------
                    if (!StartPagePrinter(hPrinter))
                        return new PrintResult(false, $"StartPagePrinter failed (Win32 error {Marshal.GetLastWin32Error()}).");
                    if (!WritePrinter(hPrinter, data, data.Length, out int written) || written != data.Length)
                    {
                        AbortPrinter(hPrinter);
                        return new PrintResult(false,
                            $"WritePrinter sent {written}/{data.Length} bytes (Win32 error {Marshal.GetLastWin32Error()}).");
                    }
                    EndPagePrinter(hPrinter);
                    EndDocPrinter(hPrinter);

                    // --- wait until the job actually leaves the queue ---------------
                    var deadline = DateTime.UtcNow + timeout;
                    int lastStatus = 0;
                    while (DateTime.UtcNow < deadline)
                    {
                        if (!QueryJobStatus(hPrinter, jobId, out int status))
                            return new PrintResult(true, $"Job {jobId} printed on '{printerName}' ({data.Length} bytes).");
                        lastStatus = status;
                        Thread.Sleep(400);
                    }
                    AbortPrinter(hPrinter);   // leave the job queued but stop waiting
                    return new PrintResult(false,
                        $"Timeout after {timeout.TotalSeconds:0}s: job {jobId} is still in the queue" +
                        $" (status 0x{lastStatus:X}). Printer offline or USB not connected?");
                }
                catch (Exception ex)
                {
                    AbortPrinter(hPrinter);
                    return new PrintResult(false, "Print failed: " + ex.Message);
                }
            }
            finally
            {
                // --- disconnect ----------------------------------------------------
                ClosePrinter(hPrinter);
            }
        }

        /// <summary>False when the job is no longer in the queue (= done). Otherwise its status bits.</summary>
        private static bool QueryJobStatus(IntPtr hPrinter, int jobId, out int status)
        {
            status = 0;
            // JOB_INFO_1: Status is an int right after JobId + 5 pointers.
            int statusOffset = 4 + 5 * IntPtr.Size;
            var buf = Marshal.AllocHGlobal(4096);
            try
            {
                if (GetJob(hPrinter, jobId, 1, buf, 4096, out _))
                {
                    status = Marshal.ReadInt32(buf, statusOffset);
                    return true;
                }
                int err = Marshal.GetLastWin32Error();
                if (err == ERROR_INSUFFICIENT_BUFFER) return true;   // job exists, couldn't read status
                return false;                                        // job gone -> printed
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        // ---- Win32 spooler (winspool.drv) --------------------------------------

        private const int ERROR_INSUFFICIENT_BUFFER = 122;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DOC_INFO_1
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
            [MarshalAs(UnmanagedType.LPWStr)] public string pDataType;
        }

        [DllImport("winspool.Drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.Drv", EntryPoint = "ClosePrinter", SetLastError = true)]
        private static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern int StartDocPrinter(IntPtr hPrinter, int level, ref DOC_INFO_1 di);

        [DllImport("winspool.Drv", EntryPoint = "EndDocPrinter", SetLastError = true)]
        private static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "AbortPrinter", SetLastError = true)]
        private static extern bool AbortPrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "StartPagePrinter", SetLastError = true)]
        private static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "EndPagePrinter", SetLastError = true)]
        private static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.Drv", EntryPoint = "WritePrinter", SetLastError = true)]
        private static extern bool WritePrinter(IntPtr hPrinter, byte[] pBytes, int dwCount, out int dwWritten);

        [DllImport("winspool.Drv", EntryPoint = "GetJobW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool GetJob(IntPtr hPrinter, int jobId, int level, IntPtr pData, int cb, out int needed);
    }
}
