using System.Data;
using Xunit;

namespace DDKit.Tests;

public sealed class DataTableServiceTests
{
    private readonly DataTableService _service = new();

    [Fact]
    public void ToDataTable_CreatesColumnsRowsAndNullValues()
    {
        var items = new[]
        {
            new TableItem { Id = 7, Name = "Ada", State = SampleState.Ready, OptionalCount = 2 },
            new TableItem { Id = 8, Name = null, State = SampleState.Closed, OptionalCount = null }
        };

        DataTable table = _service.ToDataTable(items, "Items");

        Assert.Equal("Items", table.TableName);
        Assert.Equal(new[] { "Id", "Name", "State", "OptionalCount" }, table.Columns.Cast<DataColumn>().Select(column => column.ColumnName));
        Assert.Equal(typeof(int), table.Columns[nameof(TableItem.Id)]!.DataType);
        Assert.Equal(typeof(int), table.Columns[nameof(TableItem.OptionalCount)]!.DataType);
        Assert.Equal(7, table.Rows[0][nameof(TableItem.Id)]);
        Assert.Equal(Convert.ToInt32(SampleState.Ready), table.Rows[0][nameof(TableItem.State)]);
        Assert.Equal(DBNull.Value, table.Rows[1][nameof(TableItem.Name)]);
        Assert.Equal(DBNull.Value, table.Rows[1][nameof(TableItem.OptionalCount)]);
    }

    [Fact]
    public void ToDataTable_UsesDefaultNameForBlankName_AndRetainsSchemaForEmptyInput()
    {
        DataTable table = _service.ToDataTable(Array.Empty<TableItem>(), " ");

        Assert.Equal("Data", table.TableName);
        Assert.Empty(table.Rows);
        Assert.Contains(nameof(TableItem.Id), table.Columns.Cast<DataColumn>().Select(column => column.ColumnName));
    }

    [Fact]
    public void ToDataTable_ThrowsForNullItems()
    {
        Assert.Throws<ArgumentNullException>(() => _service.ToDataTable<TableItem>(null!));
    }

    [Fact]
    public void ToList_MapsMatchingColumnsCaseInsensitivelyAndConvertsValues()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(long));
        table.Columns.Add("NAME", typeof(string));
        table.Columns.Add("State", typeof(string));
        table.Columns.Add("OptionalCount", typeof(int));
        table.Columns.Add("Unmatched", typeof(string));
        table.Rows.Add(42L, "Grace", "closed", DBNull.Value, "ignored");

        List<TableItem> result = _service.ToList<TableItem>(table);

        var item = Assert.Single(result);
        Assert.Equal(42, item.Id);
        Assert.Equal("Grace", item.Name);
        Assert.Equal(SampleState.Closed, item.State);
        Assert.Null(item.OptionalCount);
    }

    [Fact]
    public void ToList_ReturnsEmptyListForNoRows_AndThrowsForNullTable()
    {
        var table = new DataTable();
        table.Columns.Add(nameof(TableItem.Id), typeof(int));

        Assert.Empty(_service.ToList<TableItem>(table));
        Assert.Throws<ArgumentNullException>(() => _service.ToList<TableItem>(null!));
    }

    public sealed class TableItem
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public SampleState State { get; set; }
        public int? OptionalCount { get; set; }
    }

    public enum SampleState
    {
        Ready,
        Closed
    }
}
