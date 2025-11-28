using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Quartz;
using Quartz.Impl;
using BatchDemo;
using System.Xml.Linq; // for XML generation


// This demo console application supports three modes:
// 1) run-once  -> process files once and exit
// 2) loop      -> process files in a simple endless loop with a delay
// 3) quartz    -> schedule processing using Quartz + cron expression
internal class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Batch Demo (run-once | loop | quartz) ===");

        // Determine mode from first command-line argument (default: run-once)
        var mode = args.FirstOrDefault()?.ToLowerInvariant() ?? "run-once";
        Console.WriteLine($"Mode: {mode}");

        // Base directory is where the .exe is located (bin/Debug/net8.0/...)
        var basePath = AppContext.BaseDirectory;

        // Define folders relative to the executable (needs .env for example to be configurable)
        var inputFolder = Path.Combine(basePath, "input");
        var archiveFolder = Path.Combine(basePath, "archive");
        var errorFolder = Path.Combine(basePath, "error");
        var filePattern = "demo*.xml";

        Console.WriteLine($"Base path     : {basePath}");
        Console.WriteLine($"Input folder  : {inputFolder}");
        Console.WriteLine($"Archive folder: {archiveFolder}");
        Console.WriteLine($"Error folder  : {errorFolder}");
        Console.WriteLine();

        var processor = new AccessLogBatchProcessor(
            inputFolder,
            archiveFolder,
            errorFolder,
            filePattern);

        switch (mode)
        {
            case "run-once":
                await RunRunOnceAsync(processor);
                break;

            case "loop":
                await RunLoopAsync(processor, TimeSpan.FromSeconds(30));
                break;

            case "quartz":
                // For the demo we use a cron expression that fires every 10 seconds.
                // In a real project, this would be "0 0 1 * * ?" for 01:00 AM daily.
                var cron = "0/10 * * * * ?"; // every 10 seconds
                await RunQuartzAsync(processor, cron);
                break;

            case "gen":
                GenerateSampleFiles(inputFolder);
                break;

            default:
                Console.WriteLine("Unknown mode. Use: run-once | loop | quartz");
                break;
        }

        Console.WriteLine("Application finished. Press any key to close.");
        Console.ReadKey();
    }

    // Helper method to generate several different XML files into the input folder.
    private static void GenerateSampleFiles(string inputFolder)
    {
        Directory.CreateDirectory(inputFolder);

        Console.WriteLine("Generating sample XML files into:");
        Console.WriteLine(inputFolder);
        Console.WriteLine();

        var today = DateOnly.FromDateTime(DateTime.Today);

        // 1) create 3 VALID batch files
        for (int i = 0; i < 3; i++)
        {
            var batchDate = today.AddDays(-i); // today, yesterday, the day before

            // Use a timestamp to make each file name unique, so files in the archive
            // are not overwritten when we generate again.
            var stamp = DateTime.Now.ToString("HHmmssfff");
            var fileName = $"demo-{batchDate:yyyyMMdd}-{stamp}.xml";
            var fullPath = Path.Combine(inputFolder, fileName);

            // Create some fake entries
            var entries = new[]
            {
            new { DocumentId = Guid.NewGuid(), AccessCount = 5 + i },
            new { DocumentId = Guid.NewGuid(), AccessCount = 10 + i }
        };

            // Build the XML document (valid format)
            var xdoc = new XDocument(
                new XElement("accessLogBatch",
                    new XAttribute("batchDate", batchDate.ToString("yyyy-MM-dd")),
                    entries.Select(e =>
                        new XElement("entry",
                            new XAttribute("documentId", e.DocumentId),
                            new XAttribute("accessCount", e.AccessCount)
                        )
                    )
                )
            );

            xdoc.Save(fullPath);
            Console.WriteLine($"Created VALID file: {fileName}");
        }

        // 2) create ONE INVALID file on purpose to demonstrate error handling
        var invalidStamp = DateTime.Now.ToString("HHmmssfff");
        var invalidName = $"demo-invalid-{invalidStamp}.xml";
        var invalidPath = Path.Combine(inputFolder, invalidName);

        // This XML violates multiple validation rules:
        // - batchDate is not a valid date
        // - documentId is not a GUID
        // - accessCount is not an integer
        var invalidXml = new XDocument(
            new XElement("accessLogBatch",
                new XAttribute("batchDate", "NOT-A-DATE"),
                new XElement("entry",
                    new XAttribute("documentId", "NOT-A-GUID"),
                    new XAttribute("accessCount", "abc")
                )
            )
        );

        invalidXml.Save(invalidPath);
        Console.WriteLine($"Created INVALID file (should go to error): {invalidName}");

        Console.WriteLine();
        Console.WriteLine("Sample files generated.");
    }


    // Mode 1: run-once
    private static async Task RunRunOnceAsync(AccessLogBatchProcessor processor)
    {
        Console.WriteLine("Running batch ONCE...");
        Console.WriteLine();
        await processor.RunOnceAsync();
    }

    // Mode 2: simple endless loop with delay
    private static async Task RunLoopAsync(AccessLogBatchProcessor processor, TimeSpan delay)
    {
        Console.WriteLine($"Running in LOOP mode (interval: {delay.TotalSeconds} seconds).");
        Console.WriteLine("Press Ctrl+C to stop.");
        Console.WriteLine();

        while (true)
        {
            Console.WriteLine($"[Loop] Tick at {DateTime.Now:HH:mm:ss}");
            await processor.RunOnceAsync();
            await Task.Delay(delay);
        }
    }

    // Mode 3: Quartz scheduling with cron expression
    private static async Task RunQuartzAsync(AccessLogBatchProcessor processor, string cronExpression)
    {
        Console.WriteLine($"Running in QUARTZ mode (cron: {cronExpression}).");
        Console.WriteLine("Press Ctrl+C to stop.");
        Console.WriteLine();

        // Create a Quartz scheduler
        StdSchedulerFactory factory = new StdSchedulerFactory();
        var scheduler = await factory.GetScheduler();

        // Prepare job data so the job can access the processor instance
        var jobData = new JobDataMap { { "processor", processor } };

        // Define the job and tie it to our AccessBatchJob class
        var job = JobBuilder.Create<AccessBatchJob>()
            .WithIdentity("accessJob")
            .UsingJobData(jobData)
            .Build();

        // Create trigger based on the cron expression
        var trigger = TriggerBuilder.Create()
            .WithIdentity("accessTrigger")
            .WithCronSchedule(cronExpression)
            .Build();

        await scheduler.ScheduleJob(job, trigger);
        await scheduler.Start();

        // Keep application alive until user stops it (Ctrl+C or closing the window)
        await Task.Delay(-1);
    }
}
