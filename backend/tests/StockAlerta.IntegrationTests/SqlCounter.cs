using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StockAlerta.IntegrationTests;

internal sealed class SqlCounter : DbCommandInterceptor
{
    public int Count { get; private set; }

    public override DbCommand CommandInitialized(CommandEndEventData eventData, DbCommand result)
    {
        Count++;
        return result;
    }
}
