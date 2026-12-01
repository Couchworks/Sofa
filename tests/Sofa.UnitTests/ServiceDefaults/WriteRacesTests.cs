using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Sofa.UnitTests.ServiceDefaults;

public class WriteRacesTests
{
    private static DbUpdateException Violating(string sqlState, string constraint) =>
        new("It failed.", new PostgresException("It failed.", "ERROR", "ERROR", sqlState, constraintName: constraint));

    [Fact]
    public void A_row_inserted_by_two_messages_at_once_is_a_race_the_loser_retries()
    {
        Assert.True(WriteRaces.LostToAnotherInsertOfTheSameRow(Violating(PostgresErrorCodes.UniqueViolation, "pk_findings")));
        Assert.True(WriteRaces.LostToAnotherInsertOfTheSameRow(Violating(PostgresErrorCodes.UniqueViolation, "ix_work_items_request_id")));
        Assert.False(WriteRaces.LostToAnotherInsertOfTheSameRow(Violating(PostgresErrorCodes.ForeignKeyViolation, "pk_findings")));
    }
}
