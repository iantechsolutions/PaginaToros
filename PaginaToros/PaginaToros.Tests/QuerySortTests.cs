using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Utilidades;

namespace PaginaToros.Tests;

// SortMap se prueba contra SQLite (no InMemory) para confirmar que cada orden se traduce a SQL.
public class QuerySortTests
{
    private static readonly SortMap<Fila> Orden = new SortMap<Fila>(x => x.Id, q => q.OrderByDescending(x => x.Id))
        .AddId("Id")
        .Add("Nombre", x => x.Nombre)
        .Add("Fecha", x => x.Fecha)
        .Add("Cantidad", x => x.Cantidad)
        .Add("Grupo.Nombre", x => x.Grupo!.Nombre)
        .AddNumericText("Codigo", x => x.Codigo);

    [Theory]
    [InlineData(true, new[] { 3, 4, 1, 5, 2 })]
    [InlineData(false, new[] { 4, 1, 3, 5, 2 })]
    public async Task Fecha_DejaLasVaciasAlFinalEnAmbasDirecciones_YDesempataPorUltimoCargado(bool descending, int[] esperado)
    {
        using var db = Db.Crear();

        var (items, total) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Fecha", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
        Assert.Equal(5, total);
    }

    [Theory]
    [InlineData(false, new[] { 3, 1, 4, 5, 2 })]
    [InlineData(true, new[] { 4, 1, 3, 5, 2 })]
    public async Task Texto_TrataNuloYVacioComoVacios(bool descending, int[] esperado)
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Nombre", descending);

        Assert.Equal(esperado, items.Select(x => x.Id));
    }

    [Fact]
    public async Task Navegacion_SinRelacionCuentaComoVacio()
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Grupo.Nombre", sortDescending: false);

        Assert.Equal(new[] { 2, 5, 1, 4, 3 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task CodigoNumerico_OrdenaPorValorAunqueSeaTexto()
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Codigo", sortDescending: false);

        Assert.Equal(new[] { 2, 4, 1, 3, 5 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task NumeroNoAnulable_OrdenaSinGrupoDeVacios()
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Cantidad", sortDescending: true);

        Assert.Equal(new[] { 5, 4, 2, 1, 3 }, items.Select(x => x.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Nombre.Substring(0)")]
    [InlineData("nombre")]
    public async Task ClaveDesconocida_UsaElOrdenPorDefecto(string? sortBy)
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, sortBy, sortDescending: false);

        Assert.Equal(new[] { 5, 4, 3, 2, 1 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task OrdenaTodoElConjuntoAntesDePaginar_YCuentaElFiltrado()
    {
        using var db = Db.Crear();

        var (items, total) = await db.Filas
            .Where(x => x.Id != 3)
            .ToSortedPageAsync(Orden, 1, 2, "Fecha", sortDescending: true);

        // Orden completo sin el 3: 4, 1, 5, 2 → saltea 1 y toma 2 = 1, 5.
        Assert.Equal(new[] { 1, 5 }, items.Select(x => x.Id));
        Assert.Equal(4, total);
    }

    [Fact]
    public async Task OrdenPorDefecto_PuedeSerUnCampoRegistrado()
    {
        using var db = Db.Crear();
        var porFecha = new SortMap<Fila>(x => x.Id, "Fecha", defaultDescending: true).Add("Fecha", x => x.Fecha);

        var (items, _) = await db.Filas.ToSortedPageAsync(porFecha, 0, 15, sortBy: null, sortDescending: false);

        Assert.Equal(new[] { 3, 4, 1, 5, 2 }, items.Select(x => x.Id));
    }

    [Fact]
    public async Task OrdenDeCarga_RespetaLaDireccion()
    {
        using var db = Db.Crear();

        var (items, _) = await db.Filas.ToSortedPageAsync(Orden, 0, 15, "Id", sortDescending: false);

        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, items.Select(x => x.Id));
    }

    public class Grupo
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
    }

    public class Fila
    {
        public int Id { get; set; }
        public string? Nombre { get; set; }
        public string? Codigo { get; set; }
        public DateTime? Fecha { get; set; }
        public int Cantidad { get; set; }
        public int? GrupoId { get; set; }
        public Grupo? Grupo { get; set; }
    }

    private sealed class Db : DbContext
    {
        private readonly SqliteConnection _connection;

        private Db(SqliteConnection connection, DbContextOptions<Db> options) : base(options)
        {
            _connection = connection;
        }

        public DbSet<Fila> Filas => Set<Fila>();
        public DbSet<Grupo> Grupos => Set<Grupo>();

        public static Db Crear()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            var db = new Db(connection, new DbContextOptionsBuilder<Db>().UseSqlite(connection).Options);
            db.Database.EnsureCreated();

            db.Grupos.AddRange(
                new Grupo { Id = 1, Nombre = "Alfa" },
                new Grupo { Id = 2, Nombre = "Beta" },
                new Grupo { Id = 3, Nombre = "" });

            db.Filas.AddRange(
                new Fila { Id = 1, Nombre = "Bravo", Codigo = "010", Fecha = new DateTime(2024, 5, 1), Cantidad = 3, GrupoId = 2 },
                new Fila { Id = 2, Nombre = null, Codigo = "2", Fecha = null, Cantidad = 7, GrupoId = 1 },
                new Fila { Id = 3, Nombre = "Alfa", Codigo = "100", Fecha = new DateTime(2025, 1, 1), Cantidad = 1, GrupoId = null },
                new Fila { Id = 4, Nombre = "Charlie", Codigo = "9", Fecha = new DateTime(2024, 5, 1), Cantidad = 7, GrupoId = 3 },
                new Fila { Id = 5, Nombre = "", Codigo = "", Fecha = null, Cantidad = 9, GrupoId = 2 });

            db.SaveChanges();
            db.ChangeTracker.Clear();
            return db;
        }

        public override void Dispose()
        {
            base.Dispose();
            _connection.Dispose();
        }
    }
}
