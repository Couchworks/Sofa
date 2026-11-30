using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sofa.Flow.Data;

namespace Sofa.UnitTests.Flow;

public class FlowDbRetriesTests
{
    private static DbUpdateException Violating(string sqlState, string constraint) =>
        new("It failed.", new PostgresException("It failed.", "ERROR", "ERROR", sqlState, constraintName: constraint));

    [Fact]
    public void A_Finding_numbered_by_two_moves_of_one_Work_Item_at_once_is_moved_again()
    {
        Assert.True(FlowDb.IsANumberTakenByAnotherMoveOfTheSameWorkItem(Violating(PostgresErrorCodes.UniqueViolation, "pk_findings")));
        Assert.False(FlowDb.IsANumberTakenByAnotherMoveOfTheSameWorkItem(Violating(PostgresErrorCodes.UniqueViolation, "ix_work_items_request_id")));
        Assert.False(FlowDb.IsANumberTakenByAnotherMoveOfTheSameWorkItem(Violating(PostgresErrorCodes.ForeignKeyViolation, "pk_findings")));
    }
}
