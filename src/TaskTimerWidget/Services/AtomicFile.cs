using System.Text;
using Serilog;

namespace TaskTimerWidget.Services
{
    /// <summary>
    /// Writes a file so that a shutdown or power loss in the middle of the write leaves either the old or the new
    /// content, never a cut-off file: the content goes to a temporary file, is flushed to the disk and then replaces
    /// the file. The replaced content is kept as the backup (<see cref="BackupPathOf"/>).
    /// </summary>
    public static class AtomicFile
    {
        private static readonly Encoding Utf8WithoutBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>Path of the previous version of <paramref name="path"/>.</summary>
        public static string BackupPathOf(string path) => path + ".bak";

        /// <summary>Replaces the content of <paramref name="path"/> with <paramref name="contents"/>.</summary>
        public static void WriteAllText(string path, string contents)
        {
            var temporaryPath = path + ".tmp";
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = Utf8WithoutBom.GetBytes(contents);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }

            if (!File.Exists(path))
            {
                File.Move(temporaryPath, path);
                return;
            }

            try
            {
                File.Replace(temporaryPath, path, BackupPathOf(path), ignoreMetadataErrors: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
            {
                // Some file systems do not support replacing; copying the backup first and then moving the new file
                // over the old one still never leaves a cut-off file.
                Log.Warning(ex, "Replacing {Path} failed; copying the backup and moving the new file instead", path);
                File.Copy(path, BackupPathOf(path), overwrite: true);
                File.Move(temporaryPath, path, overwrite: true);
            }
        }
    }
}
