namespace UserExtensionManager.Core;

public class Config
{
    public string OmmIp { get; set; }
    public int OmmPort { get; set; }
    public bool OmmUseSsl { get; set; }
    public string OmmUsername { get; set; }
    public string OmmPassword { get; set; }
    public int LogLevel { get; set; }
    public bool LogToConsole { get; set; }
    public bool LogToFile { get; set; }
    public string LogFileName { get; set; }

    public Config()
    {
        // TODO: read this from a config file
        OmmIp = "127.0.0.1";
        OmmPort = 12622;
        OmmUseSsl = true;
        OmmUsername = "omm";
        OmmPassword = "omm";
        LogLevel = 9;
        LogToConsole = true;
        LogToFile = true;
        LogFileName = "userextensionmanager.log";
    }
}
