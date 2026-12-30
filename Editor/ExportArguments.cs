using System;

namespace KKMobile.UnityBuildExporter
{
    public sealed class ExportArguments
    {
        public int VersionCode { get; private set; }
        public string VersionName { get; private set; } = "0";
        public bool OverrideVersionAndEnvironment { get; private set; } = true;
        public bool IsProduction { get; private set; } = true;
        public bool IsProductionBackend { get; private set; } = true;

        internal static ExportArguments ReadCommandLine()
        {
            var settings = new ExportArguments();
            string versionCode = "0";
            string[] args = Environment.GetCommandLineArgs();

            for (int i = 0; i + 1 < args.Length; i++)
            {
                switch (args[i])
                {
                    case "-versionCode":
                        versionCode = args[i + 1];
                        break;
                    case "-versionName":
                        settings.VersionName = args[i + 1];
                        break;
                    case "-isCover":
                        settings.OverrideVersionAndEnvironment = args[i + 1] == "true";
                        break;
                    case "-envName":
                        settings.IsProduction = args[i + 1] == "Prod";
                        break;
                    case "-isNetProductEnv":
                        settings.IsProductionBackend = args[i + 1] == "Prod";
                        break;
                }
            }

            settings.VersionCode = int.Parse(versionCode);
            return settings;
        }
    }
}
