using System.Xml.Linq;
using IndustrialProcessingSystem.Domain.Enums;
using IndustrialProcessingSystem.Domain.Models;

namespace IndustrialProcessingSystem.Infrastructure.Data
{
    public class ConfigLoader
    {
        public (int workerCount, int maxQueueSize, List<Job> initalJobs) LoadConfig(string path)
        {
            XDocument xmlData = XDocument.Load(path);

            int workers = int.Parse(xmlData.Root.Element("WorkerCount").Value); // direct children of root element
            int maxSize = int.Parse(xmlData.Root.Element("MaxQueueSize").Value);

            var jobs = (from job in xmlData.Descendants("Job") select new Job
                (
                (JobType)Enum.Parse(typeof(JobType), job.Attribute("Type").Value),
                job.Attribute("Payload").Value,
                int.Parse(job.Attribute("Priority").Value)
            )).ToList();

            return (workers, maxSize, jobs);

        }
    }
}
