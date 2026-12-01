using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Shared.Models;

namespace PaginaToros.Tests;

/// <summary>Orden y paginado de los listados de certificados de semen y declaraciones de servicio (SearchPaged).</summary>
public class ListadoCertificadosDeclaracionesTests
{
    // ---------- Certificados ----------

    [Fact]
    public async Task Certificados_PorDefecto_ElUltimoCreadoPrimero_SinDuplicados_YConTotalReal()
    {
        using var context = CreateContext();
        SeedCertificados(context);

        var (items, total) = await new CertifsemanRepositorio(context).SearchPagedAsync(0, 15, null, null, true);

        // El 1 es duplicado (Nrocri + NroCert + Hba) del 2, que es más reciente; sin fecha al final.
        Assert.Equal(new[] { 2, 4, 5, 3 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
    }

    [Fact]
    public async Task Certificados_DeduplicaAntesDePaginar()
    {
        using var context = CreateContext();
        SeedCertificados(context);

        var (items, total) = await new CertifsemanRepositorio(context).SearchPagedAsync(1, 2, null, "FchUsu", true);

        Assert.Equal(new[] { 4, 5 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
    }

    [Theory]
    [InlineData(false, new[] { 4, 5, 2, 3 })]
    [InlineData(true, new[] { 3, 2, 5, 4 })]
    public async Task Certificados_Hba_NumerosPorValor(bool descending, int[] esperado)
    {
        using var context = CreateContext();
        SeedCertificados(context);

        var (items, _) = await new CertifsemanRepositorio(context).SearchPagedAsync(0, 15, null, "Hba", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
    }

    [Theory]
    [InlineData(false, new[] { 5, 2, 4, 3 })]
    [InlineData(true, new[] { 4, 2, 5, 3 })]
    public async Task Certificados_DosisRestantes_VaciosAlFinalEnAmbasDirecciones(bool descending, int[] esperado)
    {
        using var context = CreateContext();
        SeedCertificados(context);

        var (items, _) = await new CertifsemanRepositorio(context).SearchPagedAsync(0, 15, null, "NrDosi", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Certificados_FiltroYPaginaCompleta_CargaSocioYCentro()
    {
        using var context = CreateContext();
        SeedCertificados(context);

        var (items, total) = await new CertifsemanRepositorio(context).SearchPagedAsync(0, 15, "NroCert != \"12\"", "Socio.Nombre", false);

        Assert.Equal(3, total);
        Assert.All(items, x => Assert.Equal("SOCIO UNO", x.Socio?.Nombre));
        Assert.Equal("CENTRO", items[0].Centro?.Nombre);
        Assert.Equal("LAS LILAS", items[0].NomDad);
    }

    // ---------- Declaraciones ----------

    [Fact]
    public async Task Declaraciones_PorDefecto_FechaDeDeclaracion_UnaFilaPorDeclaracion()
    {
        using var context = CreateContext();
        SeedDeclaraciones(context);

        var (items, total) = await new Desepla1Repositorio(context).SearchPagedAsync(0, 15, null, null, true);

        // Antes la página se reordenaba por número de declaración como texto ("999" antes que "1000").
        Assert.Equal(new[] { 3, 1, 4, 5 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
    }

    [Fact]
    public async Task Declaraciones_NroDeclaracion_OrdenNumerico()
    {
        using var context = CreateContext();
        SeedDeclaraciones(context);

        var (items, _) = await new Desepla1Repositorio(context).SearchPagedAsync(0, 15, null, "Nrodec", false);

        Assert.Equal(new[] { 4, 5, 1, 3 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Declaraciones_Desde_VaciasAlFinal()
    {
        using var context = CreateContext();
        SeedDeclaraciones(context);

        var (items, _) = await new Desepla1Repositorio(context).SearchPagedAsync(0, 15, null, "Desde", false);

        Assert.Equal(new[] { 3, 1, 5, 4 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Declaraciones_FiltroYPaginado_CuentaDeclaracionesDistintas()
    {
        using var context = CreateContext();
        SeedDeclaraciones(context);

        var (items, total) = await new Desepla1Repositorio(context).SearchPagedAsync(1, 1, "Nrocri == \"A\"", "Fecdecl", true);

        Assert.Equal(3, total);
        Assert.Equal(new[] { 1 }, items.Select(x => x.Id));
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

    private static void SeedCertificados(hereford_prContext context)
    {
        context.Socios.Add(new Socio { Id = 1, Scod = "000001", Nombre = "SOCIO UNO" });
        context.Centrosia.Add(new Centrosium { Id = 1, Nrocen = "B-1", Nombre = "CENTRO" });

        Certifseman Cert(int id, string nroCert, string hba, DateTime? fecha, int? dosis) => new()
        {
            Id = id,
            Nrocri = "000001",
            Nrocen = "B-1",
            NroCert = nroCert,
            Hba = hba,
            FchUsu = fecha,
            NrDosi = dosis,
            NomDad = "LAS LILAS"
        };

        context.Certifsemen.AddRange(
            Cert(1, "10", "A", new DateTime(2024, 1, 1), 5),
            Cert(2, "10", "A", new DateTime(2025, 1, 1), 3),
            Cert(3, "11", "B", null, null),
            Cert(4, "12", "9", new DateTime(2024, 6, 1), 7),
            Cert(5, "13", "10", new DateTime(2023, 1, 1), 1));

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }

    private static void SeedDeclaraciones(hereford_prContext context)
    {
        // DESEPLA1.NROCRI es obligatoria: el Include del socio es un INNER JOIN.
        context.Socios.AddRange(
            new Socio { Id = 1, Scod = "A", Nombre = "SOCIO A" },
            new Socio { Id = 2, Scod = "B", Nombre = "SOCIO B" });

        Desepla1 Decl(int id, string nrodec, DateTime? fecdecl, DateTime? fchUsu, DateTime? desde, string nrocri = "A") => new()
        {
            Id = id,
            Nrodec = nrodec,
            Nrocri = nrocri,
            Fecdecl = fecdecl,
            FchUsu = fchUsu,
            Desde = desde
        };

        context.Desepla1s.AddRange(
            Decl(1, "999", new DateTime(2024, 1, 1), null, new DateTime(2023, 5, 1)),
            Decl(2, "1000", new DateTime(2025, 1, 1), null, new DateTime(2023, 1, 1)),
            Decl(3, "1000", new DateTime(2025, 1, 1), null, new DateTime(2023, 1, 1)),
            Decl(4, "50", null, new DateTime(2026, 1, 1), null),
            Decl(5, "51", null, null, null, nrocri: "B"),
            Decl(6, "  ", new DateTime(2026, 6, 1), null, null));

        context.SaveChanges();
        context.ChangeTracker.Clear();
    }
}
