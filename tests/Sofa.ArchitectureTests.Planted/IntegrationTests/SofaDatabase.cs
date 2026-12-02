using Npgsql;

namespace Sofa.IntegrationTests;

public sealed class SofaDatabase(string connectionString)
{
    public NpgsqlConnection Open() => new(connectionString);
}
