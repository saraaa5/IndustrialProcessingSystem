using IndustrialProcessingSystem.Domain.Enums;
using IndustrialProcessingSystem.Domain.Models;

namespace IndustrialProcessingSystem.Application.Services
{
    public class JobProcessor
    {
        public int Execute(Job job)
        {
            switch(job.Type)
            {
                case JobType.Prime:
                    return ExecutePrimeJob(job.Payload);
                case JobType.IO:
                    return ExecuteIOJob(job.Payload);
                default:
                    return 0;
            }
        }

        private int ExecutePrimeJob(string payload)
        {
            int numbers = 0;
            int threads = 1;

            string[] parts = payload.Split(',');
            foreach (string part in parts)
            {
                string[] keyValue = part.Split(":");
                string first = keyValue[0].Trim();
                string second = keyValue[1].Trim();

                if (first.Equals("numbers")){
                    second = second.Replace("_", "");
                    numbers = int.Parse(second);
                }
                if (first.Equals("threads"))
                {
                    threads = Math.Clamp(int.Parse(second), 1, 8);
                }

            }
            int primeCount = 0;
            var options = new ParallelOptions { MaxDegreeOfParallelism = threads };

            Parallel.For(2, numbers + 1, options, i =>
            {
                if (IsPrime(i))
                {
                    Interlocked.Increment(ref primeCount);
                }
            });

            return primeCount;
        }

        // trial division algorithm
        private bool IsPrime(int number)
        {
            if (number < 2) return false;
            for (int i = 2; i <= Math.Sqrt(number); i++)
            {
                if (number % i == 0) return false;
            }
            return true;
        }

        private int ExecuteIOJob(string payload)
        {
            string[] parts = payload.Split(":");
            string second = parts[1].Trim().Replace("_", "");
            int delay = int.Parse(second);
            Random random = new Random();
            Thread.Sleep(delay);

            return random.Next(0, 101);
        }
    }
}
