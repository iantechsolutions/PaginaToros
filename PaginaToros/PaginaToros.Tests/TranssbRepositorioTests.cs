using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Shared.Models;

namespace PaginaToros.Tests;

public class TranssbRepositorioTests
{
    [Fact]
    public async Task SearchPaged_ByDefault_ShowsTheMostRecentTransferFirst()
    {
        using var context = CreateContext();
        Seed(context);

        var repo = new TranssbRepositorio(context);

        var (items, total) = await repo.SearchPagedAsync(0, 15, null, null, true);

        // Antes se ordenaba solo por id (4, 3, 2, 1): la fecha de transferencia no contaba.
        Assert.Equal(new[] { 2, 1, 3, 4 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
    }

    [Theory]
    [InlineData(true, new[] { 4, 3, 2, 1 })]
    [InlineData(false, new[] { 1, 2, 3, 4 })]
    public async Task SearchPaged_ByLoadOrder_FollowsTheId(bool descending, int[] expected)
    {
        using var context = CreateContext();
        Seed(context);

        var repo = new TranssbRepositorio(context);

        var (items, _) = await repo.SearchPagedAsync(0, 15, null, "Id", descending);

        Assert.Equal(expected, items.Select(x => x.Id));
    }

    [Theory]
    [InlineData(false, new[] { 3, 1, 2, 4 })]
    [InlineData(true, new[] { 2, 3, 1, 4 })]
    public async Task SearchPaged_ByEstablishment_KeepsTransfersWithoutEstablishmentLast(bool descending, int[] expected)
    {
        using var context = CreateContext();
        Seed(context);

        var repo = new TranssbRepositorio(context);

        var (items, _) = await repo.SearchPagedAsync(0, 15, null, "Establecimiento.Nombre", descending);

        Assert.Equal(expected, items.Select(x => x.Id));
    }

    [Fact]
    public async Task SearchPaged_AppliesTheFilterBeforeCountingAndPaging()
    {
        using var context = CreateContext();
        Seed(context);

        var repo = new TranssbRepositorio(context);

        var (items, total) = await repo.SearchPagedAsync(0, 1, "Sven == \"1000\"", null, true);

        Assert.Equal(new[] { 1 }, items.Select(x => x.Id));
        Assert.Equal(2, total);
    }

    private static hereford_prContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<hereford_prContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var context = new hereford_prContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private static void Seed(hereford_prContext context)
    {
        context.Estables.AddRange(
            new Estable { Id = 1, Ecod = "000001", Codsoc = "1000", Nombre = "Alfa", Fecing = string.Empty },
            new Estable { Id = 2, Ecod = "000002", Codsoc = "2000", Nombre = "Beta", Fecing = string.Empty });

        context.Transsbs.AddRange(
            new Transsb { Id = 1, NroTrans = "000001", Fectrans = new DateTime(2024, 2, 1), Sven = "1000", Ecod = "000001" },
            new Transsb { Id = 2, NroTrans = "000002", Fectrans = new DateTime(2024, 5, 1), Sven = "2000", Ecod = "000002" },
            new Transsb { Id = 3, NroTrans = "000003", Fectrans = new DateTime(2023, 1, 1), Sven = "1000", Ecod = "000001" },
            new Transsb { Id = 4, NroTrans = "000004", Fectrans = null, Sven = "3000", Ecod = null });

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }
}
