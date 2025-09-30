using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog.Extensions.Logging;

namespace Veeam_test_task_C_Zacharska
{
    class Program
    {
        static async Task Main(string[] args)
        {
            if (!ValidateArguments(args, out long interval))
            {
                return;
            }

            var serviceProvider = BuildServiceProvider(args);

            var sourcePath = args[0];
            var replicaPath = args[1];
            await SynchronizeFoldersPeriodically
            (
                serviceProvider,
                TimeSpan.FromSeconds(interval),
                CancellationToken.None,
                sourcePath,
                replicaPath
            );
        }

        private static bool ValidateArguments(string[] args, out long interval)
        {
            interval = 0;
            if (args.Length != 4)
            {
                Console.WriteLine("Invalid program arguments. Should be: <source_dir> <replica_dir> <log_file> <interval [seconds]>");
                return false;
            }

            if (!Directory.Exists(args[0]))
            {
                Console.WriteLine("Source directory doesn't exist");
                return false;
            }

            if (!Directory.CreateDirectory(args[1]).Exists)
            {
                Console.WriteLine("Replica directory is invalid");
                return false;
            }

            if (!IsFilePathCorrect(args[2]))
            {
                Console.WriteLine("Logfile is not created");
                return false;
            }

            if (args[0] == args[1])
            {
                Console.WriteLine("Replica directory and source directory have the same path");
                return false;
            }

            if (args[1].Contains(args[0]) || args[0].Contains(args[1]))
            {
                Console.WriteLine("Replica directory or source directory cannot be subdirectory of each other");
                return false;
            }

            if (long.TryParse(args[3], out interval) && interval <= 0)
            {
                Console.WriteLine("interval is not correct number.");
                return false;
            }

            return true;
        }

        private static IHost BuildServiceProvider(string[] args)
        {
            // Using Dependency Injection for such a small application is kind of overkill, however it could be useful if the application grew
            HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
            AddLogger(args[2], builder);
            builder.Services.AddTransient<IFolderSynchronizator, FolderSynchronizator>();
            IHost serviceProvider = builder.Build();
            return serviceProvider;
        }

        private static bool IsFilePathCorrect(string filePath)
        {
            try
            {
                using var _ = File.Open(filePath, FileMode.OpenOrCreate);
                return true;
            }
            catch(Exception)
            {
                return false;
            }
        }

        private static void AddLogger(string logFile, HostApplicationBuilder builder)
        {
            var config = new NLog.Config.LoggingConfiguration();
            var logfile = new NLog.Targets.FileTarget("logfile") { FileName = logFile };
            var logconsole = new NLog.Targets.ConsoleTarget("logconsole");

            config.AddRule(NLog.LogLevel.Info, NLog.LogLevel.Fatal, logconsole);
            config.AddRule(NLog.LogLevel.Debug, NLog.LogLevel.Fatal, logfile);

            builder.Logging.ClearProviders();
            builder.Logging.AddNLog(config);
        }

        static async Task SynchronizeFoldersPeriodically(IHost serviecProvider, TimeSpan interval, CancellationToken cancellationToken, String sourcePath, String replicaPath)
        {
            var logger = serviecProvider.Services.GetService<ILogger<IFolderSynchronizator>>();

            var timer = new PeriodicTimer(interval);
            while (true)
            {
                try
                {
                    logger!.LogInformation("Start folder synchronization...");
                    var folderSynchronizator = serviecProvider.Services.GetService<IFolderSynchronizator>();
                    folderSynchronizator!
                        .SynchronizeFolders(new DirectoryInfo(sourcePath), new DirectoryInfo(replicaPath));
                    await timer.WaitForNextTickAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    logger!.LogError(ex, "Error while synchronization");
                }
            }
        }   
    }
}
