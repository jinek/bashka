using Bashka.Plugins.Core.Abstract.Surrounding;
using Bashka.Plugins.Core.Configuration;
using IniParser;
using IniParser.Exceptions;
using IniParser.Model;
using Renci.SshNet;
using Renci.SshNet.Common;

namespace Bashka.Plugins.Foundation.ShellInteraction;

public record SshConnectionSettings(string Host, int Port, string Username, string Password)
{
    private const string SectionName = "Connection";
    private const int DefaultPort = 22;

    /// <exception cref="UserErrorException">The file can't be parsed or a required value is missing</exception>
    public static SshConnectionSettings Load(string filePath)
    {
        string name = Path.GetFileNameWithoutExtension(filePath);
        KeyDataCollection keys;
        try
        {
            keys = Settings.Read(filePath)[SectionName];
        }
        catch (ParsingException exception)
        {
            throw new UserErrorException(
                $"Connection {name} can't be read, line {exception.LineNumber} is not 'Key = Value': {exception.LineValue}");
        }

        string host = Value("Host");
        string username = Value("Username");
        string portText = Value("Port");

        if (host.Length == 0)
            throw Misconfigured("Host is not set");
        if (username.Length == 0)
            throw Misconfigured("Username is not set");

        int port = DefaultPort;
        if (portText.Length > 0 && !(int.TryParse(portText, out port) && port is > 0 and <= ushort.MaxValue))
            throw Misconfigured($"Port must be a number from 1 to {ushort.MaxValue}, not '{portText}'");

        return new SshConnectionSettings(host, port, username, keys["Password"] ?? string.Empty);

        string Value(string key)
        {
            return keys[key]?.Trim() ?? string.Empty;
        }

        UserErrorException Misconfigured(string problem)
        {
            return new UserErrorException($"{problem} in connection {name}, edit it with F4");
        }
    }

    public static void CreateDefault(string filePath)
    {
        var iniData = new IniData();
        iniData[SectionName]["Host"] = string.Empty;
        iniData[SectionName]["Port"] = DefaultPort.ToString();
        iniData[SectionName]["Username"] = string.Empty;
        iniData[SectionName]["Password"] = string.Empty;
        new FileIniDataParser().WriteFile(filePath, iniData);
    }

    public ConnectionInfo ToConnectionInfo()
    {
        // servers authenticating with PAM ask for the password interactively instead of accepting the password method
        var keyboardInteractive = new KeyboardInteractiveAuthenticationMethod(Username);
        keyboardInteractive.AuthenticationPrompt += (_, args) =>
        {
            foreach (AuthenticationPrompt prompt in args.Prompts)
                prompt.Response = Password;
        };

        return new ConnectionInfo(Host, Port, Username, new PasswordAuthenticationMethod(Username, Password),
            keyboardInteractive);
    }
}