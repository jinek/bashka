using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Scoping;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class LocalSystemShellConnection : BaseObject, IShellConnection, IDisposable
{
    /// <summary>
    ///     <see cref="Win32Exception.NativeErrorCode" /> of a program which is not found: ENOENT of Linux and macOS,
    ///     ERROR_FILE_NOT_FOUND of Windows
    /// </summary>
    private const int ProgramNotFound = 2;

    private readonly object _lock = new();
    private readonly Process _shellProcess;

    public LocalSystemShellConnection() : this(OperatingSystem.IsWindows()
        ? PowerShellExecutor.PowerShellKey
        : BashExecutor.BashKey)
    {
    }

    /// <param name="scriptExecutorKey">Key of <see cref="IScriptExecutor" /> whose shell is started</param>
    /// <exception cref="UserErrorException">The shell is not installed or does not start</exception>
    public LocalSystemShellConnection(string scriptExecutorKey)
    {
        var encoding = new UTF8Encoding(false);
        var startInfo = new ProcessStartInfo
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = encoding,
            StandardOutputEncoding = encoding,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        IReadOnlyList<string> fileNames;
        if (scriptExecutorKey == PowerShellExecutor.PowerShellKey)
        {
            fileNames = PowerShellExecutor.Executables;
            startInfo.Arguments = PowerShellExecutor.Arguments;
            // otherwise the console prints terminal control sequences into the output
            startInfo.Environment["TERM"] = "dumb";
        }
        else
        {
            fileNames = ["/bin/bash"];
        }

        _shellProcess = StartFirstInstalled(startInfo, fileNames);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public IEnumerable<string> PrepareExecution(string command, string parameter)
    {
        lock (_lock)
        {
            string buffer = command + " " + parameter;
            //Debug.WriteLine("> " + buffer);
            _shellProcess.StandardInput.WriteLine(buffer);

            while (_shellProcess.StandardOutput.ReadLine() is { } line)
                //Debug.WriteLine("< " + line);
                yield return line;
        }
    }

    public string Title => "▸Local system◂";

    public byte MessageIdHitCount => 1;

    public bool IsEquivalentTo(object another)
    {
        return another is LocalSystemShellConnection;
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
            lock (_lock)
            {
                _shellProcess.Dispose();
            }
    }

    /// <exception cref="UserErrorException">
    ///     None of <paramref name="fileNames" /> is installed, or the one found does not start
    /// </exception>
    private static Process StartFirstInstalled(ProcessStartInfo startInfo, IReadOnlyList<string> fileNames)
    {
        string error = string.Empty;
        foreach (string fileName in fileNames)
        {
            startInfo.FileName = fileName;
            var process = new Process { StartInfo = startInfo };
            try
            {
                process.Start();
                return process;
            }
            catch (Win32Exception exception)
            {
                process.Dispose();
                if (exception.NativeErrorCode != ProgramNotFound)
                    throw new UserErrorException(exception.Message);
                error = exception.Message;
            }
        }

        throw new UserErrorException($"{string.Join(" or ", fileNames)} must be installed: {error}");
    }
}