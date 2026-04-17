using System.Collections.Concurrent;
using IndustrialProcessingSystem.Application.Services;
using IndustrialProcessingSystem.Domain.Enums;
using IndustrialProcessingSystem.Domain.Models;
using IndustrialProcessingSystem.Infrastructure.Serialization;

namespace IndustrialProcessingSystem.Infrastructure.Data
{
    public class ReportManager
    {
        private readonly string _logPath = "SystemLog.txt";
        private readonly string _reportDir = "Reports";
        private int _reportCount = 0;
        private readonly ConcurrentBag<ProcessedJobInfo> _history = new();
        private readonly ProcessingSystem _system;
        private List<Job> _processedJobs = new List<Job>();
        private List<Job> _failedJobs = new List<Job>();

        public class ProcessedJobInfo
        {
            public Job Job { get; set; }
            public string Status { get; set; }
            public DateTime Timestamp { get; set; }
            public double Duration { get; set; }
        }

        public ReportManager(ProcessingSystem system)
        {
            _system = system;
            if (!Directory.Exists(_reportDir))
            {
                Directory.CreateDirectory(_reportDir);
            }
            _system.JobCompleted += (job, result, duration) => Task.Run(() => LogAsync(DateTime.Now, "SUCCESS", job, result, duration));
            _system.JobFailed += (job, message) => Task.Run(() => LogAsync(DateTime.Now, "FAILED", job, 0, 0.0, message));

        }

        private async Task LogAsync(DateTime time, string status, Job job, int result, double duration = 0.0, string message = "")
        {
            string eventLine = $"[{time:HH:mm:ss}] [{status}] Job: {(job.Id)} Result: {result} {message}\n";
            await File.AppendAllTextAsync(_logPath, eventLine);
            _history.Add(new ProcessedJobInfo
            {
                Job = job,
                Status = status,
                Timestamp = time,
                Duration = duration
            });
        }

        public void GenerateXmlReport()
        {
            var now = DateTime.Now;
            var lastMinuteData = _history.Where(x => x.Timestamp > now.AddMinutes(-1)).ToList();
            var reportData = new GlobalReport
            {
                Timestamp = now,
                JobsByType = lastMinuteData
                    .GroupBy(x => x.Job.Type)
                    .Select(g => new TypeStat { Type = g.Key.ToString(), Count = g.Count(), AverageDuration = g.Average(x => x.Duration) }).ToList(),
                FailedJobs = lastMinuteData
                    .Where(x => x.Status == "FAILED" || x.Status == "ABORT")
                    .GroupBy(x => x.Job.Type)
                    .Select(g => new TypeStat { Type = g.Key.ToString(), Count = g.Count() })
                    .OrderBy(x => x.Type).ToList()
            };

            string fileName = Path.Combine(_reportDir, $"report_{_reportCount}.xml");
            XMLHelper.SaveToXml(reportData, fileName);
            _reportCount = (_reportCount + 1) % 10;
        }

        public class GlobalReport 
        { 
            public DateTime Timestamp {  get; set; }
            public required List<TypeStat> JobsByType { get; set; }
            public required List<TypeStat> FailedJobs { get; set; }
        }
        public class TypeStat
        { 
            public required string Type {  get; set; }
            public int Count {get; set;}
            public double AverageDuration { get; set; }
        }
    }
}
