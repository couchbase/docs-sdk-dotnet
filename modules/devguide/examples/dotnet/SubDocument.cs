using System;
using System.Threading.Tasks;
using Couchbase;
using Couchbase.KeyValue;
using static System.Console;

namespace Couchbase.Docs.Examples.Howtos.SubDocument;

internal static class SubDocumentExample
{
    static async Task Run()
    {
        var cluster = await Cluster.ConnectAsync(
    "couchbase://your-ip",
    "Administrator", "password");
var bucket =  await cluster.BucketAsync("travel-sample");
var _collection = bucket.DefaultCollection();

var document = new {
    title = "Ayr (Scotland)",
    name = "Enterkine House Hotel",
    address = "by Annbank. Ayrshire",
    directions = "5 miles off A77, follow B742 to Mossblown then Annbank",
    phone = "+44 1292 520580",
    tollfree = (string)null,
    email = (string)null,
    fax = (string)null,
    url = "http://www.enterkine.com",
    checkin = "2.00pm",
    checkout = "11am",
    price = "from £100",
    geo = new {
        lat = 55.48034590743372,
        lon = -4.51612114906311,
        accuracy = "ROOFTOP",
    },
    type = "hotel",
    id = 1368,
    country = "United Kingdom",
    city = "South Ayrshire",
    state = (string)null,
    reviews = new object[] {},
    public_likes = new[] {
        "Georgette Rutherford V",
        "Ms. Devante Bruen",
        "Anderson Schmidt",
        "Mr. Kareem Harvey",
        "Tessie Shields",
        "Floyd Bradtke III",
        "Maurice McDermott",
        "Michel Franecki",
        "Laila Ernser",
    },
    vacancy = true,
    description = "four star country house hotel situated in 350 acres of woodland estate yet only 10 mins from Prestwick ,Ayr and Troon. Award winning food by Paul Moffat and team",
    alias = (string)null,
    pets_ok = false,
    free_breakfast = true,
    free_internet = false,
    free_parking = false,
};
await _collection.UpsertAsync("hotel_1368", document);

{
    Console.WriteLine("get:");
    // tag::get[]
    using var result = await _collection.LookupInAsync("hotel_1368", specs =>
        specs.Get("country")
    );

    string country = result.ContentAs<string>(0);
    WriteLine(country);
    // end::get[]
}

{
    Console.WriteLine("insert:");
    // tag::insert[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Insert("alt_email", "hotel1368-alt@example.com")
    );
    // end::insert[]
}
/* Broken, reinstate when 3.4.9 releases (NCBC-3465)
{
    Console.WriteLine("exists:");
    // tag::exists[]
    using var result = await _collection.LookupInAsync("hotel_1368", specs =>
        specs.Exists("geo.does_not_exist")
    );

    bool exists = result.ContentAs<bool>(0);
    // end::exists[]
}

{
    Console.WriteLine("combine:");
    // tag::combine[]
    using var result = await _collection.LookupInAsync("hotel_1368", specs => {
        specs.Get("country");
        specs.Exists("geo.does_not_exist");
    });

    string country = result.ContentAs<string>(0);
    bool exists = result.ContentAs<bool>(1);
    // end::combine[]
}
*/
{
    Console.WriteLine("upsert:");
    // tag::upsert[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Upsert("email", "hotel1368@example.com")
    );
    // end::upsert[]
}

{
    Console.WriteLine("multi:");
    // tag::multi[]
    await _collection.MutateInAsync("hotel_1368", specs => {
        specs.Remove("fax");
        specs.Replace("email", "hotel1368@example.com");
    });
    // end::multi[]
}

{
    Console.WriteLine("array-append:");
    // tag::array-append[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.ArrayAppend("public_likes", new [] {"Mike Rutherford"})
    );
    // public_likes is now ["Georgette Rutherford V", ..., "Laila Ernser", "Mike Rutherford"]
    // end::array-append[]
}

{
    Console.WriteLine("array-prepend:");
    // tag::array-prepend[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.ArrayPrepend("public_likes", new [] {"John Smith"})
    );
    // public_likes is now ["John Smith", "Georgette Rutherford V", ...]
    // end::array-prepend[]
}

{
    Console.WriteLine("array-create:");
    // tag::array-create[]
    await _collection.UpsertAsync("my_array", new object[] {});

    await _collection.MutateInAsync("my_array", specs =>
        specs.ArrayAppend("", new [] {"some element"})
    );
    // the document my_array is now ["some element"]
    // end::array-create[]
}

await _collection.UpsertAsync("some_doc", 
    new {
        some = new {
            array = new object[] {} }});

{
    Console.WriteLine("array-upsert:");
    // tag::array-upsert[]
    await _collection.MutateInAsync("some_doc", specs =>
        specs.ArrayAppend("some.array", new [] {"hello world"}, createPath: true)
    );
    // end::array-upsert[]
}

{
    Console.WriteLine("array-unique:");
    // tag::array-unique[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.ArrayAddUnique("public_likes", "Terry Smith")
    );
    // end::array-unique[]
}

{
    Console.WriteLine("array-insert:");
    // tag::array-insert[]
    await _collection.MutateInAsync("some_doc", specs =>
        specs.ArrayInsert("some.array[1]", new[] {"cruel"})
    );
    // end::array-insert[]
}

{
    Console.WriteLine("array-replace:");
    // tag::array-replace[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Replace("public_likes[0]", "Mike Rutherford")
    );
    // end::array-replace[]
}

{
    Console.WriteLine("counter-inc:");
    // tag::counter-inc[]
    ulong increment = 1;
    var result = await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Increment("logins", increment)
    );

    // Counter operations return the updated count
    var count = result.ContentAs<long>(0);
    // end::counter-inc[]
}

{
    Console.WriteLine("counter-dec:");
    // tag::counter-dec[]
    ulong decrement = 150;
    await _collection.UpsertAsync("player432", new { gold = 1000 });

    var result = await _collection.MutateInAsync("player432", specs =>
        specs.Decrement("gold", decrement)
    );

    var count = result.ContentAs<long>(0);
    // end::counter-dec[]
}

{
    Console.WriteLine("create-path:");
    // tag::create-path[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Upsert("level_0.level_1.foo.bar.phone", new { num = "311-555-0101", ext = 16 }, createPath: true)
    );
    // end::create-path[]
}

async Task Concurrent() {
    Console.WriteLine("concurrent:");
    // tag::concurrent[]
    // thread one
    await _collection.MutateInAsync("hotel_1368",
        specs => specs.ArrayAppend("public_likes", "Ann Smith"));

    // thread two
    await _collection.MutateInAsync("hotel_1368",
        specs => specs.ArrayAppend("reviews", new { author = "Nedra Cronin", content = "Very nice hotel" }));
    // end::concurrent[]
}

await Concurrent();
    
async Task CasAsync() {
    Console.WriteLine("cas:");
    // tag::cas[]
    using var player = await _collection.GetAsync("player432");
    ulong decrement = 150;
    await _collection.MutateInAsync("player432",
        specs => specs.Decrement("gold", decrement),
        options => options.Cas(player.Cas)
    );
    // end::cas[]
}

await CasAsync();

{
    Console.WriteLine("xattr-write:");
    // tag::xattr-write[]
    await _collection.MutateInAsync("hotel_1368", specs =>
        specs.Upsert("audit.reviewed_by", "jsmith", createPath: true, isXattr: true)
    );
    // end::xattr-write[]
}

{
    Console.WriteLine("xattr-read:");
    // tag::xattr-read[]
    using var result = await _collection.LookupInAsync("hotel_1368", specs =>
        specs.Get("audit.reviewed_by", isXattr: true)
    );

    string reviewer = result.ContentAs<string>(0);
    WriteLine(reviewer); // jsmith
    // end::xattr-read[]
}
    }
}
