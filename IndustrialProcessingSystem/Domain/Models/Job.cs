using IndustrialProcessingSystem.Domain.Enums;

namespace IndustrialProcessingSystem.Domain.Models
{
    public class Job
    {
        public Guid Id { get; private set; }
        public JobType Type { get; set; }
        public string Payload { get; set; }
        public int Priority { get; set; }

        public Job(JobType type, string payload, int priority)
        {
            Id = Guid.NewGuid();
            Type = type;
            Payload = payload;
            Priority = priority;
        }

    }
}
