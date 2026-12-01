using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaginaToros.Server.Context;
using PaginaToros.Server.Controllers;
using PaginaToros.Server.Repositorio.Implementacion;
using PaginaToros.Server.Services;
using PaginaToros.Server.Utilidades;
using PaginaToros.Shared.Helpers;
using PaginaToros.Shared.Models;
using PaginaToros.Shared.Models.Response;
using System.Security.Claims;

namespace PaginaToros.Tests;

// Inspector de la solicitud de inspección: autoseleccionado por la zona del establecimiento,
// editable por un administrador y guardado en SOLICI1.ICOD.
public class Solici1InspectorTests
{
    private sealed record Insp(string Icod, string? Codpro, string[] Zonas);

    private static readonly Insp[] Inspectores =
    {
        new("000003", "14", new[] { "07", "26" }),
        new("000004", "19", new[] { "08", "30" }),
        new("000300", "13", Array.Empty<string>()),
    };

    private static string? Elegir(string? codzon, string? codpro)
        => InspectorSolicitud.PorEstablecimiento(Inspectores, i => i.Zonas, i => i.Codpro, codzon, codpro)?.Icod;

    [Theory]
    [InlineData("26", "10", "000003")]   // por zona, aunque la provincia del inspector sea otra
    [InlineData("8", "13", "000004")]    // "8" y "08" son la misma zona
    [InlineData(" 30 ", null, "000004")]
    [InlineData("01", "13", "000300")]   // zona sin inspector vigente → provincia del establecimiento
    [InlineData("01", "99", null)]
    [InlineData(null, null, null)]
    public void PorEstablecimiento_EligePorZonaYDespuesPorProvincia(string? codzon, string? codpro, string? esperado)
        => Assert.Equal(esperado, Elegir(codzon, codpro));

    [Fact]
    public async Task Guardar_SinInspectorElegido_AsignaElDeLaZonaDelEstablecimiento()
    {
        using var context = CreateContext();
        var creada = await GuardarAsync(context, Admin(), icod: null);

        Assert.Equal("000003", creada.Icod);
        Assert.Equal("000003", (await context.Solici1s.AsNoTracking().SingleAsync()).Icod);
    }

    [Fact]
    public async Task Guardar_AdministradorPuedeElegirOtroInspector()
    {
        using var context = CreateContext();
        var creada = await GuardarAsync(context, Admin(), icod: "000004");

        Assert.Equal("000004", creada.Icod);
    }

    [Fact]
    public async Task Guardar_InspectorInexistente_UsaElDeLaZona()
    {
        using var context = CreateContext();
        var creada = await GuardarAsync(context, Admin(), icod: "999999");

        Assert.Equal("000003", creada.Icod);
    }

    [Fact]
    public async Task Guardar_UnSocioNoEligeInspector()
    {
        using var context = CreateContext();
        var socio = new UserSocioAccessContext
        {
            IsAuthenticated = true,
            IsSocioUser = true,
            ActiveSocioId = 1,
            ActiveSocioCode = "1000",
            AllowedSocioIds = new[] { 1 }
        };

        var creada = await GuardarAsync(context, socio, icod: "000004");

        Assert.Equal("000003", creada.Icod);
    }

    [Fact]
    public async Task Editar_AdministradorCambiaElInspector()
    {
        using var context = CreateContext();
        var creada = await GuardarAsync(context, Admin(), icod: null);
        context.ChangeTracker.Clear();

        creada.Icod = "000004";
        var controller = CreateController(context, Admin());
        var ok = Assert.IsType<ObjectResult>(await controller.Editar(creada));

        Assert.Equal(1, Assert.IsType<Respuesta<Solici1DTO>>(ok.Value).Exito);
        Assert.Equal("000004", (await context.Solici1s.AsNoTracking().SingleAsync()).Icod);
    }

    private static async Task<Solici1DTO> GuardarAsync(hereford_prContext context, UserSocioAccessContext access, string? icod)
    {
        var controller = CreateController(context, access);
        var result = Assert.IsType<ObjectResult>(await controller.Guardar(new Solici1DTO
        {
            Codest = "001805",
            Fecsol = new DateTime(2026, 12, 1),
            Icod = icod
        }));

        var respuesta = Assert.IsType<Respuesta<Solici1DTO>>(result.Value);
        Assert.Equal(1, respuesta.Exito);
        return respuesta.List;
    }

    private static UserSocioAccessContext Admin() => new() { IsAuthenticated = true, IsPrivilegedUser = true };

    private static Solici1Controller CreateController(hereford_prContext context, UserSocioAccessContext access)
    {
        var mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>()).CreateMapper();

        return new Solici1Controller(
            new Solici1Repositorio(context),
            new SocioRepositorio(context),
            mapper,
            context,
            new FixedUserSocioContextService(access),
            new RecordingMailSender())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("TestAuth")) }
            }
        };
    }

    private static hereford_prContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<hereford_prContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        var context = new hereford_prContext(options);
        context.Database.EnsureCreated();

        context.Socios.Add(new Socio { Id = 1, Scod = "1000", Nombre = "Tecka" });
        context.Estables.Add(new Estable { Id = 1, Ecod = "001805", Codsoc = "1000", Nombre = "TECKA", Codzon = "26", Codpro = "10", Fecing = string.Empty });
        context.Inspects.AddRange(
            new Inspect { Id = 2, Icod = "000003", Nombre = "GRANDOLINI", Codpro = "14" },
            new Inspect { Id = 3, Icod = "000004", Nombre = "LUCO", Codpro = "19" });
        context.Zonas.AddRange(
            new Zona { Id = 26, Zcod = "26", Inspec = "000003", Codpro = "10" },
            new Zona { Id = 30, Zcod = "30", Inspec = "000004", Codpro = "24" });
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return context;
    }

    private sealed class FixedUserSocioContextService : IUserSocioContextService
    {
        private readonly UserSocioAccessContext _context;

        public FixedUserSocioContextService(UserSocioAccessContext context) => _context = context;

        public Task<UserSocioAccessContext> ResolveAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
            => Task.FromResult(_context);

        public Task<bool> CanAccessSocioAsync(ClaimsPrincipal principal, int socioId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);
    }
}
