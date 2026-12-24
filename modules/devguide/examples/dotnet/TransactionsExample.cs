// tag::imports[]
using Couchbase;
using Couchbase.KeyValue;
using Couchbase.Query;
using Couchbase.Client.Transactions;
using Couchbase.Client.Transactions.Config;
using Couchbase.Client.Transactions.Error;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
// end::imports[]

namespace CouchbaseDocs.Examples.Howtos.TransactionsExample;
    class TransactionsExample : IDisposable
    {
        private readonly Transactions _transactions;
        private readonly ICluster _cluster;
        private readonly IBucket _bucket;
        private readonly ICouchbaseCollection _collection;
        private readonly ILogger<TransactionsExample> _logger;

        static async Task InitializeAsync()
        {
            // tag::init[]
            var cluster = await Cluster.ConnectAsync("couchbase://your-ip", "Administrator", "password").ConfigureAwait(false);
            var bucket = await cluster.BucketAsync("travel-sample").ConfigureAwait(false);
            var scope = await bucket.ScopeAsync("inventory").ConfigureAwait(false);
            var collection = await scope.CollectionAsync("airport").ConfigureAwait(false);

            // Use the cluster's Transactions object
            var transactions = cluster.Transactions;
            // end::init[]
        }

        static async void Config()
        {
            // tag::config[]
            var transactionsConfig = TransactionsConfigBuilder.Create()
                .DurabilityLevel(DurabilityLevel.PersistToMajority)
                .Build();
            var options = new ClusterOptions()
            {
                UserName = "Administrator",
                Password = "Administrator",
                TransactionsConfig = transactionsConfig,
            };
            var cluster = await Cluster.ConnectAsync("couchbase://your-ip", options).ConfigureAwait(false);
            // end::config[]
        }

        static async Task ConfigPerTransaction(ICluster cluster)
        {
            // tag::config-per-transaction[]
            var perTransactionConfig = PerTransactionConfigBuilder.Create()
                .DurabilityLevel(DurabilityLevel.PersistToMajority)
                .Build();

            await cluster.Transactions.RunAsync(async (ctx) =>
            {
                // Your transaction logic
            }, perTransactionConfig).ConfigureAwait(false);
            // end::config-per-transaction[]
        }

        static async void ConfigExpired()
        {
            // tag::config-expiration[]
            var transactionsConfig = TransactionsConfigBuilder.Create()
                .ExpirationTime(TimeSpan.FromSeconds(120))
                .Build();
            var options = new ClusterOptions();
            options.TransactionsConfig = transactionsConfig;
            options.WithPasswordAuthentication("Administrator", "password");
            var cluster = await Cluster.ConnectAsync("couchbase://your-ip", options).ConfigureAwait(false);
            // the transactions associated with this cluster will now expire in 120 seconds.
            var transactions = cluster.Transactions;
            // end::config-expiration[]
        }

        static async void ConfigCleanup(byte[] encoded)
        {
            // tag::config-cleanup[]
            var cleanupConfig = TransactionCleanupConfigBuilder.Create()
                .CleanupClientAttempts(false)
                .CleanupLostAttempts(false)
                .CleanupWindow(TimeSpan.FromSeconds(120))
                .Build();
            var transactionsConfig =
                TransactionsConfigBuilder.Create()
                    .CleanupConfig(cleanupConfig).Build();
            var options = new ClusterOptions();
            options.TransactionsConfig = transactionsConfig;
            options.WithPasswordAuthentication("Administrator", "password");
            var cluster = await Cluster.ConnectAsync("couchbase://your-ip", options).ConfigureAwait(false);
            // end::config-cleanup[]
        }
        async Task CreateSimpleAsync()
        {
            // tag::create-simple[]
            var doc1Content = new {content = "some doc1 content" };
            var doc2Content = new {content = "some doc2 content" };

            await _transactions.RunAsync(async (ctx) =>
            {
                await ctx.InsertAsync(_collection, "doc-1", doc1Content).ConfigureAwait(false);

                var doc2 = await ctx.GetAsync(_collection, "doc-2").ConfigureAwait(false);
                await ctx.ReplaceAsync(doc2, doc2Content).ConfigureAwait(false);
            }).ConfigureAwait(false);
            // end::create-simple[]
        }

        async Task CreateAsync()
        {
            // tag::create[]
            try
            {
                await _transactions.RunAsync(async (ctx)=>
                {
                    // 'ctx' is an AttemptContext, which permits getting, inserting,
                    // removing and replacing documents, along with committing and
                    // rolling back the transaction.

                    // ... Your transaction logic here ...

                   // the transaction is automatically committed when complete.
                }).ConfigureAwait(false);
            }
            catch (TransactionCommitAmbiguousException e)
            {
                // The application will of course want to use its own logging rather
                // than Console.WriteLine
                Console.Error.WriteLine("Transaction possibly committed");
                Console.Error.WriteLine(e);
            }
            catch (TransactionFailedException e)
            {
                Console.Error.WriteLine("Transaction did not reach commit point");
                Console.Error.WriteLine(e);
            }
            // end::create[]
        }

        async Task Examples()
        {
            // tag::examples[]
            try
            {
                var result = await _transactions.RunAsync(async (ctx) =>
                {
                    // Inserting a doc:
                    var insertedDoc = await ctx.InsertAsync(_collection, "doc-a", new {}).ConfigureAwait(false);

                    // Getting documents:
                    // Use ctx.GetAsync if the document should exist, and the transaction
                    // will fail if it does not
                    var docA = await ctx.GetAsync(_collection, "doc-a").ConfigureAwait(false);

                    // Replacing a doc:
                    var docB = await ctx.GetAsync(_collection, "doc-b").ConfigureAwait(false);
                    var content = docB.ContentAs<JObject>();
                    content["transactions"] = "are awesome";
                    var replacedDoc = await ctx.ReplaceAsync(docB, content).ConfigureAwait(false);

                    // Removing a doc:
                    var docC = await ctx.GetAsync(_collection, "doc-c").ConfigureAwait(false);
                    await ctx.RemoveAsync(docC).ConfigureAwait(false);

                }).ConfigureAwait(false);
            }
            catch (TransactionCommitAmbiguousException e)
            {
                Console.WriteLine("Transaction possibly committed");
                Console.WriteLine(e);
            }
            catch (TransactionFailedException e)
            {
                Console.WriteLine("Transaction did not reach commit point");
                Console.WriteLine(e);
            }
            // end::examples[]
        }

        private async Task InsertAsync()
        {
            // tag::insert[]
            await _transactions.RunAsync(async ctx =>
            {
                var insertedDoc = await ctx.InsertAsync(_collection, "docId", new { }).ConfigureAwait(false);
            }).ConfigureAwait(false);

            // end::insert[]
        }

        private async Task GetAsync()
        {
            // tag::get[]
            await _transactions.RunAsync(async ctx =>
            {
                var docId = "a-doc";
                var docOpt = await ctx.GetAsync(_collection, docId).ConfigureAwait(false);
            }).ConfigureAwait(false);
            // end::get[]
        }

        private async Task GetReadOwnWritesAsync()
        {
            // tag::getReadOwnWrites[]
            await _transactions.RunAsync(async ctx =>
            {
                var docId = "docId";
                _ = await ctx.InsertAsync(_collection, docId, new { }).ConfigureAwait(false);
                var doc = await ctx.GetAsync(_collection, docId).ConfigureAwait(false);
                Console.WriteLine((object) doc.ContentAs<dynamic>());
            }).ConfigureAwait(false);
            // end::getReadOwnWrites[]
        }

        async Task ReplaceAsync()
        {
            // tag::replace[]
            await _transactions.RunAsync(async ctx =>
            {
                var anotherDoc = await ctx.GetAsync(_collection, "anotherDoc").ConfigureAwait(false);
                var content = anotherDoc.ContentAs<JObject>();
                content["transactions"] = "are awesome";
                _ = await ctx.ReplaceAsync(anotherDoc, content).ConfigureAwait(false);
            }).ConfigureAwait(false);
            // end::replace[]
        }

        private async Task RemoveAsync()
        {
            // tag::remove[]
            await _transactions.RunAsync(async ctx =>
            {
                var anotherDoc = await ctx.GetAsync(_collection, "anotherDoc").ConfigureAwait(false);
                await ctx.RemoveAsync(anotherDoc).ConfigureAwait(false);
            }).ConfigureAwait(false);
            // end::remove[]
        }

        private async Task CommitAsync()
        {
            // tag::commit[]
            var result = await _transactions.RunAsync(async (ctx) =>
            {
                var doc = await ctx.GetAsync(_collection, "anotherDoc").ConfigureAwait(false);
                var content = doc.ContentAs<JObject>();
                content.Add("transactions", "are awesome");

                await ctx.ReplaceAsync(doc, content).ConfigureAwait(false);
            }).ConfigureAwait(false);
            // end::commit[]
        }


        public async Task PlayerHitsMonster(string actionUuid, int damage, string playerId, string monsterId)
        {
            // tag::full[]
            try
            {
                await _transactions.RunAsync(async (ctx) =>
                {
                    _logger.LogInformation(
                        "Starting transaction, player {playerId} is hitting monster {monsterId} for {damage} points of damage.",
                        playerId, monsterId, damage);

                    var monster = await ctx.GetAsync(_collection, monsterId).ConfigureAwait(false);
                    var player = await ctx.GetAsync(_collection, playerId).ConfigureAwait(false);

                    var monsterContent = monster.ContentAs<JObject>();
                    var playerContent = player.ContentAs<JObject>();

                    var monsterHitPoints = monsterContent.GetValue("hitpoints").ToObject<int>();
                    var monsterNewHitPoints = monsterHitPoints - damage;

                    _logger.LogInformation(
                        "Monster {monsterId} had {monsterHitPoints} hitpoints, took {damage} damage, now has {monsterNewHitPoints} hitpoints.",
                        monsterId, monsterHitPoints, damage, monsterNewHitPoints);

                    if (monsterNewHitPoints <= 0)
                    {
                        // Monster is killed.  The remove is just for demoing, and a more realistic example would set a
                        // "dead" flag or similar.

                        await ctx.RemoveAsync(monster).ConfigureAwait(false);

                        // The player earns experience for killing the monster
                        var experienceForKillingMonster =
                            monsterContent.GetValue("experienceWhenKilled").ToObject<int>();
                        var playerExperience = playerContent.GetValue("experiance").ToObject<int>();
                        var playerNewExperience = playerExperience + experienceForKillingMonster;
                        var playerNewLevel = CalculateLevelForExperience(playerNewExperience);

                        _logger.LogInformation(
                            "Monster {monsterId} was killed.  Player {playerId} gains {experienceForKillingMonster} experience, now has level {playerNewLevel}.",
                            monsterId, playerId, experienceForKillingMonster, playerNewLevel);

                        playerContent["experience"] = playerNewExperience;
                        playerContent["level"] = playerNewLevel;

                        await ctx.ReplaceAsync(player, playerContent).ConfigureAwait(false);
                    }
                    else
                    {
                        _logger.LogInformation("Monster {monsterId} is damaged but alive.", monsterId);

                        // Monster is damaged but still alive
                        monsterContent.Add("hitpoints", monsterNewHitPoints);

                        await ctx.ReplaceAsync(monster, monsterContent).ConfigureAwait(false);
                    }

                    _logger.LogInformation("About to commit transaction");

                }).ConfigureAwait(false);
            }
            catch (TransactionCommitAmbiguousException e)
            {
                _logger.LogWarning("Transaction possibly committed:{0}{1}", Environment.NewLine, e);
            }
            catch (TransactionFailedException e)
            {
                // The operation timed out (the default timeout is 15 seconds) despite multiple attempts to commit the
                // transaction logic.   Both the monster and the player will be untouched.

                // This situation should be very rare.  It may be reasonable in this situation to ignore this particular
                // failure, as the downside is limited to the player experiencing a temporary glitch in a fast-moving MMO.

                // So, we will just log the error
                _logger.LogWarning("Transaction did not reach commit:{0}{1}", Environment.NewLine, e);
            }
            // end::full[]

            _logger.LogInformation("Transaction is complete");
        }

        private int CalculateLevelForExperience(int exp)
        {
            return exp / 100;
        }

        private async Task Rollback()
        {
            // tag::rollback[]
            const int costOfItem = 10;
            await _transactions.RunAsync(async (ctx) => {
                var customer = await ctx.GetAsync(_collection, "customer-name").ConfigureAwait(false);

                if (customer.ContentAs<dynamic>().balance < costOfItem)
                {
                    // Throw anything here and we rollback automatically
                    throw new InvalidOperationException("balance is less than customer-name");
                }
                // else continue transaction
                //...
            }).ConfigureAwait(false);
            // end::rollback[]
        }
        // tag::rollback-cause[]
        public class BalanceInsufficientException : Exception { }
        const int CostOfItem = 10;
        private async Task RollbackCause()
        {
            try
            {
                await _transactions.RunAsync(async ctx =>
                {
                    var customer = await ctx.GetAsync(_collection, "customer-name").ConfigureAwait(false);

                    if (customer.ContentAs<dynamic>()?.balance < CostOfItem) throw new BalanceInsufficientException();
                    // else continue transaction
                }).ConfigureAwait(false);
            }
            catch (TransactionCommitAmbiguousException e)
            {
                // This exception can only be thrown at the commit point, after the
                // BalanceInsufficient logic has been passed.
                Console.Error.WriteLine("Transaction possibly committed");
                Console.Error.WriteLine(e);
            }
            catch (TransactionFailedException e)
            {
                Console.Error.WriteLine("Transaction did not reach commit point");
            }

        }
        // end::rollback-cause[]


        async Task CompleteErrorHandling()
        {
            // tag::full-error-handling[]
            try
            {
                var result = await _transactions.RunAsync(async (ctx) => {
                    // ... transactional code here ...
                });

                // The transaction definitely reached the commit point. Unstaging
                // the individual documents may or may not have completed

                if (result.UnstagingComplete)
                {
                    // Operations with non-transactional actors will want
                    // unstagingComplete() to be true.
                    await _cluster.QueryAsync<dynamic>(" ... N1QL ... ",
                        new QueryOptions()).ConfigureAwait(false);

                    var documentKey = "a document key involved in the transaction";
                    using var getResult = await _collection.GetAsync(documentKey).ConfigureAwait(false);
                }
                else
                {
                    // This step is completely application-dependent.  It may
                    // need to throw its own exception, if it is crucial that
                    // result.unstagingComplete() is true at this point.
                    // (Recall that the asynchronous cleanup process will
                    // complete the unstaging later on).
                }
            }
            catch (TransactionCommitAmbiguousException err)
            {
                // The transaction may or may not have reached commit point
                Console.Error.WriteLine("Transaction returned TransactionCommitAmbiguous and" +
                        " may have succeeded, logs:");

                // Of course, the application will want to use its own logging rather
                // than Console.Error
                Console.Error.WriteLine(err);
            }
            catch (TransactionFailedException err)
            {
                // The transaction definitely did not reach commit point
                Console.Error.WriteLine("Transaction failed with TransactionFailed, logs:");
                Console.Error.WriteLine(err);
            }
            // end::full-error-handling[]
        }

        async Task LogOnFailure()
        {
            ICluster cluster = null;
            var transactions = cluster.Transactions;
            // tag::logging[]
            try
            {
                var result = await transactions.RunAsync(async ctx => {
                    // ... transactional code here ...
                });
            }
            catch (TransactionFailedException err)
            {
                // ... log the error as you normally would
                // then include the logs
                foreach (var logLine in err.Result.Logs)
                {
                    Console.Error.WriteLine(logLine);
                }
            }
            // end::logging[]
        }

        async Task CompleteLogging()
        {
            // tag::full-logging[]
            //Logging dependencies
            var services = new ServiceCollection();
            services.AddLogging(builder =>
            {
                builder.AddFile(AppContext.BaseDirectory);
                builder.AddConsole();
            });
            await using var provider = services.BuildServiceProvider();
            var loggerFactory = provider.GetService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger<TransactionsExample>();

            // create the cluster, passing in the ILoggerFactory for the transactions to use
            var transactionsConfig =
                TransactionsConfigBuilder.Create().LoggerFactory(loggerFactory).Build();

            var options = new ClusterOptions()
            {
                TransactionsConfig = transactionsConfig,
            };
            options.WithPasswordAuthentication("Administrator", "password");
            var cluster = await Cluster.ConnectAsync("couchbase://your-ip", options).ConfigureAwait(false);
            var transactions = cluster.Transactions;
            try
            {
                var result = await transactions.RunAsync(async ctx => {
                    // ... transactional code here ...
                });
            }
            catch (TransactionCommitAmbiguousException err)
            {
                // The transaction may or may not have reached commit point
                logger.LogInformation("Transaction returned TransactionCommitAmbiguous and" +
                                      " may have succeeded, logs:");
                Console.Error.WriteLine(err);
            }
            catch (TransactionFailedException err)
            {
                // The transaction definitely did not reach commit point
                logger.LogInformation("Transaction failed with TransactionFailed, logs:");
                Console.Error.WriteLine(err);
            }
            // end::full-logging[]
        }

        async Task QueryExamples()
        {
            // this isn't meant to run, merely to compile correctly.
            ICluster cluster = null;
            var transactions = cluster.Transactions;
            {
                // tag::queryExamplesSelect[]
                var st = "SELECT * FROM `travel-sample`.inventory.hotel WHERE country = $1";
                var transactionResult = await transactions.RunAsync(async ctx => {
                    IQueryResult<object> qr = await ctx.QueryAsync<object>(st,
                        new TransactionQueryOptions().Parameter("United Kingdom"));

                    await foreach (var result in qr.Rows)
                    {
                        Console.Out.WriteLine($"result = {result}", result);
                    }
                });
                // end::queryExamplesSelect[]
            }

            {
                // tag::queryExamplesSelectScope[]
                IBucket travelSample = await cluster.BucketAsync("travel-sample");
                IScope inventory = travelSample.Scope("inventory");

                var transactionResult = await transactions.RunAsync(async ctx =>
                {
                    var st = "SELECT * FROM `travel-sample`.inventory.hotel WHERE country = $1";
                    IQueryResult<object> qr = await ctx.QueryAsync<object>(st,
                        options: new TransactionQueryOptions().Parameter("United Kingdom"),
                        scope: inventory);
                });
                // end::queryExamplesSelectScope[]
            }

            {
                IBucket travelSample = await cluster.BucketAsync("travel-sample");
                IScope inventory = travelSample.Scope("inventory");
                // tag::queryExamplesUpdate[]
                var hotelChain = "http://marriot%";
                var country = "United States";

                await transactions.RunAsync(async ctx => {
                    var qr = await ctx.QueryAsync<object>(
                        statement: "UPDATE hotel SET price = $price WHERE url LIKE $url AND country = $country",
                        configure: options => options.Parameter("price", 99.99m)
                                          .Parameter("url", hotelChain)
                                          .Parameter("country", country),
                        scope: inventory);

                    Console.Out.WriteLine($"Records Updated = {qr?.MetaData.Metrics.MutationCount}");
                });
                // end::queryExamplesUpdate[]
            }

            {
                IBucket travelSample = await cluster.BucketAsync("travel-sample");
                IScope inventory = travelSample.Scope("inventory");
                var hotelChain = "http://marriot%";
                var country = "United States";
                //private class Review { };
                // tag::queryExamplesComplex[]
                await transactions.RunAsync(async ctx => {
                    // Find all hotels of the chain
                    IQueryResult<Review> qr = await ctx.QueryAsync<Review>(
                        statement: "SELECT reviews FROM hotel WHERE url LIKE $1 AND country = $2",
                        configure: options => options.Parameter(hotelChain).Parameter(country),
                        scope: inventory);

                    // This function (not provided here) will use a trained machine learning model to provide a
                    // suitable price based on recent customer reviews.
                    var updatedPrice = PriceFromRecentReviews(qr);

                    // Set the price of all hotels in the chain
                    await ctx.QueryAsync<object>(
                        statement: "UPDATE hotel SET price = $1 WHERE url LIKE $2 AND country = $3",
                            configure: options => options.Parameter(updatedPrice, hotelChain, country),
                            scope: inventory);
                });
                // end::queryExamplesComplex[]
            }

            {
                // tag::queryInsert[]
                await transactions.RunAsync(async ctx => {
                    await ctx.QueryAsync<object>(
                        "INSERT INTO `travel-sample`.inventory.airport VALUES ('doc', {'hello':'world'})",
                        TransactionQueryConfigBuilder.Create()
                    );  // <1>

                    // Performing a 'Read Your Own Write'
                    var st = "SELECT airport.* FROM `travel-sample`.inventory.airport WHERE META().id = 'doc'"; // <2>
                    IQueryResult<object> qr = await ctx.QueryAsync<object>(st, TransactionQueryConfigBuilder.Create());
                    Console.Out.WriteLine($"ResultCount = {qr?.MetaData.Metrics.ResultCount}");
                });
                // end::queryInsert[]
            }

            {
                // tag::querySingle[]
                var bulkLoadStatement = "<a bulk-loading N1QL statement>";

                try
                {
                    SingleQueryTransactionResult<object> result = await transactions.QueryAsync<object>(bulkLoadStatement);

                    IQueryResult<object> queryResult = result.QueryResult;
                }
                catch (TransactionCommitAmbiguousException e)
                {
                    Console.Error.WriteLine("Transaction possibly committed");
                    foreach (var log in e.Result.Logs)
                    {
                        Console.Error.WriteLine(log);
                    }
                }
                catch (TransactionFailedException e)
                {
                    Console.Error.WriteLine("Transaction did not reach commit point");
                    foreach (var log in e.Result.Logs)
                    {
                        Console.Error.WriteLine(log);
                    }
                }
                // end::querySingle[]
            }

            {
                string bulkLoadStatement = null /* your statement here */;

                // tag::querySingleScoped[]
                IBucket travelSample = await cluster.BucketAsync("travel-sample");
                IScope inventory = travelSample.Scope("inventory");

                await transactions.QueryAsync<object>(bulkLoadStatement, scope: inventory);
                // end::querySingleScoped[]
            }


            {
                string bulkLoadStatement = null; /* your statement here */

                // tag::querySingleConfigured[]
                // with the Builder pattern.
                await transactions.QueryAsync<object>(bulkLoadStatement, SingleQueryTransactionConfigBuilder.Create()
                    // Single query transactions will often want to increase the default timeout
                    .Timeout(TimeSpan.FromSeconds(360)));

                // using the lambda style
                await transactions.QueryAsync<object>(bulkLoadStatement, config => config.Timeout(TimeSpan.FromSeconds(360)));
                // end::querySingleConfigured[]
            }

            {
                ICouchbaseCollection collection = null;
                // tag::queryRyow[]
                await transactions.RunAsync(async ctx => {
                    _ = await ctx.InsertAsync(collection, "doc-greeting", new { Hello = "world" }); // <1>

                    // Performing a 'Read Your Own Write'
                    var st = "SELECT airport.* FROM `travel-sample`.inventory.airport WHERE META().id = 'doc-greeting'"; // <2>
                    var qr = await ctx.QueryAsync<object>(st);
                    Console.Out.WriteLine($"ResultCount = {qr?.MetaData.Metrics.ResultCount}");
                });
                // end::queryRyow[]
            }

            {
                // tag::queryOptions[]
                await transactions.RunAsync(async ctx => {
                    await ctx.QueryAsync<object>("INSERT INTO `travel-sample`.inventory.airport VALUES ('doc', {'hello':'world'})",
                            new TransactionQueryOptions().FlexIndex(true));
                });
                // end::queryOptions[]
            }

            {
                // tag::custom-metadata[]
                // Replace with your own metadata collection.

                // define a Keyspace to use for transaction metadata
                var metadataCollection = new Keyspace("bucket", "scope", "collection");

                // now configure the cluster to use it in transactions.
                var transactionsConfig = TransactionsConfigBuilder.Create()
                    .MetadataCollection(metadataCollection)
                    .Build();
                var options = new ClusterOptions()
                {
                    UserName = "Administrator",
                    Password = "Administrator",
                    TransactionsConfig = transactionsConfig,
                };
                var metadataCluster = await Cluster.ConnectAsync("couchbase://your-ip", options).ConfigureAwait(false);

                // now all transactions using the Transactions in this cluster will use the
                // specified keyspace for the metadata.
                var transactionsWithCustomMetadataCollection = metadataCluster.Transactions;
                // end::custom-metadata[]
            }
        }

        record Review(int starRating, DateTimeOffset date);
        decimal PriceFromRecentReviews(IQueryResult<Review> queryResults)
        {
            // just a placeholder
            return DateTime.Now.Ticks % 300 + 32;
        }

        public void Dispose()
        {
            _cluster.Dispose();
            _transactions.Dispose();
        }
    }