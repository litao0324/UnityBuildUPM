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
        internal string ExportManifestPath { get; private set; }
        internal string ExportManifestId { get; private set; }

        public static ExportArguments ReadCommandLine()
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
            settings.ExportManifestPath = ReadManifestArgument(args, "-exportManifest");
            settings.ExportManifestId = ReadManifestArgument(args, "-exportManifestId");
            if ((settings.ExportManifestPath == null) != (settings.ExportManifestId == null))
            {
                throw new ArgumentException("-exportManifest and -exportManifestId must be supplied together.");
            }

            return settings;
        }

        private static string ReadManifestArgument(string[] args, string name)
        {
            int index = Array.LastIndexOf(args, name);
            if (index < 0)
            {
                return null;
            }

            if (index + 1 == args.Length || string.IsNullOrWhiteSpace(args[index + 1]) || args[index + 1][0] == '-')
            {
                throw new ArgumentException($"Missing value for {name}.");
            }

            return args[index + 1];
        }
    }
}
