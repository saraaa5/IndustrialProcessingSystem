using IndustrialProcessingSystem.Application.Services;
using IndustrialProcessingSystem.Infrastructure.Data;
using IndustrialProcessingSystem.Domain.Models;
using IndustrialProcessingSystem.Domain.Enums;

class Program
{
    private static ProcessingSystem _system;
    private static ReportManager _reportManager;
    private static bool _keepRunning = true;
    // static int generatorThreads = 3;

    static async Task Main(string[] args)
    {
        try
        {
            var loader = new ConfigLoader();
            var config = loader.LoadConfig("SystemConfig.xml");
            _system = new ProcessingSystem(config.workerCount, config.maxQueueSize);
            _reportManager = new ReportManager(_system);

            _system.JobCompleted += (job, res, dur) => Console.WriteLine($"[OK] job {job.Id} done in {dur:F2}ms");
            _system.JobFailed += (job, msg) => { Console.WriteLine($"[FAIL] job {job.Id}: {msg}"); };

            foreach (var job in config.initalJobs)
            {
                _system.Submit(job);
            }

            var reportTimer = new System.Timers.Timer(60000);
            reportTimer.Elapsed += (s, e) => _reportManager.GenerateXmlReport();
            reportTimer.AutoReset = true;
            reportTimer.Enabled = true;

            for (int i = 0; i < config.workerCount; i++)
            {
                int threadId = i;
                _ = Task.Run(() => JobGenerator(threadId));
            }

            // wait for esc without blocking 
            while (_keepRunning)
            {
                if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Escape)
                {
                    _keepRunning = false;
                }
                await Task.Delay(100);
            }
            Console.WriteLine("\n=== END ===");

            var topJobs = _system.GetTopJobs(3).ToList();

            Console.WriteLine("\n--- TOP 3 REMAINING JOBS ---");
            if (!topJobs.Any())
            {
                Console.WriteLine("all jobs are processed.");
            }
            else
            {
                foreach (var job in topJobs)
                {
                    Console.WriteLine($"ID: {job.Id.ToString()}|" +
                                      $"type: {job.Type} | " +
                                      $"priority: {job.Priority}");
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    private static async Task JobGenerator(int id)
    {
        Random rnd = new Random();
        while (_keepRunning)
        {
            try
            {
                var type = rnd.Next(0, 2) == 0 ? JobType.Prime : JobType.IO;
                var priority = rnd.Next(1, 4);
                string payload = type == JobType.Prime
                                ? $"numbers:{rnd.Next(10000, 50000)},threads:{rnd.Next(1, 5)}"
                                : $"delay:{rnd.Next(500, 3000)}";
                var job = new Job(type, payload, priority);
                _system.Submit(job);

                await Task.Delay(rnd.Next(1000, 3000));
            }
            catch (InvalidOperationException)
            {
                // queue is full, wait, ko ceka taj doceka
                await Task.Delay(1000);
            }
            catch (Exception e)
            {
                Console.WriteLine($"error {id}: {e.Message}");
            }
        }
    }
}