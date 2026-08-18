using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace UpdateJobData
{
    internal class Program
    {
        static async Task<int> Main(string[] args)
        {
            var dryRun = args.Contains("--dry-run");

            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            var baseUrl = config["Bubble:BaseUrl"];
            var apiToken = config["Bubble:ApiToken"];
            var typeName = config["Bubble:TypeName"] ?? "Job";

            if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(apiToken) || apiToken == "PASTE_YOUR_BUBBLE_API_PRIVATE_KEY_HERE")
            {
                Console.WriteLine("Bubble:BaseUrl / Bubble:ApiToken are not configured in appsettings.json.");
                return 1;
            }

            using var http = new HttpClient();
            http.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);

            // 1. Fetch every job, paging through the list endpoint
            var jobs = new List<BubbleJobResponse>();
            var cursor = 0;
            const int pageSize = 100;

            while (true)
            {
                var listResponse = await http.GetAsync($"api/1.1/obj/{typeName}?cursor={cursor}&limit={pageSize}");
                if (!listResponse.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Failed to list {typeName} (cursor {cursor}): {(int)listResponse.StatusCode} {listResponse.ReasonPhrase}");
                    Console.WriteLine(await listResponse.Content.ReadAsStringAsync());
                    return 1;
                }

                var listBody = await listResponse.Content.ReadAsStringAsync();
                var page = JsonSerializer.Deserialize<BubbleListWrapper>(listBody);
                var results = page?.response?.results ?? new List<BubbleJobResponse>();

                jobs.AddRange(results);
                cursor += results.Count;

                if (results.Count == 0 || page?.response?.remaining <= 0)
                    break;
            }

            Console.WriteLine($"Fetched {jobs.Count} {typeName} record(s).");
            if (dryRun) Console.WriteLine("Dry run — no changes will be written.");

            // 2. Trim description on each job and patch the ones that changed
            var updated = 0;
            var skipped = 0;
            var failed = 0;

            foreach (var job in jobs)
            {
                var original = job.description ?? "";
                var trimmed = original.Trim();

                if (original == trimmed)
                {
                    skipped++;
                    continue;
                }

                Console.WriteLine($"Job {job._id}: \"{original}\" -> \"{trimmed}\"");

                if (dryRun)
                {
                    updated++;
                    continue;
                }

                var payload = JsonSerializer.Serialize(new Dictionary<string, string> { ["description"] = trimmed });
                using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                var patchResponse = await http.PatchAsync($"api/1.1/obj/{typeName}/{job._id}", content);

                if (!patchResponse.IsSuccessStatusCode)
                {
                    Console.WriteLine($"  Failed to update {job._id}: {(int)patchResponse.StatusCode} {patchResponse.ReasonPhrase}");
                    Console.WriteLine("  " + await patchResponse.Content.ReadAsStringAsync());
                    failed++;
                    continue;
                }

                updated++;
            }

            Console.WriteLine();
            Console.WriteLine(dryRun
                ? $"Would update: {updated}, unchanged: {skipped}"
                : $"Updated: {updated}, unchanged: {skipped}, failed: {failed}");

            return failed > 0 ? 1 : 0;
        }
    }

    public class BubbleListWrapper
    {
        public BubbleListResponse response { get; set; } = new();
    }

    public class BubbleListResponse
    {
        public int cursor { get; set; }
        public int remaining { get; set; }
        public int count { get; set; }
        public List<BubbleJobResponse> results { get; set; } = new();
    }

    public class BubbleJobResponse
    {
        public string _id { get; set; } = "";
        public string? description { get; set; }
    }
}
