namespace Asl3Saytime;

internal static class AppPaths
{
    public const string DefaultConfigFile = "/etc/asterisk/local/saytime.json";
    public const string DefaultSoundsDir = "/usr/local/share/asterisk/sounds/custom";
    public const string DefaultRuntimeDir = "/var/lib/asterisk/asl3-saytime";
    public const string AsteriskCli = "/usr/sbin/asterisk";
    public const string ConfigEnvironmentVariable = "SAYTIME_CONFIG";
}
