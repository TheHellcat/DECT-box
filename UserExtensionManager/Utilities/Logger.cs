using System.Diagnostics;
using System.Reflection;

namespace UserExtensionManager.Utilities;

public class Logger
{
    public const int LogLevelNone = 0;
    public const int LogLevelError = 1;
    public const int LogLevelWarning = 2;
    public const int LogLevelInfo = 3;
    public const int LogLevelDebug = 9;

    public int LogLevel { get; set; } = 1;
    public bool LogToConsole { get; set; } = true;
    public bool LogToFile { get; set; } = true;
    public string LogFileName { get; set; } = "log.log";
    private Dictionary<string, string> _knownModules;

    public Logger()
    {
        _knownModules = new Dictionary<string, string>();
    }

    public void Log(int logLevel, string message, bool noModuleNameLookup = false)
    {
        string logTimeStamp;
        string logLevelStamp;
        string logLine;
        string moduleName = "";

        if (logLevel <= this.LogLevel)
        {
            logTimeStamp = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "]";
            logLevelStamp = "[" + logLevel + "]";

            if (!noModuleNameLookup)
            {
                moduleName = this.GetCallingModuleName();
            }

            logLine = logLevelStamp + logTimeStamp + moduleName + " " + message;

            if (this.LogToConsole)
            {
                Console.WriteLine(logLine);
            }

            if (this.LogToFile)
            {
                File.AppendAllText(this.LogFileName, logLine + Environment.NewLine);
            }
        }
    }

    public void AddModuleClassNameMapping(string moduleFqcn, string moduleName)
    {
        this._knownModules.Add(moduleFqcn, moduleName);
    }

    private string GetCallingModuleName()
    {
        StackTrace stackTrace = new StackTrace();
        StackFrame? callingFrame = stackTrace.GetFrame(2);
        MethodBase? callingMethod = callingFrame?.GetMethod();
        Type? callingClass = callingMethod?.DeclaringType;
        string[]? fqcn = callingClass?.FullName?.Split("+");
        string? knownModuleName;
        string moduleName = "";

        if( fqcn != null )
        {
            if (this._knownModules.TryGetValue(fqcn[0], out knownModuleName))
            {
                moduleName = "[" + knownModuleName + "]";
            }
        }

        return moduleName;
    }
}
