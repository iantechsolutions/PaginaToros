using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Shared.Models;

namespace PaginaToros.Tests;

// Orden y total de los listados de Establecimientos, Centros de IA e Inspectores (SearchPaged).
public class ListadosAdministrativosOrdenTests
{
    // ---------- Establecimientos ----------

    [Fact]
    public async Task Establecimientos_PorDefecto_ElUltimoCargadoPrimero()
    {
        using var context = CrearContexto();
        SembrarEstablecimientos(context);

        var (items, total) = await new EstableRepositorio(context).SearchPagedAsync(0, 15, null, null, true);

        Assert.Equal(new[] { 4, 3, 2, 1 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
        Assert.All(items, x => Assert.NotNull(x.Socio));
        Assert.NotNull(items.Single(x => x.Id == 1).Provincia);
    }

    [Theory]
    [InlineData(false, new[] { 3, 1, 4, 2 })]
    [InlineData(true, new[] { 1, 3, 4, 2 })]
    public async Task Establecimientos_PorNombre_DejaLosVaciosAlFinal(bool descending, int[] esperado)
    {
        using var context = CrearContexto();
        SembrarEstablecimientos(context);

        var (items, _) = await new EstableRepositorio(context).SearchPagedAsync(0, 15, null, "Nombre", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Establecimientos_PorSocio_DesempataPorUltimoCargado()
    {
        using var context = CrearContexto();
        SembrarEstablecimientos(context);

        var (items, _) = await new EstableRepositorio(context).SearchPagedAsync(0, 15, null, "Socio.Nombre", false);

        Assert.Equal(new[] { 4, 2, 3, 1 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Establecimientos_PorCodigo_OrdenaComoNumero()
    {
        using var context = CrearContexto();
        SembrarEstablecimientos(context);

        var (items, _) = await new EstableRepositorio(context).SearchPagedAsync(0, 15, null, "Ecod", false);

        Assert.Equal(new[] { 2, 4, 1, 3 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Establecimientos_FiltroDeRazonSocial_CuentaYPaginaSoloLoSuyo()
    {
        using var context = CrearContexto();
        SembrarEstablecimientos(context);

        // Mismo filtro que agrega EstablecimientoController para un socio.
        var (items, total) = await new EstableRepositorio(context)
            .SearchPagedAsync(1, 15, "Socio != null && Socio.Scod == \"000001\"", null, true);

        Assert.Equal(2, total);
        Assert.Equal(new[] { 1 }, items.Select(x => x.Id));
    }

    // ---------- Centros de IA ----------

    [Fact]
    public async Task Centros_PorDefecto_ElUltimoCargadoPrimero_YPorNroComoNumero()
    {
        using var context = CrearContexto();
        context.Centrosia.AddRange(
            new Centrosium { Id = 1, Nrocen = "10", Nombre = "Bravo" },
            new Centrosium { Id = 2, Nrocen = "2", Nombre = null },
            new Centrosium { Id = 3, Nrocen = "100", Nombre = "Alfa" });
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var repo = new CentrosiumRepositorio(context);

        var (porDefecto, total) = await repo.SearchPagedAsync(0, 15, null, null, true);
        var (porNro, _) = await repo.SearchPagedAsync(0, 15, null, "Nrocen", false);
        var (porNombre, _) = await repo.SearchPagedAsync(0, 15, null, "Nombre", true);

        Assert.Equal(new[] { 3, 2, 1 }, porDefecto.Select(x => x.Id));
        Assert.Equal(3, total);
        Assert.Equal(new[] { 2, 1, 3 }, porNro.Select(x => x.Id));
        Assert.Equal(new[] { 1, 3, 2 }, porNombre.Select(x => x.Id));
    }

    // ---------- Inspectores ----------

    [Fact]
    public async Task Inspectores_PorDefecto_ElUltimoCargadoPrimero_AunqueNoTengaFchUsu()
    {
        using var context = CrearContexto();
        SembrarInspectores(context);

        var (items, total) = await new InspectRepositorio(context).SearchPagedAsync(0, 15, null, null, true);

        // Antes los cargados por la app (sin FCH_USU) quedaban al final.
        Assert.Equal(new[] { 3, 2, 1 }, items.Select(x => x.Id));
        Assert.Equal(3, total);
    }

    [Theory]
    [InlineData(false, new[] { 2, 1, 3 })]
    [InlineData(true, new[] { 1, 2, 3 })]
    public async Task Inspectores_PorProvincia_SinProvinciaAlFinal(bool descending, int[] esperado)
    {
        using var context = CrearContexto();
        SembrarInspectores(context);

        var (items, _) = await new InspectRepositorio(context).SearchPagedAsync(0, 15, null, "Provincia.Nombre", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Inspectores_ClaveDesconocida_UsaElOrdenPorDefecto_YFiltraElTotal()
    {
        using var context = CrearContexto();
        SembrarInspectores(context);

        var (items, total) = await new InspectRepositorio(context).SearchPagedAsync(0, 15, "Icod != \"I3\"", "Nombre.Substring(0)", false);

        Assert.Equal(new[] { 2, 1 }, items.Select(x => x.Id));
        Assert.Equal(2, total);
    }

    private static void SembrarEstablecimientos(hereford_prContext context)
    {
        context.Provins.Add(new Provin { Id = 1, Pcod = "01", Nombre = "Buenos Aires" });
        context.Socios.AddRange(
            new Socio { Id = 1, Scod = "000001", Nombre = "Zeta" },
            new Socio { Id = 2, Scod = "000002", Nombre = "Alfa" });
        context.Estables.AddRange(
            new Estable { Id = 1, Ecod = "000010", Codsoc = "000001", Nombre = "Bravo", Codpro = "01", Fecing = "2024/01/01" },
            new Estable { Id = 2, Ecod = "000002", Codsoc = "000002", Nombre = null, Fecing = "2024/01/01" },
            new Estable { Id = 3, Ecod = "000100", Codsoc = "000001", Nombre = "Alfa", Fecing = "2024/01/01" },
            new Estable { Id = 4, Ecod = "000009", Codsoc = "000002", Nombre = "", Fecing = "2024/01/01" });
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static void SembrarInspectores(hereford_prContext context)
    {
        context.Provins.AddRange(
            new Provin { Id = 1, Pcod = "01", Nombre = "Buenos Aires" },
            new Provin { Id = 2, Pcod = "02", Nombre = "Córdoba" });
        context.Inspects.AddRange(
            new Inspect { Id = 1, Icod = "I1", Nombre = "Uno", Codpro = "02", FchUsu = new DateTime(2020, 1, 1) },
            new Inspect { Id = 2, Icod = "I2", Nombre = "Dos", Codpro = "01", FchUsu = new DateTime(2021, 1, 1) },
            new Inspect { Id = 3, Icod = "I3", Nombre = "Tres" });
        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static hereford_prContext CrearContexto()
    {
        var options = new DbContextOptionsBuilder<hereford_prContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new hereford_prContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
