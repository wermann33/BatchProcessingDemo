using Quartz;
using System;
using System.Threading.Tasks;

namespace BatchDemo;

// Quartz job that simply calls the processor's RunOnceAsync method.
public class AccessBatchJob : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        // Retrieve the processor instance from the job data map.
        var processor = (AccessLogBatchProcessor)context.MergedJobDataMap["processor"];

        Console.WriteLine($"[Quartz] Triggered at {DateTime.Now:HH:mm:ss}");
        await processor.RunOnceAsync();
    }
}
