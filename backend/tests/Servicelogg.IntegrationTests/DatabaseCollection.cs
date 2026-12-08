namespace Servicelogg.IntegrationTests;

// The test classes in the collection share the container in PostgresFixture and run one at a time.
[CollectionDefinition(Name)]
public class DatabaseCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Database";
}
