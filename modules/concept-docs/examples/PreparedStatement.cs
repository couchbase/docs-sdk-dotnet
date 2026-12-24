using System;
using System.Threading.Tasks;
using Couchbase;
using Couchbase.Query;

namespace Couchbase.Docs.Examples.ConceptDocs;

public class PreparedStatement
{
    public async Task PreparedStatementExample(ICluster cluster)
    {
        // tag::prepared-statement[]
        var result = await cluster.QueryAsync<dynamic>(
            "select count(*) from `travel-sample`.inventory.airport where country = ?",
            options =>
                options.Parameter("France")
                .AdHoc(false)
        );
        // end::prepared-statement[]

        await foreach (var row in result)
        {
            Console.WriteLine(row);
        }
    }
}
