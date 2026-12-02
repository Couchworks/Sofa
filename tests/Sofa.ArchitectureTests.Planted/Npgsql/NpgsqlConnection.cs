namespace Npgsql;

public sealed class NpgsqlConnection(string connectionString)
{
    public string ConnectionString => connectionString;
}
