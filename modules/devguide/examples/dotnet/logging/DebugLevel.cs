using System;
using System.Threading.Tasks;
using Couchbase;
using Microsoft.Extensions.Logging;

class Program
{
    static async Task Main()
    {
        using var loggerFactory = LoggerFactory.Create(builder => builder
            .AddFilter("Couchbase", LogLevel.Debug)
            .AddConsole());

        var options = new ClusterOptions()
            .WithPasswordAuthentication("Administrator", "password")
            .WithLogging(loggerFactory);

        await using var cluster = await Cluster.ConnectAsync("couchbase://localhost", options);

        var bucket = await cluster.BucketAsync("travel-sample");
        var scope = await bucket.ScopeAsync("inventory");
        var collection = await scope.CollectionAsync("airline");

        using var result = await collection.GetAsync("airline_10");
        Console.WriteLine(result.ContentAs<dynamic>());
    }
}
