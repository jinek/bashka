using System.Text;
using System.Text.RegularExpressions;
using Bashka.Plugins.Core.Abstract;
using Bashka.Plugins.Core.Abstract.Surrounding;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public class PowerShellExecutor : IScriptExecutor
{
    public const string PowerShellKey = "pwsh";

    /// <summary>
    ///     PowerShell 7, or else Windows PowerShell which comes with Windows
    /// </summary>
    internal static readonly IReadOnlyList<string> Executables = ["pwsh", "powershell"];

    /// <summary>
    ///     Commands are read from the input, with no prompts
    /// </summary>
    internal const string Arguments = "-NoLogo -NoProfile -NonInteractive -Command -";

    /// <summary>
    ///     Text to put between single quotes, which typographic quotes end too
    /// </summary>
    public static string EscapeSingleQuoted(string text)
    {
        return Regex.Replace(text, "['\u2018-\u201B]", "$0$0");
    }

    /// <exception cref="UserErrorException">The script failed, the message is its errors</exception>
    public IEnumerable<string> PrepareScriptExecution(IShellConnection shellConnection, string script)
    {
        string commandId = Guid.NewGuid().ToString();
        string errorId = Guid.NewGuid().ToString();
        // the script goes as base64, so it may span lines and contain any characters whatever the console encoding is
        string encodedScript = Convert.ToBase64String(Encoding.UTF8.GetBytes(script));
        // Windows PowerShell keeps the output encoding it was started with, so the lines go to the stream directly.
        // A failed .NET method is reported by its own message, without "Exception calling" PowerShell wraps it in
        string input =
            $$"""$__bashka_utf8 = [Text.UTF8Encoding]::new($false); [Console]::OutputEncoding = $__bashka_utf8; $ErrorActionPreference = 'Stop'; $global:LASTEXITCODE = 0; $__bashka_code = 0; $__bashka_output = [IO.StreamWriter]::new([Console]::OpenStandardOutput(), $__bashka_utf8); function __bashka_error($record) { $message = if ($record.Exception -is [Management.Automation.ExtendedTypeSystemException] -and $record.Exception.InnerException) { $record.Exception.InnerException.Message } else { "$record" }; $__bashka_output.WriteLine('{{errorId}}' + ($message -replace '\r?\n', ' ')) }; try { . ([ScriptBlock]::Create([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{{encodedScript}}')))) 2>&1 | ForEach-Object { if ($_ -is [Management.Automation.ErrorRecord]) { $__bashka_code = 1; __bashka_error $_ } else { $__bashka_output.WriteLine("$_") } } } catch { $__bashka_code = 1; __bashka_error $_ }; if ($__bashka_code -eq 0 -and $LASTEXITCODE) { $__bashka_code = $LASTEXITCODE }; $__bashka_output.WriteLine('{{commandId}} ' + $__bashka_code); $__bashka_output.Dispose()""";

        return ShellHelper.ReadScriptOutput(shellConnection, script, input, commandId, errorId);
    }

    public bool CanExecute(IShellConnection shellConnection)
    {
        return ShellHelper.EchoPowerShellEdition(shellConnection) is "Core" or "Desktop";
    }

    public bool CanExecuteBackend(Type scriptExecutorType)
    {
        return GetType().IsAssignableTo(scriptExecutorType);
    }
}